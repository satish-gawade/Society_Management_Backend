using Microsoft.EntityFrameworkCore;
using CsvHelper;
using CsvHelper.Configuration;
using System.Globalization;
using System.Text;
using Society_Management.Data;
using Society_Management.Models.Entities;
using Society_Management.Models.DTOs.Import;

namespace Society_Management.Services;

public interface IPropertyImportService
{
    Task<PropertyImportResponseDto> ImportPropertiesAsync(Guid societyId, BulkPropertyImportDto importDto, Guid? currentUserId = null);
    Task<PropertyImportResponseDto> ValidatePropertyImportAsync(Guid societyId, IFormFile csvFile);
    Task<PropertyImportTemplateDto> GenerateImportTemplateAsync();
    Task<PropertyImportHistoryResponseDto> GetImportHistoryAsync(PropertyImportHistorySearchDto searchDto, Guid? societyScope = null);
    Task<PropertyImportHistoryDto?> GetImportHistoryDetailAsync(Guid importHistoryId, Guid? societyScope = null);
    Task<byte[]> ExportImportResultAsync(Guid importHistoryId, Guid? societyScope = null);
}

public class PropertyImportService : IPropertyImportService
{
    private readonly SocietyManagementDbContext _context;
    private readonly ILogger<PropertyImportService> _logger;

    public PropertyImportService(SocietyManagementDbContext context, ILogger<PropertyImportService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<PropertyImportResponseDto> ImportPropertiesAsync(Guid societyId, BulkPropertyImportDto importDto, Guid? currentUserId = null)
    {
        var startTime = DateTime.UtcNow;
        var response = new PropertyImportResponseDto
        {
            Success = true,
            Message = "Property import completed"
        };

        try
        {
            // Validate society exists
            var society = await _context.Societies.FindAsync(societyId);
            if (society == null)
            {
                response.Success = false;
                response.Message = "Society not found";
                return response;
            }

            // Parse CSV file
            var csvRecords = await ParseCsvFileAsync(importDto.CsvFile);
            response.TotalRecords = csvRecords.Count;

            // Validate records
            var validationResults = await ValidateRecordsAsync(csvRecords, societyId);
            response.ValidationErrors = validationResults.Where(v => !v.IsValid)
                .SelectMany(v => v.ValidationErrors)
                .ToList();

            if (importDto.ValidateOnly)
            {
                response.Message = "Validation completed";
                response.Results = validationResults.Select(v => new PropertyImportDto
                {
                    UnitNumber = v.Record.UnitNumber ?? "Unknown",
                    BuildingName = v.Record.BuildingName ?? "Unknown",
                    ImportStatus = v.IsValid ? "Valid" : "Invalid",
                    Messages = v.IsValid ? new List<string> { "Record is valid" } : v.ValidationErrors
                }).ToList();
                return response;
            }

            // Process import
            var importResults = await ProcessImportAsync(validationResults, societyId, importDto, currentUserId);
            response.Results = importResults;

            // Calculate statistics
            response.Stats = CalculateStats(importResults, DateTime.UtcNow - startTime);
            response.SuccessfulImports = importResults.Count(r => r.ImportStatus == "Success");
            response.Warnings = importResults.Count(r => r.ImportStatus == "Warning");
            response.Errors = importResults.Count(r => r.ImportStatus == "Error");
            response.Skipped = importResults.Count(r => r.ImportStatus == "Skipped");
            response.ProcessedRecords = response.SuccessfulImports + response.Warnings + response.Errors + response.Skipped;

            // Create import history
            if (!importDto.ValidateOnly)
            {
                var importHistory = await CreateImportHistoryAsync(societyId, importDto, response, currentUserId);
                response.ImportHistoryId = importHistory.ImportHistoryId;
            }

            // Generate result CSV
            response.CsvDownloadUrl = await GenerateResultCsvAsync(importResults, response.ImportHistoryId);

            _logger.LogInformation("Property import completed for society: {SocietyId}. Total: {Total}, Success: {Success}, Errors: {Errors}",
                societyId, response.TotalRecords, response.SuccessfulImports, response.Errors);

            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during property import for society: {SocietyId}", societyId);
            response.Success = false;
            response.Message = "An error occurred during import";
            return response;
        }
    }

    public async Task<PropertyImportResponseDto> ValidatePropertyImportAsync(Guid societyId, IFormFile csvFile)
    {
        var importDto = new BulkPropertyImportDto
        {
            CsvFile = csvFile,
            ValidateOnly = true
        };

        return await ImportPropertiesAsync(societyId, importDto);
    }

    public async Task<PropertyImportTemplateDto> GenerateImportTemplateAsync()
    {
        var csvContent = new StringBuilder();
        
        // Header row
        var headers = new[]
        {
            "BuildingName", "BuildingCode", "BuildingDescription", "BuildingAddress", "BuildingFloors",
            "WingName", "WingCode", "WingDescription",
            "UnitNumber", "Floor", "UnitType", "CarpetArea", "BuiltUpArea", "Bedrooms", "Bathrooms",
            "HasBalcony", "HasParking", "OccupancyStatus", "MonthlyRent",
            "OwnerMobile", "OwnerEmail", "TenantMobile", "TenantEmail",
            "Description", "IsActive"
        };
        
        csvContent.AppendLine(string.Join(",", headers));

        // Sample data rows
        var sampleRows = new[]
        {
            "Tower A,TRA,Main residential tower,Building Address,5,Wing A,WGA,Wing A description,A101,1,2BHK,850.5,1050.0,2,2,Yes,Yes,Vacant,,9876543210,owner@example.com,,,Modern 2BHK unit,Yes",
            "Tower A,TRA,Main residential tower,Building Address,5,Wing A,WGA,Wing A description,A102,1,2BHK,850.5,1050.0,2,2,Yes,Yes,TenantOccupied,25000,9876543211,owner2@example.com,9876543212,tenant@example.com,Modern 2BHK unit,Yes",
            "Tower B,TRB,Secondary tower,Building Address 2,7,Wing B,WGB,Wing B description,B201,2,3BHK,1200.0,1450.0,3,3,Yes,Yes,OwnerOccupied,,9876543213,owner3@example.com,,,Spacious 3BHK unit,Yes"
        };

        foreach (var row in sampleRows)
        {
            csvContent.AppendLine(row);
        }

        var content = Encoding.UTF8.GetBytes(csvContent.ToString());

        return new PropertyImportTemplateDto
        {
            FileName = $"PropertyImportTemplate_{DateTime.UtcNow:yyyyMMdd}.csv",
            Content = content,
            ContentType = "text/csv"
        };
    }

    public async Task<PropertyImportHistoryResponseDto> GetImportHistoryAsync(PropertyImportHistorySearchDto searchDto, Guid? societyScope = null)
    {
        try
        {
            // Validate page size
            if (searchDto.PageSize > 100) searchDto.PageSize = 100;
            if (searchDto.PageSize < 1) searchDto.PageSize = 20;
            if (searchDto.Page < 1) searchDto.Page = 1;

            var query = _context.ImportHistories
                .Include(ih => ih.Society)
                .Include(ih => ih.ImportedByUser)
                .Where(ih => ih.ImportType == "Property")
                .AsQueryable();

            // Apply society scope
            if (searchDto.SocietyId.HasValue)
                query = query.Where(ih => ih.SocietyId == searchDto.SocietyId.Value);

            if (societyScope.HasValue)
                query = query.Where(ih => ih.SocietyId == societyScope.Value);

            // Apply filters
            if (searchDto.FromDate.HasValue)
                query = query.Where(ih => ih.StartedAt >= searchDto.FromDate.Value);

            if (searchDto.ToDate.HasValue)
                query = query.Where(ih => ih.StartedAt <= searchDto.ToDate.Value);

            if (!string.IsNullOrEmpty(searchDto.ImportStatus))
                query = query.Where(ih => ih.Status == searchDto.ImportStatus);

            if (searchDto.ImportedBy.HasValue)
                query = query.Where(ih => ih.ImportedBy == searchDto.ImportedBy.Value);

            // Apply sorting
            query = searchDto.SortBy?.ToLower() switch
            {
                "importdate" => searchDto.SortDescending ? query.OrderByDescending(ih => ih.StartedAt) : query.OrderBy(ih => ih.StartedAt),
                "society" => searchDto.SortDescending ? query.OrderByDescending(ih => ih.Society.Name) : query.OrderBy(ih => ih.Society.Name),
                "status" => searchDto.SortDescending ? query.OrderByDescending(ih => ih.Status) : query.OrderBy(ih => ih.Status),
                "totalrecords" => searchDto.SortDescending ? query.OrderByDescending(ih => ih.TotalRecords) : query.OrderBy(ih => ih.TotalRecords),
                _ => searchDto.SortDescending ? query.OrderByDescending(ih => ih.StartedAt) : query.OrderBy(ih => ih.StartedAt)
            };

            // Get total count
            var totalRecords = await query.CountAsync();
            var totalPages = (int)Math.Ceiling((double)totalRecords / searchDto.PageSize);

            // Apply pagination
            var importHistory = await query
                .Skip((searchDto.Page - 1) * searchDto.PageSize)
                .Take(searchDto.PageSize)
                .ToListAsync();

            var historyDtos = importHistory.Select(MapToHistoryDto).ToList();

            return new PropertyImportHistoryResponseDto
            {
                Success = true,
                Message = $"Retrieved {historyDtos.Count} import history records",
                ImportHistory = historyDtos,
                Page = searchDto.Page,
                PageSize = searchDto.PageSize,
                TotalRecords = totalRecords,
                TotalPages = totalPages
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting property import history");
            return new PropertyImportHistoryResponseDto
            {
                Success = false,
                Message = "An error occurred while retrieving import history"
            };
        }
    }

    public async Task<PropertyImportHistoryDto?> GetImportHistoryDetailAsync(Guid importHistoryId, Guid? societyScope = null)
    {
        try
        {
            var importHistory = await _context.ImportHistories
                .Include(ih => ih.Society)
                .Include(ih => ih.ImportedByUser)
                .FirstOrDefaultAsync(ih => ih.ImportHistoryId == importHistoryId && 
                    ih.ImportType == "Property" &&
                    (!societyScope.HasValue || ih.SocietyId == societyScope.Value));

            return importHistory != null ? MapToHistoryDto(importHistory) : null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting property import history detail: {ImportHistoryId}", importHistoryId);
            return null;
        }
    }

    public async Task<byte[]> ExportImportResultAsync(Guid importHistoryId, Guid? societyScope = null)
    {
        try
        {
            var importHistory = await _context.ImportHistories
                .FirstOrDefaultAsync(ih => ih.ImportHistoryId == importHistoryId && 
                    ih.ImportType == "Property" &&
                    (!societyScope.HasValue || ih.SocietyId == societyScope.Value));

            if (importHistory == null)
                return Array.Empty<byte>();

            // Generate CSV content with import results
            var csvContent = new StringBuilder();
            csvContent.AppendLine("UnitNumber,BuildingName,WingName,Floor,UnitType,Status,Messages");

            // This would typically be stored in a separate table or file
            // For now, returning a basic CSV structure
            csvContent.AppendLine($"Sample Result,{importHistory.FileName},Sample Wing,1,2BHK,Success,Successfully imported");

            return Encoding.UTF8.GetBytes(csvContent.ToString());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting import result: {ImportHistoryId}", importHistoryId);
            return Array.Empty<byte>();
        }
    }

    #region Private Methods

    private async Task<List<PropertyImportCsvRecord>> ParseCsvFileAsync(IFormFile csvFile)
    {
        var records = new List<PropertyImportCsvRecord>();

        using var reader = new StreamReader(csvFile.OpenReadStream());
        using var csv = new CsvReader(reader, new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            HeaderValidated = null,
            MissingFieldFound = null,
            BadDataFound = null
        });

        await csv.ReadAsync();
        csv.ReadHeader();

        while (await csv.ReadAsync())
        {
            var record = csv.GetRecord<PropertyImportCsvRecord>();
            if (record != null)
            {
                records.Add(record);
            }
        }

        return records;
    }

    private async Task<List<PropertyImportValidationDto>> ValidateRecordsAsync(List<PropertyImportCsvRecord> records, Guid societyId)
    {
        var validationResults = new List<PropertyImportValidationDto>();
        var existingBuildings = await _context.Buildings
            .Where(b => b.SocietyId == societyId)
            .ToListAsync();

        var existingUnits = await _context.Units
            .Where(u => u.SocietyId == societyId)
            .ToListAsync();

        for (int i = 0; i < records.Count; i++)
        {
            var record = records[i];
            var validation = new PropertyImportValidationDto
            {
                LineNumber = i + 2, // Account for header row
                Record = record
            };

            ValidateRecord(record, validation, existingBuildings, existingUnits);
            validationResults.Add(validation);
        }

        return validationResults;
    }

    private void ValidateRecord(PropertyImportCsvRecord record, PropertyImportValidationDto validation, 
        List<Building> existingBuildings, List<Unit> existingUnits)
    {
        // Required field validations
        if (string.IsNullOrEmpty(record.BuildingName))
            validation.ValidationErrors.Add("BuildingName is required");

        if (string.IsNullOrEmpty(record.UnitNumber))
            validation.ValidationErrors.Add("UnitNumber is required");

        if (!record.Floor.HasValue)
            validation.ValidationErrors.Add("Floor is required");
        else if (record.Floor < 0)
            validation.ValidationErrors.Add("Floor cannot be negative");

        // Check for duplicates
        var duplicateUnit = existingUnits.FirstOrDefault(u => u.UnitNumber == record.UnitNumber);
        if (duplicateUnit != null)
            validation.Warnings.Add($"Unit {record.UnitNumber} already exists");

        // Validate occupancy status
        var validStatuses = new[] { "Vacant", "OwnerOccupied", "TenantOccupied", "UnderMaintenance" };
        if (!string.IsNullOrEmpty(record.OccupancyStatus) && !validStatuses.Contains(record.OccupancyStatus))
            validation.ValidationErrors.Add($"Invalid occupancy status. Valid values: {string.Join(", ", validStatuses)}");

        // Validate boolean fields
        if (!string.IsNullOrEmpty(record.HasBalcony) && !IsValidBoolean(record.HasBalcony))
            validation.ValidationErrors.Add("HasBalcony must be 'Yes' or 'No'");

        if (!string.IsNullOrEmpty(record.HasParking) && !IsValidBoolean(record.HasParking))
            validation.ValidationErrors.Add("HasParking must be 'Yes' or 'No'");

        if (!string.IsNullOrEmpty(record.IsActive) && !IsValidBoolean(record.IsActive))
            validation.ValidationErrors.Add("IsActive must be 'Yes' or 'No'");

        // Validate numeric fields
        if (record.CarpetArea.HasValue && record.CarpetArea <= 0)
            validation.ValidationErrors.Add("CarpetArea must be greater than 0");

        if (record.BuiltUpArea.HasValue && record.BuiltUpArea <= 0)
            validation.ValidationErrors.Add("BuiltUpArea must be greater than 0");

        if (record.MonthlyRent.HasValue && record.MonthlyRent <= 0)
            validation.ValidationErrors.Add("MonthlyRent must be greater than 0");

        // Validate mobile numbers
        if (!string.IsNullOrEmpty(record.OwnerMobile) && !IsValidMobileNumber(record.OwnerMobile))
            validation.ValidationErrors.Add("Invalid owner mobile number format");

        if (!string.IsNullOrEmpty(record.TenantMobile) && !IsValidMobileNumber(record.TenantMobile))
            validation.ValidationErrors.Add("Invalid tenant mobile number format");

        // Validate email addresses
        if (!string.IsNullOrEmpty(record.OwnerEmail) && !IsValidEmail(record.OwnerEmail))
            validation.ValidationErrors.Add("Invalid owner email format");

        if (!string.IsNullOrEmpty(record.TenantEmail) && !IsValidEmail(record.TenantEmail))
            validation.ValidationErrors.Add("Invalid tenant email format");
    }

    private async Task<List<PropertyImportDto>> ProcessImportAsync(List<PropertyImportValidationDto> validationResults, 
        Guid societyId, BulkPropertyImportDto importDto, Guid? currentUserId)
    {
        var results = new List<PropertyImportDto>();

        foreach (var validation in validationResults)
        {
            var result = new PropertyImportDto
            {
                UnitNumber = validation.Record.UnitNumber ?? "Unknown",
                BuildingName = validation.Record.BuildingName ?? "Unknown",
                WingName = validation.Record.WingName,
                Floor = validation.Record.Floor ?? 0,
                UnitType = validation.Record.UnitType,
                CarpetArea = validation.Record.CarpetArea,
                BuiltUpArea = validation.Record.BuiltUpArea
            };

            if (!validation.IsValid)
            {
                result.ImportStatus = "Error";
                result.Messages = validation.ValidationErrors;
                results.Add(result);
                continue;
            }

            try
            {
                // Process the record
                await ProcessSingleRecordAsync(validation.Record, societyId, result, importDto, currentUserId);
            }
            catch (Exception ex)
            {
                result.ImportStatus = "Error";
                result.Messages.Add($"Processing error: {ex.Message}");
                _logger.LogError(ex, "Error processing record: {UnitNumber}", validation.Record.UnitNumber);
            }

            results.Add(result);
        }

        return results;
    }

    private async Task ProcessSingleRecordAsync(PropertyImportCsvRecord record, Guid societyId, 
        PropertyImportDto result, BulkPropertyImportDto importDto, Guid? currentUserId)
    {
        // Check if unit already exists
        var existingUnit = await _context.Units
            .FirstOrDefaultAsync(u => u.SocietyId == societyId && u.UnitNumber == record.UnitNumber);

        if (existingUnit != null)
        {
            if (importDto.SkipDuplicates)
            {
                result.ImportStatus = "Skipped";
                result.Messages.Add("Unit already exists - skipped");
                return;
            }
            else if (importDto.UpdateExisting)
            {
                // Update existing unit
                await UpdateExistingUnit(existingUnit, record, result);
                return;
            }
            else
            {
                result.ImportStatus = "Error";
                result.Messages.Add("Unit already exists");
                return;
            }
        }

        // Create new entities
        var building = await GetOrCreateBuildingAsync(record, societyId, currentUserId);
        result.BuildingId = building.BuildingId;

        Wing? wing = null;
        if (!string.IsNullOrEmpty(record.WingName))
        {
            wing = await GetOrCreateWingAsync(record, building.BuildingId, currentUserId);
            result.WingId = wing.WingId;
        }

        var unit = await CreateUnitAsync(record, societyId, building.BuildingId, wing?.WingId, currentUserId);
        result.UnitId = unit.UnitId;
        result.ImportStatus = "Success";
        result.Messages.Add("Unit created successfully");
    }

    private async Task<Building> GetOrCreateBuildingAsync(PropertyImportCsvRecord record, Guid societyId, Guid? currentUserId)
    {
        var existing = await _context.Buildings
            .FirstOrDefaultAsync(b => b.SocietyId == societyId && 
                (b.Name == record.BuildingName || b.BuildingNumber == record.BuildingCode));

        if (existing != null)
        {
            return existing;
        }

        var building = new Building
        {
            BuildingId = Guid.NewGuid(),
            SocietyId = societyId,
            Name = record.BuildingName!,
            BuildingNumber = record.BuildingCode,
            Description = record.BuildingDescription,
            Address = record.BuildingAddress,
            TotalFloors = record.BuildingFloors ?? 1,
            IsActive = ParseBoolean(record.IsActive, true),
            CreatedAt = DateTime.UtcNow
        };

        _context.Buildings.Add(building);
        await _context.SaveChangesAsync();

        return building;
    }

    private async Task<Wing> GetOrCreateWingAsync(PropertyImportCsvRecord record, Guid buildingId, Guid? currentUserId)
    {
        var existing = await _context.Wings
            .FirstOrDefaultAsync(w => w.BuildingId == buildingId && 
                (w.Name == record.WingName || w.WingCode == record.WingCode));

        if (existing != null)
        {
            return existing;
        }

        var wing = new Wing
        {
            WingId = Guid.NewGuid(),
            BuildingId = buildingId,
            Name = record.WingName!,
            WingCode = record.WingCode,
            Description = record.WingDescription,
            IsActive = ParseBoolean(record.IsActive, true),
            CreatedAt = DateTime.UtcNow
        };

        _context.Wings.Add(wing);
        await _context.SaveChangesAsync();

        return wing;
    }

    private async Task<Unit> CreateUnitAsync(PropertyImportCsvRecord record, Guid societyId, 
        Guid buildingId, Guid? wingId, Guid? currentUserId)
    {
        var unit = new Unit
        {
            UnitId = Guid.NewGuid(),
            SocietyId = societyId,
            BuildingId = buildingId,
            WingId = wingId,
            UnitNumber = record.UnitNumber!,
            Floor = record.Floor!.Value,
            UnitType = record.UnitType,
            CarpetArea = record.CarpetArea,
            BuiltUpArea = record.BuiltUpArea,
            Bedrooms = record.Bedrooms,
            Bathrooms = record.Bathrooms,
            HasBalcony = ParseBoolean(record.HasBalcony),
            HasParking = ParseBoolean(record.HasParking),
            OccupancyStatus = record.OccupancyStatus ?? "Vacant",
            MonthlyRent = record.MonthlyRent,
            Description = record.Description,
            IsActive = ParseBoolean(record.IsActive, true),
            CreatedAt = DateTime.UtcNow
        };

        _context.Units.Add(unit);
        await _context.SaveChangesAsync();

        return unit;
    }

    private async Task UpdateExistingUnit(Unit existingUnit, PropertyImportCsvRecord record, PropertyImportDto result)
    {
        // Update unit properties
        if (record.Floor.HasValue) existingUnit.Floor = record.Floor.Value;
        if (!string.IsNullOrEmpty(record.UnitType)) existingUnit.UnitType = record.UnitType;
        if (record.CarpetArea.HasValue) existingUnit.CarpetArea = record.CarpetArea;
        if (record.BuiltUpArea.HasValue) existingUnit.BuiltUpArea = record.BuiltUpArea;
        if (record.Bedrooms.HasValue) existingUnit.Bedrooms = record.Bedrooms;
        if (record.Bathrooms.HasValue) existingUnit.Bathrooms = record.Bathrooms;
        if (!string.IsNullOrEmpty(record.HasBalcony)) existingUnit.HasBalcony = ParseBoolean(record.HasBalcony);
        if (!string.IsNullOrEmpty(record.HasParking)) existingUnit.HasParking = ParseBoolean(record.HasParking);
        if (!string.IsNullOrEmpty(record.OccupancyStatus)) existingUnit.OccupancyStatus = record.OccupancyStatus;
        if (record.MonthlyRent.HasValue) existingUnit.MonthlyRent = record.MonthlyRent;
        if (!string.IsNullOrEmpty(record.Description)) existingUnit.Description = record.Description;
        if (!string.IsNullOrEmpty(record.IsActive)) existingUnit.IsActive = ParseBoolean(record.IsActive, true);

        existingUnit.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        result.UnitId = existingUnit.UnitId;
        result.ImportStatus = "Success";
        result.Messages.Add("Unit updated successfully");
    }

    private async Task<ImportHistory> CreateImportHistoryAsync(Guid societyId, BulkPropertyImportDto importDto, 
        PropertyImportResponseDto response, Guid? currentUserId)
    {
        var importHistory = new ImportHistory
        {
            ImportHistoryId = Guid.NewGuid(),
            ImportId = Guid.NewGuid().ToString(),
            SocietyId = societyId,
            ImportType = "Property",
            FileName = importDto.CsvFile.FileName,
            TotalRecords = response.TotalRecords,
            ProcessedRecords = response.ProcessedRecords,
            SuccessfulRecords = response.SuccessfulImports,
            FailedRecords = response.Errors,
            Status = response.Success ? "COMPLETED" : "FAILED",
            StartedAt = DateTime.UtcNow,
            CompletedAt = DateTime.UtcNow,
            ImportedBy = currentUserId ?? Guid.Empty,
            ErrorDetails = response.ValidationErrors.Any() ? 
                System.Text.Json.JsonSerializer.Serialize(response.ValidationErrors) : null,
            ImportSettings = System.Text.Json.JsonSerializer.Serialize(new { 
                SkipDuplicates = importDto.SkipDuplicates, 
                UpdateExisting = importDto.UpdateExisting,
                Notes = importDto.Notes
            }),
            ImportResults = System.Text.Json.JsonSerializer.Serialize(new {
                Stats = response.Stats,
                ProcessingTime = response.Stats.ProcessingTime.TotalMilliseconds
            })
        };

        _context.ImportHistories.Add(importHistory);
        await _context.SaveChangesAsync();

        return importHistory;
    }

    private async Task<string?> GenerateResultCsvAsync(List<PropertyImportDto> results, Guid? importHistoryId)
    {
        try
        {
            var csvContent = new StringBuilder();
            csvContent.AppendLine("UnitNumber,BuildingName,WingName,Floor,UnitType,Status,Messages");

            foreach (var result in results)
            {
                var messages = string.Join("; ", result.Messages);
                csvContent.AppendLine($"{result.UnitNumber},{result.BuildingName},{result.WingName},{result.Floor},{result.UnitType},{result.ImportStatus},\"{messages}\"");
            }

            // In a real implementation, you would save this to blob storage and return the URL
            return $"import-results/{importHistoryId}.csv";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating result CSV");
            return null;
        }
    }

    private PropertyImportStatsDto CalculateStats(List<PropertyImportDto> results, TimeSpan processingTime)
    {
        var stats = new PropertyImportStatsDto
        {
            ProcessingTime = processingTime,
            BuildingsCreated = results.Count(r => r.BuildingId.HasValue && r.ImportStatus == "Success"),
            UnitsCreated = results.Count(r => r.UnitId.HasValue && r.ImportStatus == "Success"),
            DuplicatesFound = results.Count(r => r.ImportStatus == "Skipped"),
            ValidationFailures = results.Count(r => r.ImportStatus == "Error")
        };

        stats.UnitsByType = results
            .Where(r => !string.IsNullOrEmpty(r.UnitType))
            .GroupBy(r => r.UnitType!)
            .ToDictionary(g => g.Key, g => g.Count());

        stats.UnitsByFloor = results
            .GroupBy(r => r.Floor)
            .ToDictionary(g => g.Key, g => g.Count());

        stats.ErrorsByType = results
            .Where(r => r.ImportStatus == "Error")
            .SelectMany(r => r.Messages)
            .GroupBy(m => m)
            .ToDictionary(g => g.Key, g => g.Count());

        return stats;
    }

    private PropertyImportHistoryDto MapToHistoryDto(ImportHistory importHistory)
    {
        return new PropertyImportHistoryDto
        {
            ImportHistoryId = importHistory.ImportHistoryId,
            SocietyId = importHistory.SocietyId,
            SocietyName = importHistory.Society?.Name ?? "Unknown",
            FileName = importHistory.FileName ?? "Unknown",
            TotalRecords = importHistory.TotalRecords,
            SuccessfulImports = importHistory.SuccessfulRecords,
            Warnings = 0, // Calculate from ImportResults JSON if needed
            Errors = importHistory.FailedRecords,
            Skipped = importHistory.TotalRecords - importHistory.ProcessedRecords,
            Status = importHistory.Status,
            ImportDate = importHistory.StartedAt,
            ImportedBy = importHistory.ImportedBy,
            ImportedByName = importHistory.ImportedByUser?.FullName,
            Notes = ExtractNotesFromSettings(importHistory.ImportSettings),
            ProcessingTime = importHistory.Duration ?? TimeSpan.Zero,
            TimeAgo = GetTimeAgoString(importHistory.StartedAt)
        };
    }

    private static string? ExtractNotesFromSettings(string? importSettings)
    {
        if (string.IsNullOrEmpty(importSettings))
            return null;

        try
        {
            var settings = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, object>>(importSettings);
            return settings?.ContainsKey("Notes") == true ? settings["Notes"]?.ToString() : null;
        }
        catch
        {
            return null;
        }
    }

    private static bool IsValidBoolean(string value)
    {
        return string.Equals(value, "Yes", StringComparison.OrdinalIgnoreCase) || 
               string.Equals(value, "No", StringComparison.OrdinalIgnoreCase);
    }

    private static bool ParseBoolean(string? value, bool defaultValue = false)
    {
        if (string.IsNullOrEmpty(value)) return defaultValue;
        return string.Equals(value, "Yes", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsValidMobileNumber(string mobile)
    {
        // Simple validation - adjust based on your requirements
        return !string.IsNullOrEmpty(mobile) && mobile.Length >= 10 && mobile.All(char.IsDigit);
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

    private static string GetTimeAgoString(DateTime dateTime)
    {
        var timeSpan = DateTime.UtcNow - dateTime;

        if (timeSpan.TotalDays >= 365)
            return $"{(int)(timeSpan.TotalDays / 365)} year{((int)(timeSpan.TotalDays / 365) == 1 ? "" : "s")} ago";

        if (timeSpan.TotalDays >= 30)
            return $"{(int)(timeSpan.TotalDays / 30)} month{((int)(timeSpan.TotalDays / 30) == 1 ? "" : "s")} ago";

        if (timeSpan.TotalDays >= 1)
            return $"{(int)timeSpan.TotalDays} day{((int)timeSpan.TotalDays == 1 ? "" : "s")} ago";

        if (timeSpan.TotalHours >= 1)
            return $"{(int)timeSpan.TotalHours} hour{((int)timeSpan.TotalHours == 1 ? "" : "s")} ago";

        if (timeSpan.TotalMinutes >= 1)
            return $"{(int)timeSpan.TotalMinutes} minute{((int)timeSpan.TotalMinutes == 1 ? "" : "s")} ago";

        return "Just now";
    }

    #endregion
}