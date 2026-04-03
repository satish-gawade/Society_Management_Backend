using Microsoft.EntityFrameworkCore;
using Society_Management.Data;
using Society_Management.Models.Entities;
using Society_Management.Models.DTOs.Society;

namespace Society_Management.Services;

public interface ISocietyService
{
    Task<SocietyResponseDto> CreateSocietyAsync(CreateSocietyDto createDto);
    Task<SocietyResponseDto> GetSocietyAsync(Guid societyId);
    Task<SocietyResponseDto> UpdateSocietyAsync(Guid societyId, UpdateSocietyDto updateDto);
    Task<SocietyResponseDto> DeleteSocietyAsync(Guid societyId);
    Task<SocietyResponseDto> GetSocietiesAsync(SocietySearchDto searchDto);
    Task<SocietyStatsDto> GetSocietyStatsAsync();
    Task<bool> SocietyExistsAsync(Guid societyId);
    Task<bool> RegistrationNumberExistsAsync(string registrationNumber, Guid? excludeSocietyId = null);
}

public class SocietyService : ISocietyService
{
    private readonly SocietyManagementDbContext _context;
    private readonly ILogger<SocietyService> _logger;

    public SocietyService(SocietyManagementDbContext context, ILogger<SocietyService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<SocietyResponseDto> CreateSocietyAsync(CreateSocietyDto createDto)
    {
        try
        {
            // Validate unique registration number if provided
            if (!string.IsNullOrEmpty(createDto.RegistrationNumber))
            {
                var registrationExists = await RegistrationNumberExistsAsync(createDto.RegistrationNumber);
                if (registrationExists)
                {
                    return new SocietyResponseDto
                    {
                        Success = false,
                        Message = "A society with this registration number already exists"
                    };
                }
            }

            // Validate unique society name
            var nameExists = await _context.Societies
                .AnyAsync(s => s.Name.ToLower() == createDto.Name.ToLower());
            
            if (nameExists)
            {
                return new SocietyResponseDto
                {
                    Success = false,
                    Message = "A society with this name already exists"
                };
            }

            // Create new society
            var society = new Society
            {
                SocietyId = Guid.NewGuid(),
                Name = createDto.Name.Trim(),
                RegistrationNumber = createDto.RegistrationNumber?.Trim(),
                Address = createDto.Address?.Trim(),
                City = createDto.City?.Trim(),
                State = createDto.State?.Trim(),
                PinCode = createDto.PinCode?.Trim(),
                Country = createDto.Country?.Trim() ?? "India",
                ContactEmail = createDto.ContactEmail?.Trim().ToLower(),
                ContactPhone = createDto.ContactPhone?.Trim(),
                ContactPersonName = createDto.ContactPersonName?.Trim(),
                ContactPersonDesignation = createDto.ContactPersonDesignation?.Trim(),
                GstNumber = createDto.GstNumber?.Trim().ToUpper(),
                PanNumber = createDto.PanNumber?.Trim().ToUpper(),
                TanNumber = createDto.TanNumber?.Trim().ToUpper(),
                TotalBuildings = createDto.TotalBuildings,
                TotalUnits = createDto.TotalUnits,
                EstablishedDate = createDto.EstablishedDate,
                Description = createDto.Description?.Trim(),
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            _context.Societies.Add(society);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Society created successfully: {SocietyName} with ID: {SocietyId}", 
                society.Name, society.SocietyId);

            var societyDto = MapToSocietyDto(society);

            return new SocietyResponseDto
            {
                Success = true,
                Message = "Society created successfully",
                Society = societyDto
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating society: {SocietyName}", createDto.Name);
            return new SocietyResponseDto
            {
                Success = false,
                Message = "An error occurred while creating the society"
            };
        }
    }

    public async Task<SocietyResponseDto> GetSocietyAsync(Guid societyId)
    {
        try
        {
            var society = await _context.Societies
                .FirstOrDefaultAsync(s => s.SocietyId == societyId);

            if (society == null)
            {
                return new SocietyResponseDto
                {
                    Success = false,
                    Message = "Society not found"
                };
            }

            var societyDto = MapToSocietyDto(society);

            return new SocietyResponseDto
            {
                Success = true,
                Message = "Society retrieved successfully",
                Society = societyDto
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting society: {SocietyId}", societyId);
            return new SocietyResponseDto
            {
                Success = false,
                Message = "An error occurred while retrieving the society"
            };
        }
    }

    public async Task<SocietyResponseDto> UpdateSocietyAsync(Guid societyId, UpdateSocietyDto updateDto)
    {
        try
        {
            var society = await _context.Societies
                .FirstOrDefaultAsync(s => s.SocietyId == societyId);

            if (society == null)
            {
                return new SocietyResponseDto
                {
                    Success = false,
                    Message = "Society not found"
                };
            }

            // Validate unique registration number if provided and changed
            if (!string.IsNullOrEmpty(updateDto.RegistrationNumber) && 
                updateDto.RegistrationNumber != society.RegistrationNumber)
            {
                var registrationExists = await RegistrationNumberExistsAsync(updateDto.RegistrationNumber, societyId);
                if (registrationExists)
                {
                    return new SocietyResponseDto
                    {
                        Success = false,
                        Message = "A society with this registration number already exists"
                    };
                }
            }

            // Validate unique society name if changed
            if (!string.IsNullOrEmpty(updateDto.Name) && 
                updateDto.Name.ToLower() != society.Name.ToLower())
            {
                var nameExists = await _context.Societies
                    .AnyAsync(s => s.Name.ToLower() == updateDto.Name.ToLower() && s.SocietyId != societyId);
                
                if (nameExists)
                {
                    return new SocietyResponseDto
                    {
                        Success = false,
                        Message = "A society with this name already exists"
                    };
                }
            }

            // Update properties
            if (!string.IsNullOrEmpty(updateDto.Name))
                society.Name = updateDto.Name.Trim();
            
            if (updateDto.RegistrationNumber != null)
                society.RegistrationNumber = updateDto.RegistrationNumber.Trim();
            
            if (updateDto.Address != null)
                society.Address = updateDto.Address.Trim();
            
            if (updateDto.City != null)
                society.City = updateDto.City.Trim();
            
            if (updateDto.State != null)
                society.State = updateDto.State.Trim();
            
            if (updateDto.PinCode != null)
                society.PinCode = updateDto.PinCode.Trim();
            
            if (updateDto.Country != null)
                society.Country = updateDto.Country.Trim();
            
            if (updateDto.ContactEmail != null)
                society.ContactEmail = updateDto.ContactEmail.Trim().ToLower();
            
            if (updateDto.ContactPhone != null)
                society.ContactPhone = updateDto.ContactPhone.Trim();
            
            if (updateDto.ContactPersonName != null)
                society.ContactPersonName = updateDto.ContactPersonName.Trim();
            
            if (updateDto.ContactPersonDesignation != null)
                society.ContactPersonDesignation = updateDto.ContactPersonDesignation.Trim();
            
            if (updateDto.GstNumber != null)
                society.GstNumber = updateDto.GstNumber.Trim().ToUpper();
            
            if (updateDto.PanNumber != null)
                society.PanNumber = updateDto.PanNumber.Trim().ToUpper();
            
            if (updateDto.TanNumber != null)
                society.TanNumber = updateDto.TanNumber.Trim().ToUpper();
            
            if (updateDto.TotalBuildings.HasValue)
                society.TotalBuildings = updateDto.TotalBuildings.Value;
            
            if (updateDto.TotalUnits.HasValue)
                society.TotalUnits = updateDto.TotalUnits.Value;
            
            if (updateDto.EstablishedDate.HasValue)
                society.EstablishedDate = updateDto.EstablishedDate.Value;
            
            if (updateDto.Description != null)
                society.Description = updateDto.Description.Trim();
            
            if (updateDto.IsActive.HasValue)
                society.IsActive = updateDto.IsActive.Value;

            society.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            _logger.LogInformation("Society updated successfully: {SocietyId}", societyId);

            var societyDto = MapToSocietyDto(society);

            return new SocietyResponseDto
            {
                Success = true,
                Message = "Society updated successfully",
                Society = societyDto
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating society: {SocietyId}", societyId);
            return new SocietyResponseDto
            {
                Success = false,
                Message = "An error occurred while updating the society"
            };
        }
    }

    public async Task<SocietyResponseDto> DeleteSocietyAsync(Guid societyId)
    {
        try
        {
            var society = await _context.Societies
                .Include(s => s.Users)
                .Include(s => s.Buildings)
                .Include(s => s.Units)
                .FirstOrDefaultAsync(s => s.SocietyId == societyId);

            if (society == null)
            {
                return new SocietyResponseDto
                {
                    Success = false,
                    Message = "Society not found"
                };
            }

            // Check if society has associated data
            var hasUsers = society.Users.Any();
            var hasBuildings = society.Buildings.Any();
            var hasUnits = society.Units.Any();

            if (hasUsers || hasBuildings || hasUnits)
            {
                return new SocietyResponseDto
                {
                    Success = false,
                    Message = "Cannot delete society. It has associated users, buildings, or units. Please deactivate instead."
                };
            }

            _context.Societies.Remove(society);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Society deleted successfully: {SocietyId}", societyId);

            return new SocietyResponseDto
            {
                Success = true,
                Message = "Society deleted successfully"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting society: {SocietyId}", societyId);
            return new SocietyResponseDto
            {
                Success = false,
                Message = "An error occurred while deleting the society"
            };
        }
    }

    public async Task<SocietyResponseDto> GetSocietiesAsync(SocietySearchDto searchDto)
    {
        try
        {
            // Validate page size
            if (searchDto.PageSize > 100) searchDto.PageSize = 100;
            if (searchDto.PageSize < 1) searchDto.PageSize = 20;
            if (searchDto.Page < 1) searchDto.Page = 1;

            var query = _context.Societies.AsQueryable();

            // Apply filters
            if (!string.IsNullOrEmpty(searchDto.Name))
            {
                query = query.Where(s => s.Name.Contains(searchDto.Name));
            }

            if (!string.IsNullOrEmpty(searchDto.RegistrationNumber))
            {
                query = query.Where(s => s.RegistrationNumber != null && 
                    s.RegistrationNumber.Contains(searchDto.RegistrationNumber));
            }

            if (!string.IsNullOrEmpty(searchDto.City))
            {
                query = query.Where(s => s.City != null && s.City.Contains(searchDto.City));
            }

            if (!string.IsNullOrEmpty(searchDto.State))
            {
                query = query.Where(s => s.State != null && s.State.Contains(searchDto.State));
            }

            if (searchDto.IsActive.HasValue)
            {
                query = query.Where(s => s.IsActive == searchDto.IsActive.Value);
            }

            if (searchDto.CreatedAfter.HasValue)
            {
                query = query.Where(s => s.CreatedAt >= searchDto.CreatedAfter.Value);
            }

            if (searchDto.CreatedBefore.HasValue)
            {
                query = query.Where(s => s.CreatedAt <= searchDto.CreatedBefore.Value);
            }

            // Get total count
            var totalRecords = await query.CountAsync();
            var totalPages = (int)Math.Ceiling((double)totalRecords / searchDto.PageSize);

            // Apply sorting
            query = searchDto.SortBy.ToLower() switch
            {
                "name" => searchDto.SortDescending 
                    ? query.OrderByDescending(s => s.Name)
                    : query.OrderBy(s => s.Name),
                "registrationnumber" => searchDto.SortDescending 
                    ? query.OrderByDescending(s => s.RegistrationNumber)
                    : query.OrderBy(s => s.RegistrationNumber),
                "city" => searchDto.SortDescending 
                    ? query.OrderByDescending(s => s.City)
                    : query.OrderBy(s => s.City),
                "state" => searchDto.SortDescending 
                    ? query.OrderByDescending(s => s.State)
                    : query.OrderBy(s => s.State),
                _ => searchDto.SortDescending 
                    ? query.OrderByDescending(s => s.CreatedAt)
                    : query.OrderBy(s => s.CreatedAt)
            };

            // Apply pagination
            var societies = await query
                .Skip((searchDto.Page - 1) * searchDto.PageSize)
                .Take(searchDto.PageSize)
                .ToListAsync();

            var societyDtos = societies.Select(MapToSocietyListDto).ToList();

            return new SocietyResponseDto
            {
                Success = true,
                Message = $"Retrieved {societyDtos.Count} societies",
                Societies = societyDtos,
                Page = searchDto.Page,
                PageSize = searchDto.PageSize,
                TotalRecords = totalRecords,
                TotalPages = totalPages
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting societies");
            return new SocietyResponseDto
            {
                Success = false,
                Message = "An error occurred while retrieving societies"
            };
        }
    }

    public async Task<SocietyStatsDto> GetSocietyStatsAsync()
    {
        try
        {
            var totalSocieties = await _context.Societies.CountAsync();
            var activeSocieties = await _context.Societies.CountAsync(s => s.IsActive);
            var inactiveSocieties = totalSocieties - activeSocieties;
            
            var totalBuildings = await _context.Societies
                .Where(s => s.TotalBuildings.HasValue)
                .SumAsync(s => s.TotalBuildings.Value);
            
            var totalUnits = await _context.Societies
                .Where(s => s.TotalUnits.HasValue)
                .SumAsync(s => s.TotalUnits.Value);

            var societiesByState = await _context.Societies
                .Where(s => !string.IsNullOrEmpty(s.State))
                .GroupBy(s => s.State)
                .Select(g => new { State = g.Key!, Count = g.Count() })
                .ToDictionaryAsync(x => x.State, x => x.Count);

            var societiesByCity = await _context.Societies
                .Where(s => !string.IsNullOrEmpty(s.City))
                .GroupBy(s => s.City)
                .Select(g => new { City = g.Key!, Count = g.Count() })
                .Take(10)
                .ToDictionaryAsync(x => x.City, x => x.Count);

            var recentSocieties = await _context.Societies
                .OrderByDescending(s => s.CreatedAt)
                .Take(5)
                .Select(s => MapToSocietyListDto(s))
                .ToListAsync();

            var largestSocieties = await _context.Societies
                .Where(s => s.TotalUnits.HasValue)
                .OrderByDescending(s => s.TotalUnits)
                .Take(5)
                .Select(s => MapToSocietyListDto(s))
                .ToListAsync();

            return new SocietyStatsDto
            {
                TotalSocieties = totalSocieties,
                ActiveSocieties = activeSocieties,
                InactiveSocieties = inactiveSocieties,
                TotalBuildings = totalBuildings,
                TotalUnits = totalUnits,
                SocietiesByState = societiesByState,
                SocietiesByCity = societiesByCity,
                RecentSocieties = recentSocieties,
                LargestSocieties = largestSocieties
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting society statistics");
            return new SocietyStatsDto();
        }
    }

    public async Task<bool> SocietyExistsAsync(Guid societyId)
    {
        try
        {
            return await _context.Societies.AnyAsync(s => s.SocietyId == societyId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking if society exists: {SocietyId}", societyId);
            return false;
        }
    }

    public async Task<bool> RegistrationNumberExistsAsync(string registrationNumber, Guid? excludeSocietyId = null)
    {
        try
        {
            var query = _context.Societies
                .Where(s => s.RegistrationNumber == registrationNumber);

            if (excludeSocietyId.HasValue)
            {
                query = query.Where(s => s.SocietyId != excludeSocietyId.Value);
            }

            return await query.AnyAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking registration number existence: {RegistrationNumber}", registrationNumber);
            return false;
        }
    }

    private static SocietyDto MapToSocietyDto(Society society)
    {
        return new SocietyDto
        {
            SocietyId = society.SocietyId,
            Name = society.Name,
            RegistrationNumber = society.RegistrationNumber,
            Address = society.Address,
            City = society.City,
            State = society.State,
            PinCode = society.PinCode,
            Country = society.Country,
            ContactEmail = society.ContactEmail,
            ContactPhone = society.ContactPhone,
            ContactPersonName = society.ContactPersonName,
            ContactPersonDesignation = society.ContactPersonDesignation,
            GstNumber = society.GstNumber,
            PanNumber = society.PanNumber,
            TanNumber = society.TanNumber,
            TotalBuildings = society.TotalBuildings,
            TotalUnits = society.TotalUnits,
            EstablishedDate = society.EstablishedDate,
            Description = society.Description,
            IsActive = society.IsActive,
            CreatedAt = society.CreatedAt,
            UpdatedAt = society.UpdatedAt,
            FormattedAddress = FormatAddress(society),
            TimeAgo = GetTimeAgoString(society.CreatedAt)
        };
    }

    private static SocietyListDto MapToSocietyListDto(Society society)
    {
        return new SocietyListDto
        {
            SocietyId = society.SocietyId,
            Name = society.Name,
            RegistrationNumber = society.RegistrationNumber,
            City = society.City,
            State = society.State,
            ContactEmail = society.ContactEmail,
            ContactPhone = society.ContactPhone,
            TotalBuildings = society.TotalBuildings,
            TotalUnits = society.TotalUnits,
            IsActive = society.IsActive,
            CreatedAt = society.CreatedAt,
            FormattedAddress = FormatAddress(society),
            TimeAgo = GetTimeAgoString(society.CreatedAt)
        };
    }

    private static string FormatAddress(Society society)
    {
        var parts = new List<string>();

        if (!string.IsNullOrEmpty(society.Address))
            parts.Add(society.Address);
        
        if (!string.IsNullOrEmpty(society.City))
            parts.Add(society.City);
        
        if (!string.IsNullOrEmpty(society.State))
            parts.Add(society.State);
        
        if (!string.IsNullOrEmpty(society.PinCode))
            parts.Add(society.PinCode);

        return string.Join(", ", parts);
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
}