using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Society_Management.Models.DTOs.VisitorReport;
using Society_Management.Services;

namespace Society_Management.Controllers;

/// <summary>
/// Visitor Analysis Report API - Traffic by date/flat/vehicle, peak times for security planning
/// </summary>
[ApiController]
[Route("api/societies/{societyId}/reports/visitor-analysis")]
[Authorize]
public class VisitorAnalysisReportController : ControllerBase
{
    private readonly IVisitorAnalysisReportService _visitorAnalysisService;
    private readonly ILogger<VisitorAnalysisReportController> _logger;

    public VisitorAnalysisReportController(
        IVisitorAnalysisReportService visitorAnalysisService,
        ILogger<VisitorAnalysisReportController> logger)
    {
        _visitorAnalysisService = visitorAnalysisService;
        _logger = logger;
    }

    /// <summary>
    /// Get comprehensive visitor analysis report
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="query">Query parameters including filters and pagination</param>
    /// <returns>Comprehensive visitor analysis with traffic, peak times, and insights</returns>
    [HttpGet]
    [ProducesResponseType(typeof(VisitorAnalysisReportResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetVisitorAnalysisReport(
        [FromRoute] Guid societyId,
        [FromQuery] VisitorAnalysisQueryDto query)
    {
        try
        {
            var report = await _visitorAnalysisService.GetAnalysisReportAsync(societyId, query);
            return Ok(new { success = true, data = report });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating visitor analysis report for society {SocietyId}", societyId);
            return StatusCode(500, new { success = false, error = "Failed to generate visitor analysis report" });
        }
    }

    /// <summary>
    /// Get visitor analysis summary
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="startDate">Start date for analysis</param>
    /// <param name="endDate">End date for analysis</param>
    /// <returns>Summary of visitor metrics</returns>
    [HttpGet("summary")]
    [ProducesResponseType(typeof(VisitorAnalysisSummaryDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSummary(
        [FromRoute] Guid societyId,
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        try
        {
            var summary = await _visitorAnalysisService.GetSummaryAsync(societyId, startDate, endDate);
            return Ok(new { success = true, data = summary });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting visitor summary for society {SocietyId}", societyId);
            return StatusCode(500, new { success = false, error = "Failed to get visitor summary" });
        }
    }

    /// <summary>
    /// Get peak time analysis for security planning
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="startDate">Start date for analysis</param>
    /// <param name="endDate">End date for analysis</param>
    /// <returns>Peak hours, days, and staffing recommendations</returns>
    [HttpGet("peak-times")]
    [ProducesResponseType(typeof(PeakTimeAnalysisDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPeakTimeAnalysis(
        [FromRoute] Guid societyId,
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        try
        {
            var peakTimes = await _visitorAnalysisService.GetPeakTimeAnalysisAsync(societyId, startDate, endDate);
            return Ok(new { success = true, data = peakTimes });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting peak time analysis for society {SocietyId}", societyId);
            return StatusCode(500, new { success = false, error = "Failed to get peak time analysis" });
        }
    }

    /// <summary>
    /// Get vehicle traffic analysis
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="startDate">Start date for analysis</param>
    /// <param name="endDate">End date for analysis</param>
    /// <returns>Vehicle type breakdown, parking usage, and peak vehicle hours</returns>
    [HttpGet("vehicles")]
    [ProducesResponseType(typeof(VehicleAnalysisDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetVehicleAnalysis(
        [FromRoute] Guid societyId,
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        try
        {
            var vehicleAnalysis = await _visitorAnalysisService.GetVehicleAnalysisAsync(societyId, startDate, endDate);
            return Ok(new { success = true, data = vehicleAnalysis });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting vehicle analysis for society {SocietyId}", societyId);
            return StatusCode(500, new { success = false, error = "Failed to get vehicle analysis" });
        }
    }

    /// <summary>
    /// Get unit-wise visitor statistics
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="topCount">Number of top units to return (default: 20)</param>
    /// <param name="startDate">Start date for analysis</param>
    /// <param name="endDate">End date for analysis</param>
    /// <returns>List of units ranked by visitor count</returns>
    [HttpGet("by-unit")]
    [ProducesResponseType(typeof(List<UnitVisitorStatsDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUnitVisitorStats(
        [FromRoute] Guid societyId,
        [FromQuery] int topCount = 20,
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        try
        {
            var unitStats = await _visitorAnalysisService.GetUnitVisitorStatsAsync(
                societyId, topCount, startDate, endDate);
            return Ok(new { success = true, data = unitStats });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting unit visitor stats for society {SocietyId}", societyId);
            return StatusCode(500, new { success = false, error = "Failed to get unit visitor statistics" });
        }
    }

    /// <summary>
    /// Get visitor trends over time
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="months">Number of months for trend data (default: 12)</param>
    /// <returns>Monthly visitor trends with change indicators</returns>
    [HttpGet("trends")]
    [ProducesResponseType(typeof(List<VisitorTrendDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTrends(
        [FromRoute] Guid societyId,
        [FromQuery] int months = 12)
    {
        try
        {
            var trends = await _visitorAnalysisService.GetTrendsAsync(societyId, months);
            return Ok(new { success = true, data = trends });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting visitor trends for society {SocietyId}", societyId);
            return StatusCode(500, new { success = false, error = "Failed to get visitor trends" });
        }
    }

    /// <summary>
    /// Get visitor heatmap data (day/hour matrix)
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="startDate">Start date for analysis</param>
    /// <param name="endDate">End date for analysis</param>
    /// <returns>Heatmap data for visualization</returns>
    [HttpGet("heatmap")]
    [ProducesResponseType(typeof(VisitorHeatmapDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetHeatmap(
        [FromRoute] Guid societyId,
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        try
        {
            var heatmap = await _visitorAnalysisService.GetHeatmapAsync(societyId, startDate, endDate);
            return Ok(new { success = true, data = heatmap });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting visitor heatmap for society {SocietyId}", societyId);
            return StatusCode(500, new { success = false, error = "Failed to get visitor heatmap" });
        }
    }

    /// <summary>
    /// Get frequent visitor analysis
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="startDate">Start date for analysis</param>
    /// <param name="endDate">End date for analysis</param>
    /// <returns>Frequent visitor patterns and statistics</returns>
    [HttpGet("frequent-visitors")]
    [ProducesResponseType(typeof(FrequentVisitorAnalysisDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetFrequentVisitorAnalysis(
        [FromRoute] Guid societyId,
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        try
        {
            var analysis = await _visitorAnalysisService.GetFrequentVisitorAnalysisAsync(
                societyId, startDate, endDate);
            return Ok(new { success = true, data = analysis });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting frequent visitor analysis for society {SocietyId}", societyId);
            return StatusCode(500, new { success = false, error = "Failed to get frequent visitor analysis" });
        }
    }

    /// <summary>
    /// Get security insights and recommendations
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="startDate">Start date for analysis</param>
    /// <param name="endDate">End date for analysis</param>
    /// <returns>Security alerts, denial reasons, and recommendations</returns>
    [HttpGet("security-insights")]
    [ProducesResponseType(typeof(SecurityInsightsDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSecurityInsights(
        [FromRoute] Guid societyId,
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        try
        {
            var insights = await _visitorAnalysisService.GetSecurityInsightsAsync(societyId, startDate, endDate);
            return Ok(new { success = true, data = insights });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting security insights for society {SocietyId}", societyId);
            return StatusCode(500, new { success = false, error = "Failed to get security insights" });
        }
    }

    /// <summary>
    /// Export visitor analysis report
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="request">Export request with format and filters</param>
    /// <returns>Export URL and metadata</returns>
    [HttpPost("export")]
    [ProducesResponseType(typeof(VisitorReportExportResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ExportReport(
        [FromRoute] Guid societyId,
        [FromBody] VisitorReportExportRequestDto request)
    {
        try
        {
            var result = await _visitorAnalysisService.ExportReportAsync(societyId, request);
            return Ok(new { success = true, data = result });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting visitor analysis report for society {SocietyId}", societyId);
            return StatusCode(500, new { success = false, error = "Failed to export report" });
        }
    }

    /// <summary>
    /// Download visitor analysis report
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="format">Export format (CSV, XLSX, PDF)</param>
    /// <param name="startDate">Start date for analysis</param>
    /// <param name="endDate">End date for analysis</param>
    /// <returns>Report file download</returns>
    [HttpGet("download")]
    [ProducesResponseType(typeof(FileResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> DownloadReport(
        [FromRoute] Guid societyId,
        [FromQuery] string format = "CSV",
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        try
        {
            var request = new VisitorReportExportRequestDto
            {
                Format = format,
                StartDate = startDate,
                EndDate = endDate
            };

            var result = await _visitorAnalysisService.DownloadReportAsync(societyId, request);
            if (result == null)
            {
                return BadRequest(new { success = false, error = "Failed to generate report" });
            }

            return File(result.FileContent, result.ContentType, result.FileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error downloading visitor analysis report for society {SocietyId}", societyId);
            return StatusCode(500, new { success = false, error = "Failed to download report" });
        }
    }

    /// <summary>
    /// Get traffic by date range
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="startDate">Start date</param>
    /// <param name="endDate">End date</param>
    /// <returns>Daily traffic breakdown</returns>
    [HttpGet("daily-traffic")]
    [ProducesResponseType(typeof(List<DailyTrafficDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDailyTraffic(
        [FromRoute] Guid societyId,
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        try
        {
            var query = new VisitorAnalysisQueryDto
            {
                StartDate = startDate,
                EndDate = endDate,
                PageSize = 1 // We only need daily traffic from the full report
            };

            var report = await _visitorAnalysisService.GetAnalysisReportAsync(societyId, query);
            return Ok(new { success = true, data = report.DailyTraffic });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting daily traffic for society {SocietyId}", societyId);
            return StatusCode(500, new { success = false, error = "Failed to get daily traffic" });
        }
    }

    /// <summary>
    /// Get hourly traffic pattern
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="startDate">Start date</param>
    /// <param name="endDate">End date</param>
    /// <returns>Hourly traffic breakdown</returns>
    [HttpGet("hourly-traffic")]
    [ProducesResponseType(typeof(List<HourlyTrafficDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetHourlyTraffic(
        [FromRoute] Guid societyId,
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        try
        {
            var query = new VisitorAnalysisQueryDto
            {
                StartDate = startDate,
                EndDate = endDate,
                PageSize = 1
            };

            var report = await _visitorAnalysisService.GetAnalysisReportAsync(societyId, query);
            return Ok(new { success = true, data = report.HourlyTraffic });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting hourly traffic for society {SocietyId}", societyId);
            return StatusCode(500, new { success = false, error = "Failed to get hourly traffic" });
        }
    }

    /// <summary>
    /// Get purpose breakdown
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="startDate">Start date</param>
    /// <param name="endDate">End date</param>
    /// <returns>Visit purpose statistics</returns>
    [HttpGet("by-purpose")]
    [ProducesResponseType(typeof(List<PurposeBreakdownDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPurposeBreakdown(
        [FromRoute] Guid societyId,
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        try
        {
            var query = new VisitorAnalysisQueryDto
            {
                StartDate = startDate,
                EndDate = endDate,
                PageSize = 1
            };

            var report = await _visitorAnalysisService.GetAnalysisReportAsync(societyId, query);
            return Ok(new { success = true, data = report.PurposeBreakdown });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting purpose breakdown for society {SocietyId}", societyId);
            return StatusCode(500, new { success = false, error = "Failed to get purpose breakdown" });
        }
    }

    /// <summary>
    /// Get gate-wise traffic
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="startDate">Start date</param>
    /// <param name="endDate">End date</param>
    /// <returns>Traffic statistics per gate</returns>
    [HttpGet("by-gate")]
    [ProducesResponseType(typeof(List<GateTrafficDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetGateTraffic(
        [FromRoute] Guid societyId,
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        try
        {
            var query = new VisitorAnalysisQueryDto
            {
                StartDate = startDate,
                EndDate = endDate,
                PageSize = 1
            };

            var report = await _visitorAnalysisService.GetAnalysisReportAsync(societyId, query);
            return Ok(new { success = true, data = report.GateTraffic });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting gate traffic for society {SocietyId}", societyId);
            return StatusCode(500, new { success = false, error = "Failed to get gate traffic" });
        }
    }

    /// <summary>
    /// Get top companies/organizations visiting
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="startDate">Start date</param>
    /// <param name="endDate">End date</param>
    /// <returns>Company visit statistics</returns>
    [HttpGet("top-companies")]
    [ProducesResponseType(typeof(List<CompanyVisitStatsDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetTopCompanies(
        [FromRoute] Guid societyId,
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        try
        {
            var query = new VisitorAnalysisQueryDto
            {
                StartDate = startDate,
                EndDate = endDate,
                PageSize = 1
            };

            var report = await _visitorAnalysisService.GetAnalysisReportAsync(societyId, query);
            return Ok(new { success = true, data = report.TopCompanies });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting top companies for society {SocietyId}", societyId);
            return StatusCode(500, new { success = false, error = "Failed to get top companies" });
        }
    }
}
