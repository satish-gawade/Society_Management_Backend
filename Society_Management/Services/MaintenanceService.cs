using Microsoft.EntityFrameworkCore;
using Society_Management.Data;
using Society_Management.Models.Entities;
using Society_Management.Models.DTOs.Maintenance;

namespace Society_Management.Services;

public interface IMaintenanceService
{
    // CRUD operations
    Task<MaintenanceSettingResponseDto> CreateMaintenanceSettingAsync(Guid societyId, CreateMaintenanceSettingDto createDto);
    Task<MaintenanceSettingResponseDto> GetMaintenanceSettingAsync(Guid settingId, Guid? societyScope = null);
    Task<MaintenanceSettingResponseDto> UpdateMaintenanceSettingAsync(Guid settingId, UpdateMaintenanceSettingDto updateDto, Guid? societyScope = null);
    Task<MaintenanceSettingResponseDto> DeleteMaintenanceSettingAsync(Guid settingId, Guid? societyScope = null);
    Task<MaintenanceSettingResponseDto> GetMaintenanceSettingsAsync(Guid? societyId, MaintenanceSettingSearchDto searchDto, Guid? societyScope = null);
    
    // Utility methods
    Task<MaintenanceStatsDto> GetMaintenanceStatsAsync(Guid? societyId = null, Guid? societyScope = null);
    Task<MaintenanceCalculationResultDto> CalculateMaintenanceAsync(Guid settingId, MaintenanceCalculationDto calculationDto, Guid? societyScope = null);
    Task<bool> MaintenanceSettingExistsAsync(Guid settingId, Guid? societyScope = null);
    Task<bool> MaintenanceNameExistsAsync(Guid societyId, string name, Guid? excludeSettingId = null);
    Task<List<MaintenanceSettingListDto>> GetActiveSettingsForSocietyAsync(Guid societyId);
}

public class MaintenanceService : IMaintenanceService
{
    private readonly SocietyManagementDbContext _context;
    private readonly ILogger<MaintenanceService> _logger;

    public MaintenanceService(SocietyManagementDbContext context, ILogger<MaintenanceService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<MaintenanceSettingResponseDto> CreateMaintenanceSettingAsync(Guid societyId, CreateMaintenanceSettingDto createDto)
    {
        try
        {
            // Verify society exists
            var society = await _context.Societies.FirstOrDefaultAsync(s => s.SocietyId == societyId);
            if (society == null)
            {
                return new MaintenanceSettingResponseDto
                {
                    Success = false,
                    Message = "Society not found"
                };
            }

            // Check if maintenance setting name already exists
            var nameExists = await MaintenanceNameExistsAsync(societyId, createDto.Name);
            if (nameExists)
            {
                return new MaintenanceSettingResponseDto
                {
                    Success = false,
                    Message = "A maintenance setting with this name already exists"
                };
            }

            // Validate late fee configuration
            var validation = ValidateLateFeeConfiguration(createDto.EnableLateFee, createDto.LateFeeType, 
                createDto.LateFeeAmount, createDto.LateFeePercentage);
            if (!validation.IsValid)
            {
                return new MaintenanceSettingResponseDto
                {
                    Success = false,
                    Message = validation.Message
                };
            }

            // Validate charge type and rate configuration
            if (createDto.ChargeType == "PerSqFt" && (!createDto.RatePerSqFt.HasValue || createDto.RatePerSqFt <= 0))
            {
                return new MaintenanceSettingResponseDto
                {
                    Success = false,
                    Message = "Rate per square feet is required when charge type is PerSqFt"
                };
            }

            var setting = new MaintenanceSetting
            {
                SettingId = Guid.NewGuid(),
                SocietyId = societyId,
                Name = createDto.Name.Trim(),
                Description = createDto.Description?.Trim(),
                BaseAmount = createDto.BaseAmount,
                ChargeFrequency = createDto.ChargeFrequency,
                ChargeType = createDto.ChargeType,
                RatePerSqFt = createDto.RatePerSqFt,
                DueDay = createDto.DueDay,
                GracePeriodDays = createDto.GracePeriodDays,
                EnableLateFee = createDto.EnableLateFee,
                LateFeeType = createDto.LateFeeType,
                LateFeeAmount = createDto.LateFeeAmount,
                LateFeePercentage = createDto.LateFeePercentage,
                MaxLateFee = createDto.MaxLateFee,
                ApplicableToUnits = createDto.ApplicableToUnits,
                AutoGenerateBills = createDto.AutoGenerateBills,
                BillGenerationDay = createDto.BillGenerationDay,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            _context.MaintenanceSettings.Add(setting);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Maintenance setting created successfully: {SettingName} in society: {SocietyId}", 
                setting.Name, societyId);

            var createdSetting = await GetMaintenanceSettingWithDetailsAsync(setting.SettingId);
            var settingDto = await MapToMaintenanceSettingDtoAsync(createdSetting!);

            return new MaintenanceSettingResponseDto
            {
                Success = true,
                Message = "Maintenance setting created successfully",
                Setting = settingDto
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating maintenance setting: {SettingName} in society: {SocietyId}", 
                createDto.Name, societyId);
            return new MaintenanceSettingResponseDto
            {
                Success = false,
                Message = "An error occurred while creating the maintenance setting"
            };
        }
    }

    public async Task<MaintenanceSettingResponseDto> GetMaintenanceSettingAsync(Guid settingId, Guid? societyScope = null)
    {
        try
        {
            var query = _context.MaintenanceSettings
                .Include(m => m.Society)
                .AsQueryable();

            if (societyScope.HasValue)
            {
                query = query.Where(m => m.SocietyId == societyScope.Value);
            }

            var setting = await query.FirstOrDefaultAsync(m => m.SettingId == settingId);

            if (setting == null)
            {
                return new MaintenanceSettingResponseDto
                {
                    Success = false,
                    Message = "Maintenance setting not found"
                };
            }

            var settingDto = await MapToMaintenanceSettingDtoAsync(setting);

            return new MaintenanceSettingResponseDto
            {
                Success = true,
                Message = "Maintenance setting retrieved successfully",
                Setting = settingDto
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting maintenance setting: {SettingId}", settingId);
            return new MaintenanceSettingResponseDto
            {
                Success = false,
                Message = "An error occurred while retrieving the maintenance setting"
            };
        }
    }

    public async Task<MaintenanceSettingResponseDto> UpdateMaintenanceSettingAsync(Guid settingId, UpdateMaintenanceSettingDto updateDto, Guid? societyScope = null)
    {
        try
        {
            var query = _context.MaintenanceSettings.AsQueryable();

            if (societyScope.HasValue)
            {
                query = query.Where(m => m.SocietyId == societyScope.Value);
            }

            var setting = await query.FirstOrDefaultAsync(m => m.SettingId == settingId);

            if (setting == null)
            {
                return new MaintenanceSettingResponseDto
                {
                    Success = false,
                    Message = "Maintenance setting not found"
                };
            }

            // Check name uniqueness if name is being updated
            if (!string.IsNullOrEmpty(updateDto.Name) && updateDto.Name.Trim() != setting.Name)
            {
                var nameExists = await MaintenanceNameExistsAsync(setting.SocietyId, updateDto.Name, settingId);
                if (nameExists)
                {
                    return new MaintenanceSettingResponseDto
                    {
                        Success = false,
                        Message = "A maintenance setting with this name already exists"
                    };
                }
            }

            // Validate late fee configuration if being updated
            if (updateDto.EnableLateFee.HasValue)
            {
                var lateFeeType = updateDto.LateFeeType ?? setting.LateFeeType;
                var lateFeeAmount = updateDto.LateFeeAmount ?? setting.LateFeeAmount;
                var lateFeePercentage = updateDto.LateFeePercentage ?? setting.LateFeePercentage;

                var validation = ValidateLateFeeConfiguration(updateDto.EnableLateFee.Value, lateFeeType, 
                    lateFeeAmount, lateFeePercentage);
                if (!validation.IsValid)
                {
                    return new MaintenanceSettingResponseDto
                    {
                        Success = false,
                        Message = validation.Message
                    };
                }
            }

            // Update properties
            if (!string.IsNullOrEmpty(updateDto.Name))
                setting.Name = updateDto.Name.Trim();
            
            if (updateDto.Description != null)
                setting.Description = updateDto.Description.Trim();
            
            if (updateDto.BaseAmount.HasValue)
                setting.BaseAmount = updateDto.BaseAmount.Value;
            
            if (!string.IsNullOrEmpty(updateDto.ChargeFrequency))
                setting.ChargeFrequency = updateDto.ChargeFrequency;
            
            if (!string.IsNullOrEmpty(updateDto.ChargeType))
            {
                setting.ChargeType = updateDto.ChargeType;
                // Validate charge type and rate configuration
                if (updateDto.ChargeType == "PerSqFt" && (!updateDto.RatePerSqFt.HasValue || updateDto.RatePerSqFt <= 0))
                {
                    return new MaintenanceSettingResponseDto
                    {
                        Success = false,
                        Message = "Rate per square feet is required when charge type is PerSqFt"
                    };
                }
            }
            
            if (updateDto.RatePerSqFt.HasValue)
                setting.RatePerSqFt = updateDto.RatePerSqFt.Value;
            
            if (updateDto.DueDay.HasValue)
                setting.DueDay = updateDto.DueDay.Value;
            
            if (updateDto.GracePeriodDays.HasValue)
                setting.GracePeriodDays = updateDto.GracePeriodDays.Value;
            
            if (updateDto.EnableLateFee.HasValue)
                setting.EnableLateFee = updateDto.EnableLateFee.Value;
            
            if (!string.IsNullOrEmpty(updateDto.LateFeeType))
                setting.LateFeeType = updateDto.LateFeeType;
            
            if (updateDto.LateFeeAmount.HasValue)
                setting.LateFeeAmount = updateDto.LateFeeAmount.Value;
            
            if (updateDto.LateFeePercentage.HasValue)
                setting.LateFeePercentage = updateDto.LateFeePercentage.Value;
            
            if (updateDto.MaxLateFee.HasValue)
                setting.MaxLateFee = updateDto.MaxLateFee.Value;
            
            if (!string.IsNullOrEmpty(updateDto.ApplicableToUnits))
                setting.ApplicableToUnits = updateDto.ApplicableToUnits;
            
            if (updateDto.AutoGenerateBills.HasValue)
                setting.AutoGenerateBills = updateDto.AutoGenerateBills.Value;
            
            if (updateDto.BillGenerationDay.HasValue)
                setting.BillGenerationDay = updateDto.BillGenerationDay.Value;
            
            if (updateDto.IsActive.HasValue)
                setting.IsActive = updateDto.IsActive.Value;

            setting.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            _logger.LogInformation("Maintenance setting updated successfully: {SettingId}", settingId);

            var updatedSetting = await GetMaintenanceSettingWithDetailsAsync(settingId);
            var settingDto = await MapToMaintenanceSettingDtoAsync(updatedSetting!);

            return new MaintenanceSettingResponseDto
            {
                Success = true,
                Message = "Maintenance setting updated successfully",
                Setting = settingDto
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating maintenance setting: {SettingId}", settingId);
            return new MaintenanceSettingResponseDto
            {
                Success = false,
                Message = "An error occurred while updating the maintenance setting"
            };
        }
    }

    public async Task<MaintenanceSettingResponseDto> DeleteMaintenanceSettingAsync(Guid settingId, Guid? societyScope = null)
    {
        try
        {
            var query = _context.MaintenanceSettings.AsQueryable();

            if (societyScope.HasValue)
            {
                query = query.Where(m => m.SocietyId == societyScope.Value);
            }

            var setting = await query.FirstOrDefaultAsync(m => m.SettingId == settingId);

            if (setting == null)
            {
                return new MaintenanceSettingResponseDto
                {
                    Success = false,
                    Message = "Maintenance setting not found"
                };
            }

            // Check if maintenance setting has associated bills
            var hasBills = await _context.Bills.AnyAsync(b => b.MaintenanceSettingId == settingId);

            if (hasBills)
            {
                return new MaintenanceSettingResponseDto
                {
                    Success = false,
                    Message = "Cannot delete maintenance setting. It has associated bills. Please deactivate instead."
                };
            }

            _context.MaintenanceSettings.Remove(setting);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Maintenance setting deleted successfully: {SettingId}", settingId);

            return new MaintenanceSettingResponseDto
            {
                Success = true,
                Message = "Maintenance setting deleted successfully"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting maintenance setting: {SettingId}", settingId);
            return new MaintenanceSettingResponseDto
            {
                Success = false,
                Message = "An error occurred while deleting the maintenance setting"
            };
        }
    }

    public async Task<MaintenanceSettingResponseDto> GetMaintenanceSettingsAsync(Guid? societyId, MaintenanceSettingSearchDto searchDto, Guid? societyScope = null)
    {
        try
        {
            // Validate page size
            if (searchDto.PageSize > 100) searchDto.PageSize = 100;
            if (searchDto.PageSize < 1) searchDto.PageSize = 20;
            if (searchDto.Page < 1) searchDto.Page = 1;

            var query = _context.MaintenanceSettings
                .Include(m => m.Society)
                .AsQueryable();

            // Apply society scope
            if (societyScope.HasValue)
            {
                query = query.Where(m => m.SocietyId == societyScope.Value);
            }
            else if (societyId.HasValue)
            {
                query = query.Where(m => m.SocietyId == societyId.Value);
            }

            // Apply filters
            if (!string.IsNullOrEmpty(searchDto.Name))
            {
                query = query.Where(m => m.Name.Contains(searchDto.Name));
            }

            if (!string.IsNullOrEmpty(searchDto.ChargeFrequency))
            {
                query = query.Where(m => m.ChargeFrequency == searchDto.ChargeFrequency);
            }

            if (!string.IsNullOrEmpty(searchDto.ChargeType))
            {
                query = query.Where(m => m.ChargeType == searchDto.ChargeType);
            }

            if (searchDto.IsActive.HasValue)
            {
                query = query.Where(m => m.IsActive == searchDto.IsActive.Value);
            }

            if (searchDto.EnableLateFee.HasValue)
            {
                query = query.Where(m => m.EnableLateFee == searchDto.EnableLateFee.Value);
            }

            if (searchDto.MinAmount.HasValue)
            {
                query = query.Where(m => m.BaseAmount >= searchDto.MinAmount.Value);
            }

            if (searchDto.MaxAmount.HasValue)
            {
                query = query.Where(m => m.BaseAmount <= searchDto.MaxAmount.Value);
            }

            if (searchDto.CreatedAfter.HasValue)
            {
                query = query.Where(m => m.CreatedAt >= searchDto.CreatedAfter.Value);
            }

            if (searchDto.CreatedBefore.HasValue)
            {
                query = query.Where(m => m.CreatedAt <= searchDto.CreatedBefore.Value);
            }

            // Get total count
            var totalRecords = await query.CountAsync();
            var totalPages = (int)Math.Ceiling((double)totalRecords / searchDto.PageSize);

            // Apply sorting
            query = searchDto.SortBy.ToLower() switch
            {
                "name" => searchDto.SortDescending 
                    ? query.OrderByDescending(m => m.Name)
                    : query.OrderBy(m => m.Name),
                "baseamount" => searchDto.SortDescending 
                    ? query.OrderByDescending(m => m.BaseAmount)
                    : query.OrderBy(m => m.BaseAmount),
                "chargefrequency" => searchDto.SortDescending 
                    ? query.OrderByDescending(m => m.ChargeFrequency)
                    : query.OrderBy(m => m.ChargeFrequency),
                "dueday" => searchDto.SortDescending 
                    ? query.OrderByDescending(m => m.DueDay)
                    : query.OrderBy(m => m.DueDay),
                _ => searchDto.SortDescending 
                    ? query.OrderByDescending(m => m.CreatedAt)
                    : query.OrderBy(m => m.CreatedAt)
            };

            // Apply pagination
            var settings = await query
                .Skip((searchDto.Page - 1) * searchDto.PageSize)
                .Take(searchDto.PageSize)
                .ToListAsync();

            var settingDtos = new List<MaintenanceSettingListDto>();
            foreach (var setting in settings)
            {
                settingDtos.Add(await MapToMaintenanceSettingListDtoAsync(setting));
            }

            return new MaintenanceSettingResponseDto
            {
                Success = true,
                Message = $"Retrieved {settingDtos.Count} maintenance settings",
                SettingsList = settingDtos,
                Page = searchDto.Page,
                PageSize = searchDto.PageSize,
                TotalRecords = totalRecords,
                TotalPages = totalPages
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting maintenance settings for society: {SocietyId}", societyId);
            return new MaintenanceSettingResponseDto
            {
                Success = false,
                Message = "An error occurred while retrieving maintenance settings"
            };
        }
    }

    public async Task<MaintenanceStatsDto> GetMaintenanceStatsAsync(Guid? societyId = null, Guid? societyScope = null)
    {
        try
        {
            var query = _context.MaintenanceSettings.AsQueryable();

            if (societyScope.HasValue)
            {
                query = query.Where(m => m.SocietyId == societyScope.Value);
            }
            else if (societyId.HasValue)
            {
                query = query.Where(m => m.SocietyId == societyId.Value);
            }

            var totalSettings = await query.CountAsync();
            var activeSettings = await query.CountAsync(m => m.IsActive);
            var inactiveSettings = totalSettings - activeSettings;
            var settingsWithLateFee = await query.CountAsync(m => m.EnableLateFee);
            var autoBillGenerationCount = await query.CountAsync(m => m.AutoGenerateBills);

            // Calculate monthly equivalent charges
            var monthlyCharges = 0m;
            var settings = await query.Where(m => m.IsActive).ToListAsync();
            
            foreach (var setting in settings)
            {
                var monthlyEquivalent = setting.ChargeFrequency switch
                {
                    "Monthly" => setting.BaseAmount,
                    "Quarterly" => setting.BaseAmount / 3,
                    "Yearly" => setting.BaseAmount / 12,
                    _ => setting.BaseAmount
                };
                monthlyCharges += monthlyEquivalent;
            }

            var averageAmount = settings.Any() ? settings.Average(s => s.BaseAmount) : 0;

            var settingsByFrequency = await query
                .GroupBy(m => m.ChargeFrequency)
                .Select(g => new { Frequency = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Frequency, x => x.Count);

            var settingsByType = await query
                .GroupBy(m => m.ChargeType)
                .Select(g => new { Type = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Type, x => x.Count);

            var chargesByFrequency = new Dictionary<string, decimal>();
            foreach (var group in await query.GroupBy(m => m.ChargeFrequency).ToListAsync())
            {
                chargesByFrequency[group.Key] = group.Sum(m => m.BaseAmount);
            }

            var recentSettings = await query
                .OrderByDescending(m => m.CreatedAt)
                .Take(5)
                .ToListAsync();

            var highestCharges = await query
                .OrderByDescending(m => m.BaseAmount)
                .Take(5)
                .ToListAsync();

            var recentSettingsDto = new List<MaintenanceSettingListDto>();
            var highestChargesDto = new List<MaintenanceSettingListDto>();

            foreach (var setting in recentSettings)
            {
                recentSettingsDto.Add(await MapToMaintenanceSettingListDtoAsync(setting));
            }

            foreach (var setting in highestCharges)
            {
                highestChargesDto.Add(await MapToMaintenanceSettingListDtoAsync(setting));
            }

            return new MaintenanceStatsDto
            {
                TotalSettings = totalSettings,
                ActiveSettings = activeSettings,
                InactiveSettings = inactiveSettings,
                SettingsWithLateFee = settingsWithLateFee,
                AutoBillGenerationCount = autoBillGenerationCount,
                TotalMonthlyCharges = Math.Round(monthlyCharges, 2),
                AverageMaintenanceAmount = Math.Round(averageAmount, 2),
                SettingsByFrequency = settingsByFrequency,
                SettingsByType = settingsByType,
                ChargesByFrequency = chargesByFrequency,
                RecentSettings = recentSettingsDto,
                HighestCharges = highestChargesDto
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting maintenance statistics for society: {SocietyId}", societyId);
            return new MaintenanceStatsDto();
        }
    }

    public async Task<MaintenanceCalculationResultDto> CalculateMaintenanceAsync(Guid settingId, MaintenanceCalculationDto calculationDto, Guid? societyScope = null)
    {
        try
        {
            var query = _context.MaintenanceSettings.AsQueryable();

            if (societyScope.HasValue)
            {
                query = query.Where(m => m.SocietyId == societyScope.Value);
            }

            var setting = await query.FirstOrDefaultAsync(m => m.SettingId == settingId);

            if (setting == null)
            {
                return new MaintenanceCalculationResultDto();
            }

            // Calculate base amount
            var calculatedAmount = setting.ChargeType switch
            {
                "Fixed" => setting.BaseAmount,
                "PerSqFt" => (setting.RatePerSqFt ?? 0) * calculationDto.UnitArea,
                "PerUnit" => setting.BaseAmount,
                _ => setting.BaseAmount
            };

            // Calculate due date
            var dueDate = GetNextDueDate(calculationDto.CalculationDate, setting.ChargeFrequency, setting.DueDay);
            
            // Calculate late fee applicable date
            var lateFeeApplicableDate = dueDate.AddDays(setting.GracePeriodDays);
            var isLateFeeApplicable = DateTime.UtcNow > lateFeeApplicableDate && setting.EnableLateFee;
            
            decimal? lateFeeAmount = null;
            if (isLateFeeApplicable)
            {
                lateFeeAmount = setting.LateFeeType switch
                {
                    "Fixed" => setting.LateFeeAmount ?? 0,
                    "Percentage" => calculatedAmount * ((setting.LateFeePercentage ?? 0) / 100),
                    _ => 0
                };

                if (setting.MaxLateFee.HasValue && lateFeeAmount > setting.MaxLateFee.Value)
                {
                    lateFeeAmount = setting.MaxLateFee.Value;
                }
            }

            var totalAmount = calculatedAmount + (lateFeeAmount ?? 0);

            var breakdown = $"Base: ₹{calculatedAmount:N2}";
            if (setting.ChargeType == "PerSqFt")
            {
                breakdown += $" ({setting.RatePerSqFt:N2}/sqft × {calculationDto.UnitArea} sqft)";
            }
            if (isLateFeeApplicable)
            {
                breakdown += $", Late Fee: ₹{lateFeeAmount:N2}";
            }

            return new MaintenanceCalculationResultDto
            {
                BaseAmount = setting.BaseAmount,
                CalculatedAmount = calculatedAmount,
                LateFeeAmount = lateFeeAmount,
                TotalAmount = totalAmount,
                DueDate = dueDate,
                LateFeeApplicableDate = lateFeeApplicableDate,
                CalculationBreakdown = breakdown,
                IsLateFeeApplicable = isLateFeeApplicable
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calculating maintenance for setting: {SettingId}", settingId);
            return new MaintenanceCalculationResultDto();
        }
    }

    public async Task<bool> MaintenanceSettingExistsAsync(Guid settingId, Guid? societyScope = null)
    {
        try
        {
            var query = _context.MaintenanceSettings.AsQueryable();

            if (societyScope.HasValue)
            {
                query = query.Where(m => m.SocietyId == societyScope.Value);
            }

            return await query.AnyAsync(m => m.SettingId == settingId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking maintenance setting existence: {SettingId}", settingId);
            return false;
        }
    }

    public async Task<bool> MaintenanceNameExistsAsync(Guid societyId, string name, Guid? excludeSettingId = null)
    {
        try
        {
            var query = _context.MaintenanceSettings
                .Where(m => m.SocietyId == societyId && m.Name.ToLower() == name.ToLower());

            if (excludeSettingId.HasValue)
            {
                query = query.Where(m => m.SettingId != excludeSettingId.Value);
            }

            return await query.AnyAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking maintenance setting name existence: {Name} in society: {SocietyId}", 
                name, societyId);
            return false;
        }
    }

    public async Task<List<MaintenanceSettingListDto>> GetActiveSettingsForSocietyAsync(Guid societyId)
    {
        try
        {
            var settings = await _context.MaintenanceSettings
                .Where(m => m.SocietyId == societyId && m.IsActive)
                .OrderBy(m => m.Name)
                .ToListAsync();

            var result = new List<MaintenanceSettingListDto>();
            foreach (var setting in settings)
            {
                result.Add(await MapToMaintenanceSettingListDtoAsync(setting));
            }

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting active maintenance settings for society: {SocietyId}", societyId);
            return new List<MaintenanceSettingListDto>();
        }
    }

    // Private helper methods
    private async Task<MaintenanceSetting?> GetMaintenanceSettingWithDetailsAsync(Guid settingId)
    {
        return await _context.MaintenanceSettings
            .Include(m => m.Society)
            .FirstOrDefaultAsync(m => m.SettingId == settingId);
    }

    private async Task<MaintenanceSettingDto> MapToMaintenanceSettingDtoAsync(MaintenanceSetting setting)
    {
        var applicableUnitsCount = await GetApplicableUnitsCountAsync(setting.SocietyId, setting.ApplicableToUnits);
        var effectiveAmount = CalculateEffectiveAmount(setting);
        var nextDueDate = GetNextDueDate(DateTime.UtcNow, setting.ChargeFrequency, setting.DueDay);

        return new MaintenanceSettingDto
        {
            SettingId = setting.SettingId,
            SocietyId = setting.SocietyId,
            Name = setting.Name,
            Description = setting.Description,
            BaseAmount = setting.BaseAmount,
            ChargeFrequency = setting.ChargeFrequency,
            ChargeType = setting.ChargeType,
            RatePerSqFt = setting.RatePerSqFt,
            DueDay = setting.DueDay,
            GracePeriodDays = setting.GracePeriodDays,
            EnableLateFee = setting.EnableLateFee,
            LateFeeType = setting.LateFeeType,
            LateFeeAmount = setting.LateFeeAmount,
            LateFeePercentage = setting.LateFeePercentage,
            MaxLateFee = setting.MaxLateFee,
            ApplicableToUnits = setting.ApplicableToUnits,
            IsActive = setting.IsActive,
            AutoGenerateBills = setting.AutoGenerateBills,
            BillGenerationDay = setting.BillGenerationDay,
            CreatedAt = setting.CreatedAt,
            UpdatedAt = setting.UpdatedAt,
            CreatedBy = setting.CreatedBy,
            UpdatedBy = setting.UpdatedBy,
            SocietyName = setting.Society?.Name ?? string.Empty,
            TimeAgo = GetTimeAgoString(setting.CreatedAt),
            EffectiveAmount = effectiveAmount,
            NextDueDate = nextDueDate.ToString("dd MMM yyyy"),
            ApplicableUnitsCount = applicableUnitsCount,
            StatusDisplay = GetStatusDisplay(setting)
        };
    }

    private async Task<MaintenanceSettingListDto> MapToMaintenanceSettingListDtoAsync(MaintenanceSetting setting)
    {
        var applicableUnitsCount = await GetApplicableUnitsCountAsync(setting.SocietyId, setting.ApplicableToUnits);

        return new MaintenanceSettingListDto
        {
            SettingId = setting.SettingId,
            Name = setting.Name,
            BaseAmount = setting.BaseAmount,
            ChargeFrequency = setting.ChargeFrequency,
            ChargeType = setting.ChargeType,
            DueDay = setting.DueDay,
            EnableLateFee = setting.EnableLateFee,
            LateFeeAmount = setting.LateFeeAmount,
            LateFeePercentage = setting.LateFeePercentage,
            IsActive = setting.IsActive,
            AutoGenerateBills = setting.AutoGenerateBills,
            CreatedAt = setting.CreatedAt,
            TimeAgo = GetTimeAgoString(setting.CreatedAt),
            StatusDisplay = GetStatusDisplay(setting),
            ApplicableUnitsCount = applicableUnitsCount
        };
    }

    private async Task<int> GetApplicableUnitsCountAsync(Guid societyId, string applicableToUnits)
    {
        var query = _context.Units.Where(u => u.Building.SocietyId == societyId);

        return applicableToUnits switch
        {
            "Occupied" => await query.CountAsync(u => u.OccupancyStatus == "Occupied"),
            "Owner" => await query.CountAsync(u => u.PrimaryOwnerId != null),
            _ => await query.CountAsync()
        };
    }

    private static decimal CalculateEffectiveAmount(MaintenanceSetting setting)
    {
        return setting.ChargeType switch
        {
            "PerSqFt" => setting.RatePerSqFt ?? setting.BaseAmount,
            _ => setting.BaseAmount
        };
    }

    private static DateTime GetNextDueDate(DateTime fromDate, string frequency, int dueDay)
    {
        var currentDate = fromDate.Date;
        
        return frequency switch
        {
            "Monthly" => GetNextMonthlyDue(currentDate, dueDay),
            "Quarterly" => GetNextQuarterlyDue(currentDate, dueDay),
            "Yearly" => GetNextYearlyDue(currentDate, dueDay),
            _ => GetNextMonthlyDue(currentDate, dueDay)
        };
    }

    private static DateTime GetNextMonthlyDue(DateTime currentDate, int dueDay)
    {
        var dueDate = new DateTime(currentDate.Year, currentDate.Month, Math.Min(dueDay, DateTime.DaysInMonth(currentDate.Year, currentDate.Month)));
        
        if (dueDate <= currentDate)
        {
            var nextMonth = currentDate.AddMonths(1);
            dueDate = new DateTime(nextMonth.Year, nextMonth.Month, Math.Min(dueDay, DateTime.DaysInMonth(nextMonth.Year, nextMonth.Month)));
        }
        
        return dueDate;
    }

    private static DateTime GetNextQuarterlyDue(DateTime currentDate, int dueDay)
    {
        var quarter = (currentDate.Month - 1) / 3;
        var quarterStartMonth = quarter * 3 + 1;
        var dueDate = new DateTime(currentDate.Year, quarterStartMonth, Math.Min(dueDay, DateTime.DaysInMonth(currentDate.Year, quarterStartMonth)));
        
        if (dueDate <= currentDate)
        {
            var nextQuarter = currentDate.AddMonths(3);
            var nextQuarterNum = (nextQuarter.Month - 1) / 3;
            var nextQuarterStartMonth = nextQuarterNum * 3 + 1;
            dueDate = new DateTime(nextQuarter.Year, nextQuarterStartMonth, Math.Min(dueDay, DateTime.DaysInMonth(nextQuarter.Year, nextQuarterStartMonth)));
        }
        
        return dueDate;
    }

    private static DateTime GetNextYearlyDue(DateTime currentDate, int dueDay)
    {
        var dueDate = new DateTime(currentDate.Year, 1, Math.Min(dueDay, DateTime.DaysInMonth(currentDate.Year, 1)));
        
        if (dueDate <= currentDate)
        {
            dueDate = new DateTime(currentDate.Year + 1, 1, Math.Min(dueDay, DateTime.DaysInMonth(currentDate.Year + 1, 1)));
        }
        
        return dueDate;
    }

    private static string GetStatusDisplay(MaintenanceSetting setting)
    {
        if (!setting.IsActive) return "Inactive";
        
        var parts = new List<string> { "Active" };
        
        if (setting.AutoGenerateBills) parts.Add("Auto-Bill");
        if (setting.EnableLateFee) parts.Add("Late Fee");
        
        return string.Join(" • ", parts);
    }

    private static (bool IsValid, string Message) ValidateLateFeeConfiguration(bool enableLateFee, string lateFeeType, decimal? lateFeeAmount, decimal? lateFeePercentage)
    {
        if (!enableLateFee) return (true, string.Empty);

        return lateFeeType switch
        {
            "Fixed" when !lateFeeAmount.HasValue || lateFeeAmount <= 0 => 
                (false, "Late fee amount is required when late fee type is Fixed"),
            "Percentage" when !lateFeePercentage.HasValue || lateFeePercentage <= 0 => 
                (false, "Late fee percentage is required when late fee type is Percentage"),
            _ => (true, string.Empty)
        };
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