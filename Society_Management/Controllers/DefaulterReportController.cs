using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Society_Management.Models.DTOs.DefaulterReport;
using Society_Management.Services;

namespace Society_Management.Controllers;

[ApiController]
[Route("api/societies/{societyId}/defaulter-reports")]
[Authorize]
public class DefaulterReportController : ControllerBase
{
    private readonly IDefaulterReportService _defaulterReportService;
    private readonly ILogger<DefaulterReportController> _logger;

    public DefaulterReportController(
        IDefaulterReportService defaulterReportService,
        ILogger<DefaulterReportController> logger)
    {
        _defaulterReportService = defaulterReportService;
        _logger = logger;
    }

    /// <summary>
    /// Get comprehensive defaulter report with aging buckets
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="query">Query parameters</param>
    /// <returns>Complete defaulter report with summary, aging analysis, and defaulter list</returns>
    [HttpGet]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(DefaulterReportResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetDefaulterReport(
        [FromRoute] Guid societyId,
        [FromQuery] DefaulterReportQueryDto query)
    {
        var result = await _defaulterReportService.GetDefaulterReportAsync(societyId, query);

        if (!result.Success)
        {
            if (result.Message.Contains("not found"))
                return NotFound(result);
            return BadRequest(result);
        }

        return Ok(result);
    }

    /// <summary>
    /// Get defaulter summary statistics
    /// </summary>
    [HttpGet("summary")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(DefaulterSummaryDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDefaulterSummary([FromRoute] Guid societyId)
    {
        var summary = await _defaulterReportService.GetDefaulterSummaryAsync(societyId);

        return Ok(new
        {
            Success = true,
            Message = "Defaulter summary retrieved successfully",
            SocietyId = societyId,
            GeneratedAt = DateTime.UtcNow,
            Summary = summary
        });
    }

    /// <summary>
    /// Get aging analysis for outstanding amounts
    /// </summary>
    [HttpGet("aging")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(DefaulterAgingAnalysisDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAgingAnalysis(
        [FromRoute] Guid societyId,
        [FromQuery] Guid? buildingId = null)
    {
        var analysis = await _defaulterReportService.GetAgingAnalysisAsync(societyId, buildingId);

        return Ok(new
        {
            Success = true,
            Message = "Aging analysis retrieved successfully",
            SocietyId = societyId,
            BuildingId = buildingId,
            GeneratedAt = DateTime.UtcNow,
            AgingAnalysis = analysis
        });
    }

    /// <summary>
    /// Get defaulters by aging bucket
    /// </summary>
    [HttpGet("by-aging/{bucket}")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(DefaulterReportResponseDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDefaultersByAgingBucket(
        [FromRoute] Guid societyId,
        [FromRoute] string bucket,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        var validBuckets = new[] { "current", "1-30", "31-60", "61-90", "91-180", "over180" };
        if (!validBuckets.Contains(bucket.ToLower()))
        {
            return BadRequest(new DefaulterReportResponseDto
            {
                Success = false,
                Message = "Invalid aging bucket. Valid values: current, 1-30, 31-60, 61-90, 91-180, over180"
            });
        }

        var query = new DefaulterReportQueryDto
        {
            AgingBucket = bucket,
            Page = page,
            PageSize = pageSize,
            SortBy = "OutstandingAmount",
            SortDirection = "desc"
        };

        var result = await _defaulterReportService.GetDefaulterReportAsync(societyId, query);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>
    /// Get high risk defaulters (over 90 days or over 50K)
    /// </summary>
    [HttpGet("high-risk")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(DefaulterReportResponseDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetHighRiskDefaulters(
        [FromRoute] Guid societyId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        var query = new DefaulterReportQueryDto
        {
            MinDaysOverdue = 90,
            Page = page,
            PageSize = pageSize,
            SortBy = "OutstandingAmount",
            SortDirection = "desc"
        };

        var result = await _defaulterReportService.GetDefaulterReportAsync(societyId, query);

        if (result.Success && result.Report != null)
        {
            // Also include high-value defaulters
            var highValueQuery = new DefaulterReportQueryDto
            {
                MinOutstandingAmount = 50000,
                Page = 1,
                PageSize = 1000
            };
            var highValueResult = await _defaulterReportService.GetDefaulterReportAsync(societyId, highValueQuery);

            if (highValueResult.Success && highValueResult.Report != null)
            {
                var combined = result.Report.Defaulters
                    .Union(highValueResult.Report.Defaulters.Where(d => d.MaxDaysOverdue < 90))
                    .DistinctBy(d => d.UnitId)
                    .OrderByDescending(d => d.TotalOutstanding)
                    .ToList();

                result.Report.Defaulters = combined.Skip((page - 1) * pageSize).Take(pageSize).ToList();
                result.Report.Pagination.TotalItems = combined.Count;
                result.Report.Pagination.TotalPages = (int)Math.Ceiling((double)combined.Count / pageSize);
            }
        }

        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>
    /// Get chronic defaulters (3+ overdue bills)
    /// </summary>
    [HttpGet("chronic")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(DefaulterReportResponseDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetChronicDefaulters(
        [FromRoute] Guid societyId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        var query = new DefaulterReportQueryDto
        {
            ChronicDefaultersOnly = true,
            Page = page,
            PageSize = pageSize,
            SortBy = "BillCount",
            SortDirection = "desc"
        };

        var result = await _defaulterReportService.GetDefaulterReportAsync(societyId, query);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>
    /// Get defaulters by building
    /// </summary>
    [HttpGet("by-building/{buildingId}")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(DefaulterReportResponseDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDefaultersByBuilding(
        [FromRoute] Guid societyId,
        [FromRoute] Guid buildingId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        var query = new DefaulterReportQueryDto
        {
            BuildingId = buildingId,
            Page = page,
            PageSize = pageSize,
            SortBy = "OutstandingAmount",
            SortDirection = "desc"
        };

        var result = await _defaulterReportService.GetDefaulterReportAsync(societyId, query);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>
    /// Get collection priorities and recommendations
    /// </summary>
    [HttpGet("collection-priorities")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCollectionPriorities([FromRoute] Guid societyId)
    {
        var query = new DefaulterReportQueryDto
        {
            IncludeBillDetails = false,
            Page = 1,
            PageSize = 10000
        };

        var result = await _defaulterReportService.GetDefaulterReportAsync(societyId, query);

        if (result.Success && result.Report != null)
        {
            return Ok(new
            {
                Success = true,
                Message = "Collection priorities retrieved successfully",
                SocietyId = societyId,
                GeneratedAt = DateTime.UtcNow,
                TotalOutstanding = result.Report.Summary.TotalOutstandingAmount,
                TotalDefaulters = result.Report.Summary.TotalDefaulters,
                Priorities = result.Report.CollectionPriorities
            });
        }

        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>
    /// Export defaulter report
    /// </summary>
    [HttpPost("export")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(DefaulterReportExportResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ExportReport(
        [FromRoute] Guid societyId,
        [FromBody] DefaulterReportExportRequestDto request)
    {
        var validFormats = new[] { "xlsx", "pdf", "csv" };
        if (!validFormats.Contains(request.Format.ToLower()))
        {
            return BadRequest(new DefaulterReportExportResponseDto
            {
                Success = false,
                Message = "Invalid format. Supported formats: xlsx, pdf, csv"
            });
        }

        var result = await _defaulterReportService.ExportReportAsync(societyId, request);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>
    /// Download defaulter report
    /// </summary>
    [HttpGet("download")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> DownloadReport(
        [FromRoute] Guid societyId,
        [FromQuery] string format = "xlsx",
        [FromQuery] Guid? buildingId = null,
        [FromQuery] decimal? minAmount = null,
        [FromQuery] int? minDaysOverdue = null,
        [FromQuery] string? agingBucket = null,
        [FromQuery] bool includeSummary = true,
        [FromQuery] bool includeAgingAnalysis = true,
        [FromQuery] bool includeContactDetails = true,
        [FromQuery] bool includeBillDetails = false)
    {
        var request = new DefaulterReportExportRequestDto
        {
            BuildingId = buildingId,
            MinOutstandingAmount = minAmount,
            MinDaysOverdue = minDaysOverdue,
            AgingBucket = agingBucket,
            Format = format,
            IncludeSummary = includeSummary,
            IncludeAgingAnalysis = includeAgingAnalysis,
            IncludeContactDetails = includeContactDetails,
            IncludeBillDetails = includeBillDetails
        };

        var result = await _defaulterReportService.DownloadReportAsync(societyId, request);

        if (result == null)
        {
            return BadRequest("Failed to generate report");
        }

        return File(result.Content, result.ContentType, result.FileName);
    }

    /// <summary>
    /// Send payment reminders to defaulters
    /// </summary>
    [HttpPost("send-reminders")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(SendReminderResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SendReminders(
        [FromRoute] Guid societyId,
        [FromBody] SendDefaulterReminderDto request)
    {
        var validChannels = new[] { "Email", "SMS", "Both" };
        if (!validChannels.Contains(request.Channel))
        {
            return BadRequest(new SendReminderResponseDto
            {
                Success = false,
                Message = "Invalid channel. Valid values: Email, SMS, Both"
            });
        }

        var result = await _defaulterReportService.SendRemindersAsync(societyId, request);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>
    /// Send reminders to all defaulters
    /// </summary>
    [HttpPost("send-bulk-reminders")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(SendReminderResponseDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> SendBulkReminders(
        [FromRoute] Guid societyId,
        [FromQuery] string channel = "Both",
        [FromQuery] int? minDaysOverdue = null,
        [FromQuery] decimal? minAmount = null)
    {
        var request = new SendDefaulterReminderDto
        {
            Channel = channel,
            MinDaysOverdue = minDaysOverdue,
            MinOutstandingAmount = minAmount
        };

        var result = await _defaulterReportService.SendRemindersAsync(societyId, request);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>
    /// Get defaulter details for a specific unit
    /// </summary>
    [HttpGet("unit/{unitId}")]
    [Authorize(Policy = "SocietyUser")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetUnitDefaulterDetails(
        [FromRoute] Guid societyId,
        [FromRoute] Guid unitId)
    {
        var query = new DefaulterReportQueryDto
        {
            IncludeBillDetails = true,
            IncludeContactDetails = true,
            Page = 1,
            PageSize = 10000
        };

        var result = await _defaulterReportService.GetDefaulterReportAsync(societyId, query);

        if (result.Success && result.Report != null)
        {
            var unitDefaulter = result.Report.Defaulters.FirstOrDefault(d => d.UnitId == unitId);

            if (unitDefaulter == null)
            {
                return Ok(new
                {
                    Success = true,
                    Message = "Unit has no outstanding dues",
                    UnitId = unitId,
                    IsDefaulter = false
                });
            }

            return Ok(new
            {
                Success = true,
                Message = "Unit defaulter details retrieved successfully",
                UnitId = unitId,
                IsDefaulter = true,
                Details = unitDefaulter
            });
        }

        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>
    /// Get building-wise defaulter breakdown
    /// </summary>
    [HttpGet("building-breakdown")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetBuildingBreakdown([FromRoute] Guid societyId)
    {
        var query = new DefaulterReportQueryDto
        {
            IncludeBillDetails = false,
            Page = 1,
            PageSize = 10000
        };

        var result = await _defaulterReportService.GetDefaulterReportAsync(societyId, query);

        if (result.Success && result.Report != null)
        {
            return Ok(new
            {
                Success = true,
                Message = "Building breakdown retrieved successfully",
                SocietyId = societyId,
                GeneratedAt = DateTime.UtcNow,
                TotalOutstanding = result.Report.Summary.TotalOutstandingAmount,
                TotalDefaulters = result.Report.Summary.TotalDefaulters,
                Buildings = result.Report.BuildingBreakdown
            });
        }

        return result.Success ? Ok(result) : BadRequest(result);
    }
}
