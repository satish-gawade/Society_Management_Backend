using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Society_Management.Services;
using Society_Management.Models.DTOs.Maintenance;

namespace Society_Management.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class MaintenanceController : ControllerBase
{
    private readonly IMaintenanceService _maintenanceService;
    private readonly ILogger<MaintenanceController> _logger;

    public MaintenanceController(IMaintenanceService maintenanceService, ILogger<MaintenanceController> logger)
    {
        _maintenanceService = maintenanceService;
        _logger = logger;
    }

    /// <summary>
    /// Create a new maintenance setting for billing configuration
    /// </summary>
    /// <param name="societyId">Society ID to create maintenance setting for</param>
    /// <param name="createDto">Maintenance setting creation data</param>
    /// <returns>Created maintenance setting details</returns>
    [HttpPost("societies/{societyId:guid}/settings")]
    [Authorize(Policy = "ManagementOperations")]
    public async Task<IActionResult> CreateMaintenanceSetting(Guid societyId, [FromBody] CreateMaintenanceSettingDto createDto)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var societyScope = HttpContext.Items["SocietyId"] as Guid?;
            var result = await _maintenanceService.CreateMaintenanceSettingAsync(societyId, createDto);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Maintenance setting created: {SettingName} in society: {SocietyId} by user: {UserId}",
                createDto.Name, societyId, HttpContext.Items["UserId"]);

            return CreatedAtAction(nameof(GetMaintenanceSetting), new { settingId = result.Setting!.SettingId }, result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating maintenance setting for society: {SocietyId}", societyId);
            return StatusCode(500, new { message = "Internal server error occurred while creating maintenance setting" });
        }
    }

    /// <summary>
    /// Get maintenance setting by ID
    /// </summary>
    /// <param name="settingId">Maintenance setting ID</param>
    /// <returns>Maintenance setting details</returns>
    [HttpGet("settings/{settingId:guid}")]
    [Authorize(Policy = "SocietyScope")]
    public async Task<IActionResult> GetMaintenanceSetting(Guid settingId)
    {
        try
        {
            var societyScope = HttpContext.Items["SocietyId"] as Guid?;
            var result = await _maintenanceService.GetMaintenanceSettingAsync(settingId, societyScope);

            if (!result.Success)
            {
                return NotFound(result);
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting maintenance setting: {SettingId}", settingId);
            return StatusCode(500, new { message = "Internal server error occurred while retrieving maintenance setting" });
        }
    }

    /// <summary>
    /// Update maintenance setting
    /// </summary>
    /// <param name="settingId">Maintenance setting ID to update</param>
    /// <param name="updateDto">Maintenance setting update data</param>
    /// <returns>Updated maintenance setting details</returns>
    [HttpPut("settings/{settingId:guid}")]
    [Authorize(Policy = "ManagementOperations")]
    public async Task<IActionResult> UpdateMaintenanceSetting(Guid settingId, [FromBody] UpdateMaintenanceSettingDto updateDto)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var societyScope = HttpContext.Items["SocietyId"] as Guid?;
            var result = await _maintenanceService.UpdateMaintenanceSettingAsync(settingId, updateDto, societyScope);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Maintenance setting updated: {SettingId} by user: {UserId}",
                settingId, HttpContext.Items["UserId"]);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating maintenance setting: {SettingId}", settingId);
            return StatusCode(500, new { message = "Internal server error occurred while updating maintenance setting" });
        }
    }

    /// <summary>
    /// Delete maintenance setting
    /// </summary>
    /// <param name="settingId">Maintenance setting ID to delete</param>
    /// <returns>Delete confirmation</returns>
    [HttpDelete("settings/{settingId:guid}")]
    [Authorize(Policy = "SuperAdminOnly")]
    public async Task<IActionResult> DeleteMaintenanceSetting(Guid settingId)
    {
        try
        {
            var societyScope = HttpContext.Items["SocietyId"] as Guid?;
            var result = await _maintenanceService.DeleteMaintenanceSettingAsync(settingId, societyScope);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Maintenance setting deleted: {SettingId} by user: {UserId}",
                settingId, HttpContext.Items["UserId"]);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting maintenance setting: {SettingId}", settingId);
            return StatusCode(500, new { message = "Internal server error occurred while deleting maintenance setting" });
        }
    }

    /// <summary>
    /// Get maintenance settings for a society with search and filtering
    /// </summary>
    /// <param name="societyId">Society ID to get settings for (optional if user is society-scoped)</param>
    /// <param name="name">Filter by setting name</param>
    /// <param name="chargeFrequency">Filter by charge frequency (Monthly/Quarterly/Yearly)</param>
    /// <param name="chargeType">Filter by charge type (Fixed/PerSqFt/PerUnit)</param>
    /// <param name="isActive">Filter by active status</param>
    /// <param name="enableLateFee">Filter by late fee enabled status</param>
    /// <param name="minAmount">Filter by minimum base amount</param>
    /// <param name="maxAmount">Filter by maximum base amount</param>
    /// <param name="createdAfter">Filter by creation date (after)</param>
    /// <param name="createdBefore">Filter by creation date (before)</param>
    /// <param name="sortBy">Sort field (Name/BaseAmount/ChargeFrequency/DueDay/CreatedAt)</param>
    /// <param name="sortDescending">Sort in descending order</param>
    /// <param name="page">Page number</param>
    /// <param name="pageSize">Page size (max 100)</param>
    /// <returns>Paginated list of maintenance settings</returns>
    [HttpGet("settings")]
    [Authorize(Policy = "SocietyScope")]
    public async Task<IActionResult> GetMaintenanceSettings(
        [FromQuery] Guid? societyId = null,
        [FromQuery] string? name = null,
        [FromQuery] string? chargeFrequency = null,
        [FromQuery] string? chargeType = null,
        [FromQuery] bool? isActive = null,
        [FromQuery] bool? enableLateFee = null,
        [FromQuery] decimal? minAmount = null,
        [FromQuery] decimal? maxAmount = null,
        [FromQuery] DateTime? createdAfter = null,
        [FromQuery] DateTime? createdBefore = null,
        [FromQuery] string sortBy = "CreatedAt",
        [FromQuery] bool sortDescending = true,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        try
        {
            var searchDto = new MaintenanceSettingSearchDto
            {
                Name = name,
                ChargeFrequency = chargeFrequency,
                ChargeType = chargeType,
                IsActive = isActive,
                EnableLateFee = enableLateFee,
                MinAmount = minAmount,
                MaxAmount = maxAmount,
                CreatedAfter = createdAfter,
                CreatedBefore = createdBefore,
                SortBy = sortBy,
                SortDescending = sortDescending,
                Page = page,
                PageSize = pageSize
            };

            var societyScope = HttpContext.Items["SocietyId"] as Guid?;
            var result = await _maintenanceService.GetMaintenanceSettingsAsync(societyId, searchDto, societyScope);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting maintenance settings for society: {SocietyId}", societyId);
            return StatusCode(500, new { message = "Internal server error occurred while retrieving maintenance settings" });
        }
    }

    /// <summary>
    /// Get maintenance statistics and analytics
    /// </summary>
    /// <param name="societyId">Society ID to get statistics for (optional if user is society-scoped)</param>
    /// <returns>Maintenance statistics and analytics</returns>
    [HttpGet("statistics")]
    [Authorize(Policy = "ManagementOperations")]
    public async Task<IActionResult> GetMaintenanceStatistics([FromQuery] Guid? societyId = null)
    {
        try
        {
            var societyScope = HttpContext.Items["SocietyId"] as Guid?;
            var result = await _maintenanceService.GetMaintenanceStatsAsync(societyId, societyScope);

            return Ok(new
            {
                success = true,
                message = "Maintenance statistics retrieved successfully",
                statistics = result
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting maintenance statistics for society: {SocietyId}", societyId);
            return StatusCode(500, new { message = "Internal server error occurred while retrieving maintenance statistics" });
        }
    }

    /// <summary>
    /// Calculate maintenance amount for specific unit and setting
    /// </summary>
    /// <param name="settingId">Maintenance setting ID</param>
    /// <param name="calculationDto">Calculation parameters</param>
    /// <returns>Calculated maintenance amount with breakdown</returns>
    [HttpPost("settings/{settingId:guid}/calculate")]
    [Authorize(Policy = "SocietyScope")]
    public async Task<IActionResult> CalculateMaintenance(Guid settingId, [FromBody] MaintenanceCalculationDto calculationDto)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var societyScope = HttpContext.Items["SocietyId"] as Guid?;
            var result = await _maintenanceService.CalculateMaintenanceAsync(settingId, calculationDto, societyScope);

            return Ok(new
            {
                success = true,
                message = "Maintenance calculation completed successfully",
                calculation = result
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calculating maintenance for setting: {SettingId}", settingId);
            return StatusCode(500, new { message = "Internal server error occurred while calculating maintenance" });
        }
    }

    /// <summary>
    /// Get active maintenance settings for a society (for dropdowns, etc.)
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <returns>List of active maintenance settings</returns>
    [HttpGet("societies/{societyId:guid}/active-settings")]
    [Authorize(Policy = "SocietyScope")]
    public async Task<IActionResult> GetActiveMaintenanceSettings(Guid societyId)
    {
        try
        {
            // Validate society access if user is society-scoped
            var societyScope = HttpContext.Items["SocietyId"] as Guid?;
            if (societyScope.HasValue && societyScope.Value != societyId)
            {
                return Forbid("Access denied to this society's maintenance settings");
            }

            var result = await _maintenanceService.GetActiveSettingsForSocietyAsync(societyId);

            return Ok(new
            {
                success = true,
                message = $"Retrieved {result.Count} active maintenance settings",
                settings = result
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting active maintenance settings for society: {SocietyId}", societyId);
            return StatusCode(500, new { message = "Internal server error occurred while retrieving active maintenance settings" });
        }
    }

    /// <summary>
    /// Deactivate maintenance setting (soft delete)
    /// </summary>
    /// <param name="settingId">Maintenance setting ID to deactivate</param>
    /// <returns>Deactivation confirmation</returns>
    [HttpPatch("settings/{settingId:guid}/deactivate")]
    [Authorize(Policy = "ManagementOperations")]
    public async Task<IActionResult> DeactivateMaintenanceSetting(Guid settingId)
    {
        try
        {
            var societyScope = HttpContext.Items["SocietyId"] as Guid?;
            var updateDto = new UpdateMaintenanceSettingDto { IsActive = false };
            var result = await _maintenanceService.UpdateMaintenanceSettingAsync(settingId, updateDto, societyScope);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Maintenance setting deactivated: {SettingId} by user: {UserId}",
                settingId, HttpContext.Items["UserId"]);

            return Ok(new
            {
                success = true,
                message = "Maintenance setting deactivated successfully"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deactivating maintenance setting: {SettingId}", settingId);
            return StatusCode(500, new { message = "Internal server error occurred while deactivating maintenance setting" });
        }
    }

    /// <summary>
    /// Activate maintenance setting
    /// </summary>
    /// <param name="settingId">Maintenance setting ID to activate</param>
    /// <returns>Activation confirmation</returns>
    [HttpPatch("settings/{settingId:guid}/activate")]
    [Authorize(Policy = "ManagementOperations")]
    public async Task<IActionResult> ActivateMaintenanceSetting(Guid settingId)
    {
        try
        {
            var societyScope = HttpContext.Items["SocietyId"] as Guid?;
            var updateDto = new UpdateMaintenanceSettingDto { IsActive = true };
            var result = await _maintenanceService.UpdateMaintenanceSettingAsync(settingId, updateDto, societyScope);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Maintenance setting activated: {SettingId} by user: {UserId}",
                settingId, HttpContext.Items["UserId"]);

            return Ok(new
            {
                success = true,
                message = "Maintenance setting activated successfully"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error activating maintenance setting: {SettingId}", settingId);
            return StatusCode(500, new { message = "Internal server error occurred while activating maintenance setting" });
        }
    }

    /// <summary>
    /// Get maintenance configuration templates/presets
    /// </summary>
    /// <returns>List of common maintenance configuration templates</returns>
    [HttpGet("templates")]
    [Authorize(Policy = "ManagementOperations")]
    public IActionResult GetMaintenanceTemplates()
    {
        try
        {
            var templates = new object[]
            {
                new
                {
                    name = "Monthly Fixed Maintenance",
                    description = "Standard monthly fixed maintenance charges",
                    baseAmount = 2000m,
                    chargeFrequency = "Monthly",
                    chargeType = "Fixed",
                    dueDay = 5,
                    gracePeriodDays = 7,
                    enableLateFee = true,
                    lateFeeType = "Fixed",
                    lateFeeAmount = 100m,
                    applicableToUnits = "All"
                },
                new
                {
                    name = "Quarterly Per SqFt Maintenance",
                    description = "Quarterly maintenance based on unit area",
                    baseAmount = 0m,
                    chargeFrequency = "Quarterly",
                    chargeType = "PerSqFt",
                    ratePerSqFt = 15m,
                    dueDay = 10,
                    gracePeriodDays = 15,
                    enableLateFee = true,
                    lateFeeType = "Percentage",
                    lateFeePercentage = 2m,
                    maxLateFee = 500m,
                    applicableToUnits = "Occupied"
                },
                new
                {
                    name = "Annual Society Maintenance",
                    description = "Annual maintenance charges for society facilities",
                    baseAmount = 15000m,
                    chargeFrequency = "Yearly",
                    chargeType = "Fixed",
                    dueDay = 1,
                    gracePeriodDays = 30,
                    enableLateFee = true,
                    lateFeeType = "Percentage",
                    lateFeePercentage = 1.5m,
                    maxLateFee = 1000m,
                    applicableToUnits = "Owner"
                }
            };

            return Ok(new
            {
                success = true,
                message = "Maintenance templates retrieved successfully",
                templates
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting maintenance templates");
            return StatusCode(500, new { message = "Internal server error occurred while retrieving maintenance templates" });
        }
    }

    /// <summary>
    /// Validate maintenance setting configuration
    /// </summary>
    /// <param name="createDto">Maintenance setting configuration to validate</param>
    /// <returns>Validation result with suggestions</returns>
    [HttpPost("validate")]
    [Authorize(Policy = "ManagementOperations")]
    public IActionResult ValidateMaintenanceConfiguration([FromBody] CreateMaintenanceSettingDto createDto)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var validationResult = new
            {
                isValid = true,
                warnings = new List<string>(),
                suggestions = new List<string>()
            };

            var warnings = new List<string>();
            var suggestions = new List<string>();

            // Validation logic
            if (createDto.BaseAmount > 10000)
            {
                warnings.Add("Base amount is quite high. Consider reviewing the amount.");
            }

            if (createDto.ChargeType == "PerSqFt" && (!createDto.RatePerSqFt.HasValue || createDto.RatePerSqFt <= 0))
            {
                return BadRequest(new { message = "Rate per square feet is required when charge type is PerSqFt" });
            }

            if (createDto.EnableLateFee && createDto.LateFeeType == "Percentage" && createDto.LateFeePercentage > 5)
            {
                warnings.Add("Late fee percentage is high. Consider reducing it to avoid resident complaints.");
            }

            if (createDto.DueDay > 28)
            {
                warnings.Add("Due day is set to end of month. This may cause issues in February.");
                suggestions.Add("Consider setting due day to 28 or earlier for consistency.");
            }

            if (!createDto.EnableLateFee)
            {
                suggestions.Add("Consider enabling late fees to encourage timely payments.");
            }

            return Ok(new
            {
                success = true,
                message = "Maintenance configuration validated successfully",
                validation = new
                {
                    isValid = true,
                    warnings,
                    suggestions
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating maintenance configuration");
            return StatusCode(500, new { message = "Internal server error occurred while validating maintenance configuration" });
        }
    }
}