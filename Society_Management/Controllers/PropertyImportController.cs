using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Society_Management.Authorization.Attributes;
using Society_Management.Models.DTOs.Import;
using Society_Management.Services;

namespace Society_Management.Controllers;

[Authorize]
[ApiController]
[Route("api/societies/{societyId}/property-import")]
public class PropertyImportController : ControllerBase
{
    private readonly IPropertyImportService _propertyImportService;
    private readonly ILogger<PropertyImportController> _logger;

    public PropertyImportController(IPropertyImportService propertyImportService, ILogger<PropertyImportController> logger)
    {
        _propertyImportService = propertyImportService;
        _logger = logger;
    }

    private Guid? GetUserSocietyScope()
    {
        var userSocietyId = User.FindFirst("SocietyId")?.Value;
        return string.IsNullOrEmpty(userSocietyId) ? null : Guid.Parse(userSocietyId);
    }

    /// <summary>
    /// Import properties (buildings/units/wings/floors) from CSV file
    /// </summary>
    [HttpPost("import")]
    [SocietyAdmin]
    [RequestSizeLimit(50_000_000)] // 50MB limit
    [RequestFormLimits(MultipartBodyLengthLimit = 50_000_000)]
    public async Task<ActionResult<PropertyImportResponseDto>> ImportProperties(Guid societyId, [FromForm] BulkPropertyImportDto importDto)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new PropertyImportResponseDto
                {
                    Success = false,
                    Message = "Invalid input data"
                });
            }

            if (importDto.CsvFile == null || importDto.CsvFile.Length == 0)
            {
                return BadRequest(new PropertyImportResponseDto
                {
                    Success = false,
                    Message = "CSV file is required"
                });
            }

            if (!importDto.CsvFile.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest(new PropertyImportResponseDto
                {
                    Success = false,
                    Message = "Only CSV files are supported"
                });
            }

            var currentUserId = User.FindFirst("UserId")?.Value;
            var currentUserIdGuid = string.IsNullOrEmpty(currentUserId) ? (Guid?)null : Guid.Parse(currentUserId);

            var result = await _propertyImportService.ImportPropertiesAsync(societyId, importDto, currentUserIdGuid);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Property import completed for society: {SocietyId} by user: {UserId}. Total: {Total}, Success: {Success}, Errors: {Errors}",
                societyId, currentUserId, result.TotalRecords, result.SuccessfulImports, result.Errors);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during property import for society: {SocietyId}", societyId);
            return StatusCode(500, new PropertyImportResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred during import"
            });
        }
    }

    /// <summary>
    /// Validate property import CSV file without importing
    /// </summary>
    [HttpPost("validate")]
    [SocietyAdmin]
    [RequestSizeLimit(50_000_000)] // 50MB limit
    public async Task<ActionResult<PropertyImportResponseDto>> ValidatePropertyImport(Guid societyId, IFormFile csvFile)
    {
        try
        {
            if (csvFile == null || csvFile.Length == 0)
            {
                return BadRequest(new PropertyImportResponseDto
                {
                    Success = false,
                    Message = "CSV file is required"
                });
            }

            if (!csvFile.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
            {
                return BadRequest(new PropertyImportResponseDto
                {
                    Success = false,
                    Message = "Only CSV files are supported"
                });
            }

            var result = await _propertyImportService.ValidatePropertyImportAsync(societyId, csvFile);

            _logger.LogInformation("Property import validation completed for society: {SocietyId}. Total: {Total}, Valid: {Valid}, Invalid: {Invalid}",
                societyId, result.TotalRecords, result.ProcessedRecords - result.Errors, result.Errors);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during property import validation for society: {SocietyId}", societyId);
            return StatusCode(500, new PropertyImportResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred during validation"
            });
        }
    }

    /// <summary>
    /// Download property import template CSV
    /// </summary>
    [HttpGet("template")]
    [SocietyScope]
    public async Task<IActionResult> DownloadImportTemplate(Guid societyId)
    {
        try
        {
            var template = await _propertyImportService.GenerateImportTemplateAsync();

            _logger.LogInformation("Property import template downloaded for society: {SocietyId} by user: {UserId}",
                societyId, User.FindFirst("UserId")?.Value);

            return File(template.Content, template.ContentType, template.FileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating property import template");
            return StatusCode(500, "An error occurred while generating the template");
        }
    }

    /// <summary>
    /// Get property import history for a society
    /// </summary>
    [HttpGet("history")]
    [SocietyScope]
    public async Task<ActionResult<PropertyImportHistoryResponseDto>> GetImportHistory(Guid societyId, [FromQuery] PropertyImportHistorySearchDto searchDto)
    {
        try
        {
            searchDto.SocietyId = societyId;
            var societyScope = GetUserSocietyScope();
            
            var result = await _propertyImportService.GetImportHistoryAsync(searchDto, societyScope);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting property import history for society: {SocietyId}", societyId);
            return StatusCode(500, new PropertyImportHistoryResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while retrieving import history"
            });
        }
    }

    /// <summary>
    /// Get specific property import history detail
    /// </summary>
    [HttpGet("history/{importHistoryId}")]
    [SocietyScope]
    public async Task<ActionResult<PropertyImportHistoryDto>> GetImportHistoryDetail(Guid societyId, Guid importHistoryId)
    {
        try
        {
            var societyScope = GetUserSocietyScope();
            var result = await _propertyImportService.GetImportHistoryDetailAsync(importHistoryId, societyScope);

            if (result == null)
            {
                return NotFound(new { Message = "Import history not found" });
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting property import history detail: {ImportHistoryId}", importHistoryId);
            return StatusCode(500, new { Message = "An unexpected error occurred" });
        }
    }

    /// <summary>
    /// Download property import result CSV
    /// </summary>
    [HttpGet("history/{importHistoryId}/download")]
    [SocietyScope]
    public async Task<IActionResult> DownloadImportResult(Guid societyId, Guid importHistoryId)
    {
        try
        {
            var societyScope = GetUserSocietyScope();
            var csvContent = await _propertyImportService.ExportImportResultAsync(importHistoryId, societyScope);

            if (csvContent.Length == 0)
            {
                return NotFound(new { Message = "Import result not found" });
            }

            var fileName = $"PropertyImportResult_{importHistoryId}_{DateTime.UtcNow:yyyyMMdd}.csv";

            _logger.LogInformation("Property import result downloaded: {ImportHistoryId} by user: {UserId}",
                importHistoryId, User.FindFirst("UserId")?.Value);

            return File(csvContent, "text/csv", fileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error downloading property import result: {ImportHistoryId}", importHistoryId);
            return StatusCode(500, "An error occurred while downloading the result");
        }
    }

    /// <summary>
    /// Get property import statistics for a society
    /// </summary>
    [HttpGet("stats")]
    [SocietyScope]
    public async Task<ActionResult<PropertyImportStatsDto>> GetImportStats(Guid societyId, [FromQuery] DateTime? fromDate = null, [FromQuery] DateTime? toDate = null)
    {
        try
        {
            var searchDto = new PropertyImportHistorySearchDto
            {
                SocietyId = societyId,
                FromDate = fromDate,
                ToDate = toDate,
                PageSize = int.MaxValue // Get all records for stats
            };

            var societyScope = GetUserSocietyScope();
            var historyResult = await _propertyImportService.GetImportHistoryAsync(searchDto, societyScope);

            if (!historyResult.Success)
            {
                return BadRequest(historyResult);
            }

            // Calculate aggregate statistics
            var stats = new PropertyImportStatsDto
            {
                BuildingsCreated = historyResult.ImportHistory.Sum(h => h.SuccessfulImports),
                ProcessingTime = TimeSpan.FromMilliseconds(historyResult.ImportHistory.Sum(h => h.ProcessingTime.TotalMilliseconds)),
                ValidationFailures = historyResult.ImportHistory.Sum(h => h.Errors),
                DuplicatesFound = historyResult.ImportHistory.Sum(h => h.Skipped)
            };

            return Ok(stats);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting property import statistics for society: {SocietyId}", societyId);
            return StatusCode(500, new PropertyImportStatsDto());
        }
    }
}

// Global property import controller for SuperAdmins
[Authorize]
[ApiController]
[Route("api/admin/property-import")]
public class AdminPropertyImportController : ControllerBase
{
    private readonly IPropertyImportService _propertyImportService;
    private readonly ILogger<AdminPropertyImportController> _logger;

    public AdminPropertyImportController(IPropertyImportService propertyImportService, ILogger<AdminPropertyImportController> logger)
    {
        _propertyImportService = propertyImportService;
        _logger = logger;
    }

    /// <summary>
    /// Get property import history across all societies (SuperAdmin only)
    /// </summary>
    [HttpGet("history")]
    [Authorize(Policy = "SuperAdminOnly")]
    public async Task<ActionResult<PropertyImportHistoryResponseDto>> GetAllImportHistory([FromQuery] PropertyImportHistorySearchDto searchDto)
    {
        try
        {
            var result = await _propertyImportService.GetImportHistoryAsync(searchDto);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting all property import history");
            return StatusCode(500, new PropertyImportHistoryResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while retrieving import history"
            });
        }
    }

    /// <summary>
    /// Download property import template (global)
    /// </summary>
    [HttpGet("template")]
    [Authorize(Policy = "SuperAdminOnly")]
    public async Task<IActionResult> DownloadGlobalImportTemplate()
    {
        try
        {
            var template = await _propertyImportService.GenerateImportTemplateAsync();

            _logger.LogInformation("Global property import template downloaded by user: {UserId}",
                User.FindFirst("UserId")?.Value);

            return File(template.Content, template.ContentType, template.FileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating global property import template");
            return StatusCode(500, "An error occurred while generating the template");
        }
    }
}