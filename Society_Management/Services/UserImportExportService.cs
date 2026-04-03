using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Text;
using CsvHelper;
using CsvHelper.Configuration;
using Society_Management.Data;
using Society_Management.Models.DTOs.User;
using Society_Management.Models.Entities;
using Society_Management.Models.Enums;

namespace Society_Management.Services;

public interface IUserImportExportService
{
    Task<UserImportResultDto> ImportUsersAsync(UserImportDto importDto, Guid adminUserId);
    Task<UserExportResultDto> ExportUsersAsync(UserExportDto exportDto, Guid adminUserId);
    Task<ImportProgressDto?> GetImportProgressAsync(string importId);
    Task<CsvTemplateDto> GetImportTemplateAsync();
    Task<bool> ValidateCsvStructureAsync(IFormFile csvFile);
}

public class UserImportExportService : IUserImportExportService
{
    private readonly SocietyManagementDbContext _context;
    private readonly IRoleService _roleService;
    private readonly IImportHistoryService _importHistoryService;
    private readonly ILogger<UserImportExportService> _logger;

    // In-memory store for import progress (in production, use Redis or database)
    private static readonly Dictionary<string, ImportProgressDto> ImportProgress = new();

    public UserImportExportService(
        SocietyManagementDbContext context,
        IRoleService roleService,
        IImportHistoryService importHistoryService,
        ILogger<UserImportExportService> logger)
    {
        _context = context;
        _roleService = roleService;
        _importHistoryService = importHistoryService;
        _logger = logger;
    }

    public async Task<UserImportResultDto> ImportUsersAsync(UserImportDto importDto, Guid adminUserId)
    {
        var importId = Guid.NewGuid().ToString();
        var result = new UserImportResultDto { ImportId = importId };

        // Initialize progress tracking
        var progress = new ImportProgressDto
        {
            ImportId = importId,
            Status = "PROCESSING",
            StartedAt = DateTime.UtcNow
        };
        ImportProgress[importId] = progress;

        try
        {
            _logger.LogInformation("Starting user import for society {SocietyId} by admin {AdminUserId}", 
                importDto.SocietyId, adminUserId);

            // Create import history record
            await _importHistoryService.CreateImportRecordAsync(importId, importDto.SocietyId, adminUserId, "USER_IMPORT", importDto);

            // Validate society exists and admin has access
            var society = await _context.Societies
                .FirstOrDefaultAsync(s => s.SocietyId == importDto.SocietyId);

            if (society == null)
            {
                result.Success = false;
                result.Message = "Society not found";
                progress.Status = "FAILED";
                progress.ErrorMessage = "Society not found";
                await _importHistoryService.FailImportAsync(importId, "Society not found");
                return result;
            }

            // Parse CSV file
            var csvRecords = await ParseCsvFileAsync(importDto.CsvFile);
            result.TotalRecords = csvRecords.Count;
            progress.TotalRecords = csvRecords.Count;

            if (csvRecords.Count == 0)
            {
                result.Success = false;
                result.Message = "No valid records found in CSV file";
                progress.Status = "FAILED";
                progress.ErrorMessage = "No valid records found";
                await _importHistoryService.FailImportAsync(importId, "No valid records found");
                return result;
            }

            // Process each record
            for (int i = 0; i < csvRecords.Count; i++)
            {
                var record = csvRecords[i];
                var rowNumber = i + 2; // Account for header row

                try
                {
                    var importResult = await ProcessUserRecord(record, importDto, adminUserId, rowNumber);

                    if (importResult.IsSuccess)
                    {
                        result.SuccessfulImports++;
                        if (importResult.IsUpdate)
                            result.UpdatedUsers++;
                            
                        result.ImportedUsers.Add(new UserImportSuccess
                        {
                            RowNumber = rowNumber,
                            UserId = importResult.UserId,
                            FullName = importResult.FullName,
                            Mobile = importResult.Mobile,
                            Email = importResult.Email,
                            FlatNumber = importResult.FlatNumber,
                            IsUpdate = importResult.IsUpdate,
                            AssignedRoles = importResult.AssignedRoles
                        });
                    }
                    else
                    {
                        result.FailedImports++;
                        result.Errors.AddRange(importResult.Errors);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing user record at row {RowNumber}", rowNumber);
                    result.FailedImports++;
                    result.Errors.Add(new UserImportError
                    {
                        RowNumber = rowNumber,
                        FieldName = "General",
                        FieldValue = record.Mobile ?? record.Email ?? "Unknown",
                        ErrorMessage = $"Unexpected error: {ex.Message}",
                        Record = record
                    });
                }

                // Update progress
                progress.ProcessedRecords = i + 1;
                progress.SuccessfulImports = result.SuccessfulImports;
                progress.FailedImports = result.FailedImports;
            }

            result.Success = result.SuccessfulImports > 0;
            result.Message = result.Success 
                ? $"Import completed. {result.SuccessfulImports} users imported successfully, {result.FailedImports} failed."
                : "Import failed. No users were imported.";

            progress.Status = "COMPLETED";
            progress.CompletedAt = DateTime.UtcNow;

            // Update import history
            await _importHistoryService.CompleteImportAsync(importId, result);

            _logger.LogInformation("User import completed. Success: {Success}, Failed: {Failed}", 
                result.SuccessfulImports, result.FailedImports);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during user import");
            result.Success = false;
            result.Message = "An error occurred during import";

            progress.Status = "FAILED";
            progress.ErrorMessage = ex.Message;
            progress.CompletedAt = DateTime.UtcNow;

            // Update import history
            await _importHistoryService.FailImportAsync(importId, ex.Message);

            return result;
        }
    }

    public async Task<UserExportResultDto> ExportUsersAsync(UserExportDto exportDto, Guid adminUserId)
    {
        try
        {
            _logger.LogInformation("Starting user export by admin {AdminUserId}", adminUserId);

            // Build query based on filters
            var query = _context.Users
                .Include(u => u.Society)
                .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role)
                .Include(u => u.OwnedUnits)
                .ThenInclude(unit => unit.Wing)
                .ThenInclude(wing => wing.Building)
                .AsQueryable();

            // Apply filters
            if (exportDto.SocietyId.HasValue)
            {
                query = query.Where(u => u.SocietyId == exportDto.SocietyId.Value);
            }

            if (exportDto.WingId.HasValue)
            {
                query = query.Where(u => u.OwnedUnits.Any(unit => unit.WingId == exportDto.WingId.Value));
            }

            if (!string.IsNullOrEmpty(exportDto.BuildingName))
            {
                query = query.Where(u => u.OwnedUnits.Any(unit => 
                    unit.Wing!.Building.Name == exportDto.BuildingName));
            }

            if (!exportDto.IncludeInactiveUsers)
            {
                query = query.Where(u => u.Status == (byte)UserStatus.Active);
            }

            if (exportDto.UserStatuses.Any())
            {
                var statusBytes = exportDto.UserStatuses
                    .Select(s => (byte)Enum.Parse<UserStatus>(s))
                    .ToList();
                query = query.Where(u => statusBytes.Contains(u.Status));
            }

            if (exportDto.RoleNames.Any())
            {
                query = query.Where(u => u.UserRoles
                    .Any(ur => exportDto.RoleNames.Contains(ur.Role.Name)));
            }

            if (exportDto.FromDate.HasValue)
            {
                query = query.Where(u => u.CreatedAt >= exportDto.FromDate.Value);
            }

            if (exportDto.ToDate.HasValue)
            {
                query = query.Where(u => u.CreatedAt <= exportDto.ToDate.Value.AddDays(1));
            }

            var users = await query.ToListAsync();

            // Convert to CSV records
            var csvRecords = users.Select(user => new UserCsvRecord
            {
                FullName = user.FullName,
                Mobile = user.Mobile,
                Email = user.Email,
                BuildingName = user.OwnedUnits.FirstOrDefault()?.Wing?.Building?.Name,
                WingName = user.OwnedUnits.FirstOrDefault()?.Wing?.Name,
                FlatNumber = user.OwnedUnits.FirstOrDefault()?.FlatNumber,
                Floor = user.OwnedUnits.FirstOrDefault()?.Floor.ToString(),
                Status = ((UserStatus)user.Status).ToString(),
                Roles = string.Join(", ", user.UserRoles.Select(ur => ur.Role.Name)),
                Username = user.Username
            }).ToList();

            // Generate CSV content
            var csvContent = GenerateCsvContent(csvRecords);
            var fileName = $"users_export_{DateTime.UtcNow:yyyyMMdd_HHmmss}.csv";

            var admin = await _context.Users.FirstOrDefaultAsync(u => u.UserId == adminUserId);

            return new UserExportResultDto
            {
                Success = true,
                Message = $"Successfully exported {csvRecords.Count} users",
                TotalRecords = csvRecords.Count,
                CsvData = csvContent,
                FileName = fileName,
                ExportedAt = DateTime.UtcNow,
                ExportedBy = admin?.FullName ?? admin?.Mobile ?? "Unknown"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during user export");
            return new UserExportResultDto
            {
                Success = false,
                Message = "An error occurred during export"
            };
        }
    }

    public Task<ImportProgressDto?> GetImportProgressAsync(string importId)
    {
        ImportProgress.TryGetValue(importId, out var progress);
        return Task.FromResult(progress);
    }

    public Task<CsvTemplateDto> GetImportTemplateAsync()
    {
        var columns = new List<CsvColumnInfo>
        {
            new() { Name = "FullName", Description = "Full name of the user", IsRequired = true, SampleValue = "John Doe" },
            new() { Name = "Mobile", Description = "Mobile number (unique)", IsRequired = true, SampleValue = "9876543210" },
            new() { Name = "Email", Description = "Email address (optional)", IsRequired = false, SampleValue = "john.doe@email.com" },
            new() { Name = "BuildingName", Description = "Name of the building", IsRequired = false, SampleValue = "Tower A" },
            new() { Name = "WingName", Description = "Name of the wing", IsRequired = false, SampleValue = "East Wing" },
            new() { Name = "FlatNumber", Description = "Flat/Unit number", IsRequired = false, SampleValue = "101" },
            new() { Name = "Floor", Description = "Floor number", IsRequired = false, SampleValue = "1" },
            new() { Name = "Status", Description = "User status", IsRequired = false, SampleValue = "Active", 
                AllowedValues = new List<string> { "Active", "Inactive", "Suspended" } },
            new() { Name = "Roles", Description = "Comma-separated role names", IsRequired = false, SampleValue = "Resident" },
            new() { Name = "Username", Description = "Username for credential login (optional)", IsRequired = false, SampleValue = "john.doe" },
            new() { Name = "Notes", Description = "Additional notes (optional)", IsRequired = false, SampleValue = "Imported via CSV" }
        };

        var sampleData = new List<string>
        {
            "John Doe,9876543210,john.doe@email.com,Tower A,East Wing,101,1,Active,Resident,john.doe,Primary resident",
            "Jane Smith,9876543211,jane.smith@email.com,Tower B,West Wing,202,2,Active,Resident,,",
            "Admin User,9876543212,admin@society.com,,,,,Active,\"SocietyAdmin, Resident\",admin.user,Society Administrator"
        };

        // Generate template CSV content
        var templateContent = GenerateTemplateContent(columns, sampleData);

        return Task.FromResult(new CsvTemplateDto
        {
            FileName = "user_import_template.csv",
            FileContent = templateContent,
            Columns = columns,
            SampleData = sampleData
        });
    }

    public async Task<bool> ValidateCsvStructureAsync(IFormFile csvFile)
    {
        try
        {
            using var reader = new StreamReader(csvFile.OpenReadStream());
            using var csv = new CsvReader(reader, CultureInfo.InvariantCulture);

            // Read header
            await csv.ReadAsync();
            csv.ReadHeader();
            
            var headers = csv.HeaderRecord;
            if (headers == null || headers.Length == 0)
                return false;

            // Check for required columns
            var requiredColumns = new[] { "FullName", "Mobile" };
            return requiredColumns.All(col => 
                headers.Any(h => string.Equals(h.Trim(), col, StringComparison.OrdinalIgnoreCase)));
        }
        catch
        {
            return false;
        }
    }

    private async Task<List<UserCsvRecord>> ParseCsvFileAsync(IFormFile csvFile)
    {
        var records = new List<UserCsvRecord>();

        using var reader = new StreamReader(csvFile.OpenReadStream());
        using var csv = new CsvReader(reader, new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            HeaderValidated = null,
            MissingFieldFound = null,
            TrimOptions = TrimOptions.Trim
        });

        await csv.ReadAsync();
        csv.ReadHeader();

        while (await csv.ReadAsync())
        {
            var record = new UserCsvRecord
            {
                FullName = csv.GetField("FullName")?.Trim(),
                Mobile = csv.GetField("Mobile")?.Trim(),
                Email = csv.GetField("Email")?.Trim(),
                BuildingName = csv.GetField("BuildingName")?.Trim(),
                WingName = csv.GetField("WingName")?.Trim(),
                FlatNumber = csv.GetField("FlatNumber")?.Trim(),
                Floor = csv.GetField("Floor")?.Trim(),
                Status = csv.GetField("Status")?.Trim(),
                Roles = csv.GetField("Roles")?.Trim(),
                Username = csv.GetField("Username")?.Trim(),
                Notes = csv.GetField("Notes")?.Trim()
            };

            // Skip empty rows
            if (!string.IsNullOrEmpty(record.FullName) || !string.IsNullOrEmpty(record.Mobile))
            {
                records.Add(record);
            }
        }

        return records;
    }

    private async Task<UserProcessResult> ProcessUserRecord(
        UserCsvRecord record, 
        UserImportDto importDto, 
        Guid adminUserId, 
        int rowNumber)
    {
        var result = new UserProcessResult();
        var errors = new List<UserImportError>();

        // Validate required fields
        if (string.IsNullOrEmpty(record.FullName))
        {
            errors.Add(new UserImportError
            {
                RowNumber = rowNumber,
                FieldName = "FullName",
                FieldValue = record.FullName ?? "",
                ErrorMessage = "Full name is required",
                Record = record
            });
        }

        if (string.IsNullOrEmpty(record.Mobile))
        {
            errors.Add(new UserImportError
            {
                RowNumber = rowNumber,
                FieldName = "Mobile",
                FieldValue = record.Mobile ?? "",
                ErrorMessage = "Mobile number is required",
                Record = record
            });
        }
        else if (record.Mobile.Length < 10)
        {
            errors.Add(new UserImportError
            {
                RowNumber = rowNumber,
                FieldName = "Mobile",
                FieldValue = record.Mobile,
                ErrorMessage = "Mobile number must be at least 10 digits",
                Record = record
            });
        }

        // Validate email format if provided
        if (!string.IsNullOrEmpty(record.Email) && !IsValidEmail(record.Email))
        {
            errors.Add(new UserImportError
            {
                RowNumber = rowNumber,
                FieldName = "Email",
                FieldValue = record.Email,
                ErrorMessage = "Invalid email format",
                Record = record
            });
        }

        if (errors.Any())
        {
            result.IsSuccess = false;
            result.Errors = errors;
            return result;
        }

        // Check if user already exists
        var existingUser = await _context.Users
            .Include(u => u.UserRoles)
            .ThenInclude(ur => ur.Role)
            .FirstOrDefaultAsync(u => u.Mobile == record.Mobile || 
                                   (u.Email != null && u.Email == record.Email));

        User user;
        bool isUpdate = false;

        if (existingUser != null)
        {
            if (!importDto.UpdateExistingUsers)
            {
                errors.Add(new UserImportError
                {
                    RowNumber = rowNumber,
                    FieldName = "Mobile",
                    FieldValue = record.Mobile!,
                    ErrorMessage = "User already exists and update is disabled",
                    Record = record
                });
                result.IsSuccess = false;
                result.Errors = errors;
                return result;
            }

            user = existingUser;
            isUpdate = true;

            // Update existing user
            user.FullName = record.FullName;
            if (!string.IsNullOrEmpty(record.Email))
                user.Email = record.Email;
        }
        else
        {
            // Create new user
            user = new User
            {
                UserId = Guid.NewGuid(),
                FullName = record.FullName,
                Mobile = record.Mobile,
                Email = record.Email,
                SocietyId = importDto.SocietyId,
                Status = (byte)UserStatus.Active,
                CreatedAt = DateTime.UtcNow
            };

            _context.Users.Add(user);
        }

        // Set status if provided
        if (!string.IsNullOrEmpty(record.Status) && 
            Enum.TryParse<UserStatus>(record.Status, true, out var status))
        {
            user.Status = (byte)status;
        }

        // Set username if provided
        if (!string.IsNullOrEmpty(record.Username))
        {
            // Check if username is already taken by another user
            var existingUsername = await _context.Users
                .FirstOrDefaultAsync(u => u.Username == record.Username && u.UserId != user.UserId);
            
            if (existingUsername == null)
            {
                user.Username = record.Username;
            }
            else
            {
                errors.Add(new UserImportError
                {
                    RowNumber = rowNumber,
                    FieldName = "Username",
                    FieldValue = record.Username,
                    ErrorMessage = "Username is already taken",
                    Record = record
                });
            }
        }

        await _context.SaveChangesAsync();

        // Handle unit assignment if building/wing/flat info provided
        if (!string.IsNullOrEmpty(record.BuildingName) && 
            !string.IsNullOrEmpty(record.FlatNumber))
        {
            await AssignUserToUnitAsync(user.UserId, importDto.SocietyId, record);
        }

        // Handle role assignments
        var assignedRoles = new List<string>();
        if (!string.IsNullOrEmpty(record.Roles))
        {
            assignedRoles = await AssignRolesToUserAsync(user.UserId, record.Roles, importDto.SocietyId);
        }
        else if (importDto.AssignDefaultRole && !isUpdate)
        {
            assignedRoles = await AssignDefaultRoleAsync(user.UserId, importDto.SocietyId);
        }

        result.IsSuccess = true;
        result.IsUpdate = isUpdate;
        result.UserId = user.UserId;
        result.FullName = user.FullName!;
        result.Mobile = user.Mobile!;
        result.Email = user.Email;
        result.FlatNumber = record.FlatNumber;
        result.AssignedRoles = assignedRoles;
        result.Errors = errors;

        return result;
    }

    private async Task AssignUserToUnitAsync(Guid userId, Guid societyId, UserCsvRecord record)
    {
        try
        {
            // Find or create building, wing, and unit
            var building = await _context.Buildings
                .FirstOrDefaultAsync(b => b.SocietyId == societyId && b.Name == record.BuildingName);

            if (building == null) return; // Skip if building not found

            Wing? wing = null;
            if (!string.IsNullOrEmpty(record.WingName))
            {
                wing = await _context.Wings
                    .FirstOrDefaultAsync(w => w.BuildingId == building.BuildingId && w.Name == record.WingName);
            }

            // Find or create unit
            var unit = await _context.Units
                .FirstOrDefaultAsync(u => u.SocietyId == societyId && 
                                        u.FlatNumber == record.FlatNumber &&
                                        (wing == null || u.WingId == wing.WingId));

            if (unit == null)
            {
                // Create new unit
                unit = new Unit
                {
                    UnitId = Guid.NewGuid(),
                    SocietyId = societyId,
                    WingId = wing?.WingId,
                    FlatNumber = record.FlatNumber,
                    Floor = int.TryParse(record.Floor, out var floor) ? floor : 1,
                    OwnerUserId = userId
                };

                _context.Units.Add(unit);
            }
            else
            {
                // Assign user as owner
                unit.OwnerUserId = userId;
            }

            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to assign unit to user {UserId}", userId);
        }
    }

    private async Task<List<string>> AssignRolesToUserAsync(Guid userId, string roleNames, Guid societyId)
    {
        var assignedRoles = new List<string>();

        try
        {
            var roleNameList = roleNames.Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(r => r.Trim())
                .ToList();

            foreach (var roleName in roleNameList)
            {
                var role = await _context.Roles
                    .FirstOrDefaultAsync(r => r.Name == roleName && 
                                            (r.SocietyId == null || r.SocietyId == societyId));

                if (role != null)
                {
                    // Check if user already has this role
                    var existingUserRole = await _context.UserRoles
                        .FirstOrDefaultAsync(ur => ur.UserId == userId && ur.RoleId == role.RoleId);

                    if (existingUserRole == null)
                    {
                        var userRole = new UserRole
                        {
                            UserRoleId = Guid.NewGuid(),
                            UserId = userId,
                            RoleId = role.RoleId,
                            SocietyId = societyId
                        };

                        _context.UserRoles.Add(userRole);
                        assignedRoles.Add(roleName);
                    }
                    else
                    {
                        assignedRoles.Add(roleName); // Already assigned
                    }
                }
            }

            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to assign roles to user {UserId}", userId);
        }

        return assignedRoles;
    }

    private async Task<List<string>> AssignDefaultRoleAsync(Guid userId, Guid societyId)
    {
        try
        {
            var residentRole = await _context.Roles
                .FirstOrDefaultAsync(r => r.Name == "Resident" && 
                                        (r.SocietyId == null || r.SocietyId == societyId));

            if (residentRole != null)
            {
                var userRole = new UserRole
                {
                    UserRoleId = Guid.NewGuid(),
                    UserId = userId,
                    RoleId = residentRole.RoleId,
                    SocietyId = societyId
                };

                _context.UserRoles.Add(userRole);
                await _context.SaveChangesAsync();

                return new List<string> { "Resident" };
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to assign default role to user {UserId}", userId);
        }

        return new List<string>();
    }

    private static byte[] GenerateCsvContent(List<UserCsvRecord> records)
    {
        using var memoryStream = new MemoryStream();
        using var writer = new StreamWriter(memoryStream, Encoding.UTF8);
        using var csv = new CsvWriter(writer, CultureInfo.InvariantCulture);

        csv.WriteRecords(records);
        writer.Flush();
        return memoryStream.ToArray();
    }

    private static byte[] GenerateTemplateContent(List<CsvColumnInfo> columns, List<string> sampleData)
    {
        using var memoryStream = new MemoryStream();
        using var writer = new StreamWriter(memoryStream, Encoding.UTF8);

        // Write header
        var headers = columns.Select(c => c.Name).ToArray();
        writer.WriteLine(string.Join(",", headers));

        // Write sample data
        foreach (var sample in sampleData)
        {
            writer.WriteLine(sample);
        }

        writer.Flush();
        return memoryStream.ToArray();
    }

    private static bool IsValidEmail(string email)
    {
        try
        {
            var addr = new System.Net.Mail.MailAddress(email);
            return addr.Address == email;
        }
        catch
        {
            return false;
        }
    }

    private class UserProcessResult
    {
        public bool IsSuccess { get; set; }
        public bool IsUpdate { get; set; }
        public Guid UserId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Mobile { get; set; } = string.Empty;
        public string? Email { get; set; }
        public string? FlatNumber { get; set; }
        public List<string> AssignedRoles { get; set; } = new List<string>();
        public List<UserImportError> Errors { get; set; } = new List<UserImportError>();
    }
}