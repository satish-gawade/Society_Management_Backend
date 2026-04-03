using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Society_Management.Models.DTOs.VendorReport;
using Society_Management.Services;

namespace Society_Management.Controllers;

[ApiController]
[Route("api/societies/{societyId}/vendor-reports")]
[Authorize]
public class VendorPerformanceReportController : ControllerBase
{
    private readonly IVendorPerformanceReportService _reportService;
    private readonly ILogger<VendorPerformanceReportController> _logger;

    public VendorPerformanceReportController(
        IVendorPerformanceReportService reportService,
        ILogger<VendorPerformanceReportController> logger)
    {
        _reportService = reportService;
        _logger = logger;
    }

    /// <summary>
    /// Get comprehensive vendor performance report
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="query">Query parameters</param>
    /// <returns>Complete vendor performance report with metrics, rankings, and trends</returns>
    [HttpGet]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(VendorPerformanceReportResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetVendorPerformanceReport(
        [FromRoute] Guid societyId,
        [FromQuery] VendorPerformanceReportQueryDto query)
    {
        if (query.FromDate > query.ToDate)
        {
            return BadRequest(new VendorPerformanceReportResponseDto
            {
                Success = false,
                Message = "FromDate cannot be later than ToDate"
            });
        }

        var result = await _reportService.GetPerformanceReportAsync(societyId, query);

        if (!result.Success)
        {
            if (result.Message.Contains("not found"))
                return NotFound(result);
            return BadRequest(result);
        }

        return Ok(result);
    }

    /// <summary>
    /// Get vendor performance summary
    /// </summary>
    [HttpGet("summary")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPerformanceSummary([FromRoute] Guid societyId)
    {
        var summary = await _reportService.GetPerformanceSummaryAsync(societyId);

        return Ok(new
        {
            Success = true,
            Message = "Vendor performance summary retrieved successfully",
            SocietyId = societyId,
            GeneratedAt = DateTime.UtcNow,
            Summary = summary
        });
    }

    /// <summary>
    /// Get top performing vendors
    /// </summary>
    [HttpGet("top-performers")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTopPerformers(
        [FromRoute] Guid societyId,
        [FromQuery] int top = 10,
        [FromQuery] string? category = null,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null)
    {
        var query = new VendorPerformanceReportQueryDto
        {
            FromDate = fromDate ?? DateTime.UtcNow.AddMonths(-3),
            ToDate = toDate ?? DateTime.UtcNow,
            Category = category,
            IncludeDetailedMetrics = true,
            IncludeCategoryBreakdown = false,
            IncludeRankings = false,
            IncludeTrends = false,
            SortBy = "PerformanceScore",
            SortDirection = "desc",
            Page = 1,
            PageSize = top
        };

        var result = await _reportService.GetPerformanceReportAsync(societyId, query);

        if (result.Success && result.Report != null)
        {
            return Ok(new
            {
                Success = true,
                Message = "Top performers retrieved successfully",
                SocietyId = societyId,
                Period = result.Report.ReportPeriod,
                Category = category ?? "All",
                TopPerformers = result.Report.VendorMetrics.Take(top)
            });
        }

        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>
    /// Get underperforming vendors
    /// </summary>
    [HttpGet("underperformers")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUnderperformers(
        [FromRoute] Guid societyId,
        [FromQuery] decimal? maxScore = 60,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null)
    {
        var query = new VendorPerformanceReportQueryDto
        {
            FromDate = fromDate ?? DateTime.UtcNow.AddMonths(-3),
            ToDate = toDate ?? DateTime.UtcNow,
            IncludeDetailedMetrics = true,
            IncludeCategoryBreakdown = false,
            IncludeRankings = false,
            IncludeTrends = false,
            SortBy = "PerformanceScore",
            SortDirection = "asc",
            Page = 1,
            PageSize = 1000
        };

        var result = await _reportService.GetPerformanceReportAsync(societyId, query);

        if (result.Success && result.Report != null)
        {
            var underperformers = result.Report.VendorMetrics
                .Where(v => v.PerformanceScore < maxScore)
                .ToList();

            return Ok(new
            {
                Success = true,
                Message = "Underperformers retrieved successfully",
                SocietyId = societyId,
                Period = result.Report.ReportPeriod,
                MaxScoreThreshold = maxScore,
                TotalUnderperformers = underperformers.Count,
                Underperformers = underperformers
            });
        }

        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>
    /// Get vendor rankings
    /// </summary>
    [HttpGet("rankings")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRankings(
        [FromRoute] Guid societyId,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null,
        [FromQuery] int top = 10)
    {
        var query = new VendorPerformanceReportQueryDto
        {
            FromDate = fromDate ?? DateTime.UtcNow.AddMonths(-3),
            ToDate = toDate ?? DateTime.UtcNow,
            IncludeDetailedMetrics = true,
            IncludeCategoryBreakdown = false,
            IncludeRankings = true,
            IncludeTrends = false,
            Page = 1,
            PageSize = top
        };

        var result = await _reportService.GetPerformanceReportAsync(societyId, query);

        if (result.Success && result.Report != null)
        {
            return Ok(new
            {
                Success = true,
                Message = "Vendor rankings retrieved successfully",
                SocietyId = societyId,
                Period = result.Report.ReportPeriod,
                Rankings = result.Report.Rankings
            });
        }

        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>
    /// Get performance by category
    /// </summary>
    [HttpGet("by-category")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPerformanceByCategory(
        [FromRoute] Guid societyId,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null)
    {
        var query = new VendorPerformanceReportQueryDto
        {
            FromDate = fromDate ?? DateTime.UtcNow.AddMonths(-3),
            ToDate = toDate ?? DateTime.UtcNow,
            IncludeDetailedMetrics = false,
            IncludeCategoryBreakdown = true,
            IncludeRankings = true,
            IncludeTrends = false
        };

        var result = await _reportService.GetPerformanceReportAsync(societyId, query);

        if (result.Success && result.Report != null)
        {
            return Ok(new
            {
                Success = true,
                Message = "Category breakdown retrieved successfully",
                SocietyId = societyId,
                Period = result.Report.ReportPeriod,
                TotalCategories = result.Report.CategoryBreakdown.Count,
                Categories = result.Report.CategoryBreakdown,
                CategoryRankings = result.Report.Rankings.ByCategory
            });
        }

        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>
    /// Get performance trends
    /// </summary>
    [HttpGet("trends")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPerformanceTrends(
        [FromRoute] Guid societyId,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null)
    {
        var query = new VendorPerformanceReportQueryDto
        {
            FromDate = fromDate ?? DateTime.UtcNow.AddMonths(-12),
            ToDate = toDate ?? DateTime.UtcNow,
            IncludeDetailedMetrics = false,
            IncludeCategoryBreakdown = false,
            IncludeRankings = false,
            IncludeTrends = true
        };

        var result = await _reportService.GetPerformanceReportAsync(societyId, query);

        if (result.Success && result.Report != null)
        {
            return Ok(new
            {
                Success = true,
                Message = "Performance trends retrieved successfully",
                SocietyId = societyId,
                FromDate = query.FromDate,
                ToDate = query.ToDate,
                Trends = result.Report.MonthlyTrends
            });
        }

        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>
    /// Compare multiple vendors
    /// </summary>
    [HttpPost("compare")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(VendorComparisonResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CompareVendors(
        [FromRoute] Guid societyId,
        [FromBody] VendorComparisonRequestDto request)
    {
        if (request.VendorIds.Count < 2)
        {
            return BadRequest(new VendorComparisonResponseDto
            {
                Success = false,
                Message = "At least 2 vendors required for comparison"
            });
        }

        if (request.VendorIds.Count > 10)
        {
            return BadRequest(new VendorComparisonResponseDto
            {
                Success = false,
                Message = "Maximum 10 vendors can be compared at once"
            });
        }

        var result = await _reportService.CompareVendorsAsync(societyId, request);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>
    /// Get specific vendor performance
    /// </summary>
    [HttpGet("vendor/{vendorId}")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetVendorPerformance(
        [FromRoute] Guid societyId,
        [FromRoute] Guid vendorId,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null)
    {
        var query = new VendorPerformanceReportQueryDto
        {
            FromDate = fromDate ?? DateTime.UtcNow.AddMonths(-3),
            ToDate = toDate ?? DateTime.UtcNow,
            VendorId = vendorId,
            IncludeDetailedMetrics = true,
            IncludeCategoryBreakdown = false,
            IncludeRankings = false,
            IncludeTrends = false
        };

        var result = await _reportService.GetPerformanceReportAsync(societyId, query);

        if (result.Success && result.Report != null)
        {
            var vendorMetrics = result.Report.VendorMetrics.FirstOrDefault();
            if (vendorMetrics == null)
            {
                return NotFound(new { Success = false, Message = "Vendor not found" });
            }

            return Ok(new
            {
                Success = true,
                Message = "Vendor performance retrieved successfully",
                SocietyId = societyId,
                Period = result.Report.ReportPeriod,
                VendorMetrics = vendorMetrics
            });
        }

        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>
    /// Get expiring contracts
    /// </summary>
    [HttpGet("expiring-contracts")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetExpiringContracts(
        [FromRoute] Guid societyId,
        [FromQuery] int daysAhead = 30)
    {
        var query = new VendorPerformanceReportQueryDto
        {
            FromDate = DateTime.UtcNow.AddMonths(-1),
            ToDate = DateTime.UtcNow,
            IncludeDetailedMetrics = true,
            IncludeCategoryBreakdown = false,
            IncludeRankings = false,
            IncludeTrends = false,
            Page = 1,
            PageSize = 1000
        };

        var result = await _reportService.GetPerformanceReportAsync(societyId, query);

        if (result.Success && result.Report != null)
        {
            var expiringVendors = result.Report.VendorMetrics
                .Where(v => v.HasActiveContract && v.DaysUntilContractExpiry <= daysAhead && v.DaysUntilContractExpiry > 0)
                .OrderBy(v => v.DaysUntilContractExpiry)
                .ToList();

            return Ok(new
            {
                Success = true,
                Message = "Expiring contracts retrieved successfully",
                SocietyId = societyId,
                DaysAhead = daysAhead,
                TotalExpiring = expiringVendors.Count,
                Vendors = expiringVendors.Select(v => new
                {
                    v.VendorId,
                    v.VendorName,
                    v.Category,
                    v.ContractEndDate,
                    v.DaysUntilContractExpiry,
                    v.ContractValue,
                    v.Rating,
                    v.PerformanceScore,
                    v.PerformanceGrade
                })
            });
        }

        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>
    /// Export vendor performance report
    /// </summary>
    [HttpPost("export")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(VendorReportExportResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ExportReport(
        [FromRoute] Guid societyId,
        [FromBody] VendorReportExportRequestDto request)
    {
        if (request.FromDate > request.ToDate)
        {
            return BadRequest(new VendorReportExportResponseDto
            {
                Success = false,
                Message = "FromDate cannot be later than ToDate"
            });
        }

        var validFormats = new[] { "xlsx", "pdf", "csv" };
        if (!validFormats.Contains(request.Format.ToLower()))
        {
            return BadRequest(new VendorReportExportResponseDto
            {
                Success = false,
                Message = "Invalid format. Supported formats: xlsx, pdf, csv"
            });
        }

        var result = await _reportService.ExportReportAsync(societyId, request);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>
    /// Download vendor performance report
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
        [FromQuery] string? category = null,
        [FromQuery] bool includeSummary = true,
        [FromQuery] bool includeDetailedMetrics = true,
        [FromQuery] bool includeCategoryBreakdown = true,
        [FromQuery] bool includeRankings = true)
    {
        if (fromDate > toDate)
        {
            return BadRequest("FromDate cannot be later than ToDate");
        }

        var request = new VendorReportExportRequestDto
        {
            FromDate = fromDate,
            ToDate = toDate,
            Category = category,
            Format = format,
            IncludeSummary = includeSummary,
            IncludeDetailedMetrics = includeDetailedMetrics,
            IncludeCategoryBreakdown = includeCategoryBreakdown,
            IncludeRankings = includeRankings
        };

        var result = await _reportService.DownloadReportAsync(societyId, request);

        if (result == null)
        {
            return BadRequest("Failed to generate report");
        }

        return File(result.Content, result.ContentType, result.FileName);
    }

    /// <summary>
    /// Get recommendations for vendor management
    /// </summary>
    [HttpGet("recommendations")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRecommendations([FromRoute] Guid societyId)
    {
        var query = new VendorPerformanceReportQueryDto
        {
            FromDate = DateTime.UtcNow.AddMonths(-3),
            ToDate = DateTime.UtcNow,
            IncludeDetailedMetrics = true,
            IncludeCategoryBreakdown = true,
            IncludeRankings = false,
            IncludeTrends = false
        };

        var result = await _reportService.GetPerformanceReportAsync(societyId, query);

        if (result.Success && result.Report != null)
        {
            return Ok(new
            {
                Success = true,
                Message = "Recommendations retrieved successfully",
                SocietyId = societyId,
                GeneratedAt = DateTime.UtcNow,
                Summary = new
                {
                    result.Report.Summary.TotalVendors,
                    result.Report.Summary.ActiveVendors,
                    result.Report.Summary.AverageRating,
                    result.Report.Summary.ExpiringContracts
                },
                TopPerformers = result.Report.TopPerformers,
                Underperformers = result.Report.Underperformers,
                Recommendations = result.Report.Recommendations
            });
        }

        return result.Success ? Ok(result) : BadRequest(result);
    }
}
