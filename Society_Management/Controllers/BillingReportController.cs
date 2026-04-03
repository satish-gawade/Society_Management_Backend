using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Society_Management.Models.DTOs.BillingReport;
using Society_Management.Services;

namespace Society_Management.Controllers;

[ApiController]
[Route("api/societies/{societyId}/billing-reports")]
[Authorize]
public class BillingReportController : ControllerBase
{
    private readonly IBillingReportService _billingReportService;
    private readonly ILogger<BillingReportController> _logger;

    public BillingReportController(
        IBillingReportService billingReportService,
        ILogger<BillingReportController> logger)
    {
        _billingReportService = billingReportService;
        _logger = logger;
    }

    /// <summary>
    /// Get monthly billing report with comprehensive metrics
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="query">Report query parameters</param>
    /// <returns>Complete billing report with summary, breakdowns, trends, and line items</returns>
    [HttpGet]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(BillingReportResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetBillingReport(
        [FromRoute] Guid societyId,
        [FromQuery] BillingReportQueryDto query)
    {
        if (query.FromDate > query.ToDate)
        {
            return BadRequest(new BillingReportResponseDto
            {
                Success = false,
                Message = "FromDate cannot be later than ToDate"
            });
        }

        var result = await _billingReportService.GetBillingReportAsync(societyId, query);

        if (!result.Success)
        {
            if (result.Message.Contains("not found"))
                return NotFound(result);
            return BadRequest(result);
        }

        return Ok(result);
    }

    /// <summary>
    /// Get billing summary for a specific date range
    /// </summary>
    [HttpGet("summary")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(BillingReportResponseDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetBillingSummary(
        [FromRoute] Guid societyId,
        [FromQuery] DateTime fromDate,
        [FromQuery] DateTime toDate,
        [FromQuery] Guid? buildingId = null)
    {
        var query = new BillingReportQueryDto
        {
            FromDate = fromDate,
            ToDate = toDate,
            BuildingId = buildingId,
            IncludeLineItems = false,
            IncludeBuildingBreakdown = true,
            IncludeTrends = true
        };

        var result = await _billingReportService.GetBillingReportAsync(societyId, query);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>
    /// Get collection summary with payment method breakdown
    /// </summary>
    [HttpGet("collection-summary")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(CollectionSummaryResponseDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCollectionSummary(
        [FromRoute] Guid societyId,
        [FromQuery] CollectionSummaryQueryDto query)
    {
        if (query.FromDate > query.ToDate)
        {
            return BadRequest(new CollectionSummaryResponseDto
            {
                Success = false,
                Message = "FromDate cannot be later than ToDate"
            });
        }

        var result = await _billingReportService.GetCollectionSummaryAsync(societyId, query);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>
    /// Get outstanding report with aging analysis
    /// </summary>
    [HttpGet("outstanding")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(OutstandingReportResponseDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetOutstandingReport(
        [FromRoute] Guid societyId,
        [FromQuery] OutstandingReportQueryDto query)
    {
        var result = await _billingReportService.GetOutstandingReportAsync(societyId, query);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>
    /// Get building-wise billing breakdown
    /// </summary>
    [HttpGet("by-building")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(BillingReportResponseDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetBillingByBuilding(
        [FromRoute] Guid societyId,
        [FromQuery] DateTime fromDate,
        [FromQuery] DateTime toDate)
    {
        var query = new BillingReportQueryDto
        {
            FromDate = fromDate,
            ToDate = toDate,
            IncludeLineItems = false,
            IncludeBuildingBreakdown = true,
            IncludeTrends = false
        };

        var result = await _billingReportService.GetBillingReportAsync(societyId, query);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>
    /// Get monthly billing trends
    /// </summary>
    [HttpGet("trends")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(BillingReportResponseDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetBillingTrends(
        [FromRoute] Guid societyId,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null)
    {
        var query = new BillingReportQueryDto
        {
            FromDate = fromDate ?? DateTime.UtcNow.AddMonths(-12),
            ToDate = toDate ?? DateTime.UtcNow,
            IncludeLineItems = false,
            IncludeBuildingBreakdown = false,
            IncludeTrends = true
        };

        var result = await _billingReportService.GetBillingReportAsync(societyId, query);

        if (result.Success && result.Report != null)
        {
            // Return only trends for this endpoint
            return Ok(new
            {
                Success = true,
                Message = "Billing trends retrieved successfully",
                SocietyId = societyId,
                FromDate = query.FromDate,
                ToDate = query.ToDate,
                Trends = result.Report.MonthlyTrends
            });
        }

        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>
    /// Get aging analysis for outstanding bills
    /// </summary>
    [HttpGet("aging")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAgingAnalysis(
        [FromRoute] Guid societyId,
        [FromQuery] Guid? buildingId = null)
    {
        var query = new BillingReportQueryDto
        {
            FromDate = DateTime.UtcNow.AddYears(-5), // Get all bills
            ToDate = DateTime.UtcNow,
            BuildingId = buildingId,
            IncludeLineItems = false,
            IncludeBuildingBreakdown = false,
            IncludeTrends = false
        };

        var result = await _billingReportService.GetBillingReportAsync(societyId, query);

        if (result.Success && result.Report != null)
        {
            return Ok(new
            {
                Success = true,
                Message = "Aging analysis retrieved successfully",
                SocietyId = societyId,
                GeneratedAt = DateTime.UtcNow,
                AgingAnalysis = result.Report.AgingAnalysis
            });
        }

        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>
    /// Get top defaulters list
    /// </summary>
    [HttpGet("defaulters")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDefaulters(
        [FromRoute] Guid societyId,
        [FromQuery] int top = 20)
    {
        var query = new BillingReportQueryDto
        {
            FromDate = DateTime.UtcNow.AddYears(-5),
            ToDate = DateTime.UtcNow,
            IncludeLineItems = false,
            IncludeBuildingBreakdown = false,
            IncludeTrends = false
        };

        var result = await _billingReportService.GetBillingReportAsync(societyId, query);

        if (result.Success && result.Report != null)
        {
            return Ok(new
            {
                Success = true,
                Message = "Defaulters list retrieved successfully",
                SocietyId = societyId,
                GeneratedAt = DateTime.UtcNow,
                TotalDefaulters = result.Report.TopDefaulters.Count,
                TotalOutstanding = result.Report.TopDefaulters.Sum(d => d.TotalOutstandingAmount),
                Defaulters = result.Report.TopDefaulters.Take(top)
            });
        }

        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>
    /// Export billing report to file (XLSX, PDF, or CSV)
    /// </summary>
    [HttpPost("export")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(BillingReportExportResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ExportReport(
        [FromRoute] Guid societyId,
        [FromBody] BillingReportExportRequestDto request)
    {
        if (request.FromDate > request.ToDate)
        {
            return BadRequest(new BillingReportExportResponseDto
            {
                Success = false,
                Message = "FromDate cannot be later than ToDate"
            });
        }

        var validFormats = new[] { "xlsx", "pdf", "csv" };
        if (!validFormats.Contains(request.Format.ToLower()))
        {
            return BadRequest(new BillingReportExportResponseDto
            {
                Success = false,
                Message = "Invalid format. Supported formats: xlsx, pdf, csv"
            });
        }

        var result = await _billingReportService.ExportReportAsync(societyId, request);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>
    /// Download billing report as file
    /// </summary>
    [HttpGet("download")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> DownloadReport(
        [FromRoute] Guid societyId,
        [FromQuery] DateTime fromDate,
        [FromQuery] DateTime toDate,
        [FromQuery] string format = "xlsx",
        [FromQuery] Guid? buildingId = null,
        [FromQuery] string? status = null,
        [FromQuery] string? billType = null,
        [FromQuery] bool includeSummary = true,
        [FromQuery] bool includeBuildingBreakdown = true,
        [FromQuery] bool includeAgingAnalysis = true,
        [FromQuery] bool includeLineItems = true)
    {
        if (fromDate > toDate)
        {
            return BadRequest("FromDate cannot be later than ToDate");
        }

        var request = new BillingReportExportRequestDto
        {
            FromDate = fromDate,
            ToDate = toDate,
            BuildingId = buildingId,
            Status = status,
            BillType = billType,
            Format = format,
            IncludeSummary = includeSummary,
            IncludeBuildingBreakdown = includeBuildingBreakdown,
            IncludeAgingAnalysis = includeAgingAnalysis,
            IncludeLineItems = includeLineItems
        };

        var result = await _billingReportService.DownloadReportAsync(societyId, request);

        if (result == null)
        {
            return BadRequest("Failed to generate report");
        }

        return File(result.Content, result.ContentType, result.FileName);
    }

    /// <summary>
    /// Get billing report for specific unit
    /// </summary>
    [HttpGet("unit/{unitId}")]
    [Authorize(Policy = "SocietyUser")]
    [ProducesResponseType(typeof(BillingReportResponseDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUnitBillingReport(
        [FromRoute] Guid societyId,
        [FromRoute] Guid unitId,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null)
    {
        var query = new BillingReportQueryDto
        {
            FromDate = fromDate ?? DateTime.UtcNow.AddMonths(-12),
            ToDate = toDate ?? DateTime.UtcNow,
            UnitId = unitId,
            IncludeLineItems = true,
            IncludeBuildingBreakdown = false,
            IncludeTrends = false
        };

        var result = await _billingReportService.GetBillingReportAsync(societyId, query);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>
    /// Get billing report for specific building
    /// </summary>
    [HttpGet("building/{buildingId}")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(BillingReportResponseDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetBuildingBillingReport(
        [FromRoute] Guid societyId,
        [FromRoute] Guid buildingId,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null)
    {
        var query = new BillingReportQueryDto
        {
            FromDate = fromDate ?? DateTime.UtcNow.AddMonths(-3),
            ToDate = toDate ?? DateTime.UtcNow,
            BuildingId = buildingId,
            IncludeLineItems = true,
            IncludeBuildingBreakdown = true,
            IncludeTrends = true
        };

        var result = await _billingReportService.GetBillingReportAsync(societyId, query);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>
    /// Get overdue bills report
    /// </summary>
    [HttpGet("overdue")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(BillingReportResponseDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetOverdueBillsReport(
        [FromRoute] Guid societyId,
        [FromQuery] Guid? buildingId = null,
        [FromQuery] int? minDaysOverdue = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        var query = new BillingReportQueryDto
        {
            FromDate = DateTime.UtcNow.AddYears(-2),
            ToDate = DateTime.UtcNow,
            BuildingId = buildingId,
            OverdueOnly = true,
            IncludeLineItems = true,
            IncludeBuildingBreakdown = true,
            IncludeTrends = false,
            Page = page,
            PageSize = pageSize,
            SortBy = "DueDate",
            SortDirection = "asc"
        };

        var result = await _billingReportService.GetBillingReportAsync(societyId, query);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>
    /// Get status-wise billing breakdown
    /// </summary>
    [HttpGet("by-status")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetBillingByStatus(
        [FromRoute] Guid societyId,
        [FromQuery] DateTime fromDate,
        [FromQuery] DateTime toDate)
    {
        var query = new BillingReportQueryDto
        {
            FromDate = fromDate,
            ToDate = toDate,
            IncludeLineItems = false,
            IncludeBuildingBreakdown = false,
            IncludeTrends = false
        };

        var result = await _billingReportService.GetBillingReportAsync(societyId, query);

        if (result.Success && result.Report != null)
        {
            return Ok(new
            {
                Success = true,
                Message = "Status breakdown retrieved successfully",
                SocietyId = societyId,
                FromDate = fromDate,
                ToDate = toDate,
                StatusBreakdown = result.Report.StatusBreakdown,
                TypeBreakdown = result.Report.TypeBreakdown
            });
        }

        return result.Success ? Ok(result) : BadRequest(result);
    }
}
