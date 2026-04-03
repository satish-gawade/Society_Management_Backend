using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Society_Management.Models.DTOs.Dashboard;
using Society_Management.Services;

namespace Society_Management.Controllers;

/// <summary>
/// Admin Dashboard KPI endpoints
/// </summary>
[ApiController]
[Route("api/societies/{societyId:guid}/dashboard")]
[Authorize]
public class DashboardController : ControllerBase
{
    private readonly IDashboardService _dashboardService;
    private readonly ILogger<DashboardController> _logger;

    public DashboardController(
        IDashboardService dashboardService,
        ILogger<DashboardController> logger)
    {
        _dashboardService = dashboardService;
        _logger = logger;
    }

    /// <summary>
    /// Get comprehensive admin dashboard with all KPIs
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="query">Query parameters for filtering and customization</param>
    /// <returns>Complete dashboard data</returns>
    [HttpGet]
    [ProducesResponseType(typeof(DashboardResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetDashboard(
        [FromRoute] Guid societyId,
        [FromQuery] DashboardQueryDto query)
    {
        var result = await _dashboardService.GetDashboardAsync(societyId, query);

        if (!result.Success)
        {
            return NotFound(new { message = result.Message });
        }

        return Ok(result);
    }

    /// <summary>
    /// Get collection (payment) KPIs only
    /// </summary>
    [HttpGet("collection")]
    [ProducesResponseType(typeof(CollectionKpiResponseDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCollectionKpis(
        [FromRoute] Guid societyId,
        [FromQuery] DashboardQueryDto query)
    {
        var result = await _dashboardService.GetCollectionKpisAsync(societyId, query);
        return Ok(result);
    }

    /// <summary>
    /// Get outstanding (dues) KPIs only
    /// </summary>
    [HttpGet("outstanding")]
    [ProducesResponseType(typeof(OutstandingKpiResponseDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetOutstandingKpis(
        [FromRoute] Guid societyId,
        [FromQuery] DashboardQueryDto query)
    {
        var result = await _dashboardService.GetOutstandingKpisAsync(societyId, query);
        return Ok(result);
    }

    /// <summary>
    /// Get complaint KPIs only
    /// </summary>
    [HttpGet("complaints")]
    [ProducesResponseType(typeof(ComplaintKpiResponseDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetComplaintKpis(
        [FromRoute] Guid societyId,
        [FromQuery] DashboardQueryDto query)
    {
        var result = await _dashboardService.GetComplaintKpisAsync(societyId, query);
        return Ok(result);
    }

    /// <summary>
    /// Get visitor KPIs only
    /// </summary>
    [HttpGet("visitors")]
    [ProducesResponseType(typeof(VisitorKpiResponseDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetVisitorKpis(
        [FromRoute] Guid societyId,
        [FromQuery] DashboardQueryDto query)
    {
        var result = await _dashboardService.GetVisitorKpisAsync(societyId, query);
        return Ok(result);
    }

    /// <summary>
    /// Get amenity KPIs only
    /// </summary>
    [HttpGet("amenities")]
    [ProducesResponseType(typeof(AmenityKpiResponseDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAmenityKpis(
        [FromRoute] Guid societyId,
        [FromQuery] DashboardQueryDto query)
    {
        var result = await _dashboardService.GetAmenityKpisAsync(societyId, query);
        return Ok(result);
    }

    /// <summary>
    /// Get property KPIs (units, buildings, occupancy)
    /// </summary>
    [HttpGet("property")]
    [ProducesResponseType(typeof(PropertyKpiDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPropertyKpis([FromRoute] Guid societyId)
    {
        var result = await _dashboardService.GetPropertyKpisAsync(societyId);
        return Ok(result);
    }

    /// <summary>
    /// Get list of defaulters (units with outstanding dues)
    /// </summary>
    [HttpGet("defaulters")]
    [ProducesResponseType(typeof(DefaultersListResponseDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDefaulters(
        [FromRoute] Guid societyId,
        [FromQuery] OutstandingDetailsQueryDto query)
    {
        var result = await _dashboardService.GetDefaultersAsync(societyId, query);
        return Ok(result);
    }

    /// <summary>
    /// Get society health score with breakdown
    /// </summary>
    [HttpGet("health-score")]
    [ProducesResponseType(typeof(HealthScoreResponseDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetHealthScore([FromRoute] Guid societyId)
    {
        var result = await _dashboardService.GetHealthScoreAsync(societyId);
        return Ok(result);
    }

    /// <summary>
    /// Get mini KPI cards for quick overview
    /// </summary>
    [HttpGet("mini-cards")]
    [ProducesResponseType(typeof(List<MiniKpiCardDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetMiniKpiCards([FromRoute] Guid societyId)
    {
        var result = await _dashboardService.GetMiniKpiCardsAsync(societyId);
        return Ok(result);
    }

    /// <summary>
    /// Export dashboard data as PDF, Excel, or CSV
    /// </summary>
    [HttpPost("export")]
    [ProducesResponseType(typeof(DashboardExportResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ExportDashboard(
        [FromRoute] Guid societyId,
        [FromBody] DashboardExportRequestDto request)
    {
        var validFormats = new[] { "pdf", "xlsx", "csv" };
        if (!validFormats.Contains(request.Format.ToLower()))
        {
            return BadRequest(new { message = "Invalid export format. Supported formats: pdf, xlsx, csv" });
        }

        var result = await _dashboardService.ExportDashboardAsync(societyId, request);

        if (!result.Success)
        {
            return BadRequest(new { message = result.Message });
        }

        return Ok(result);
    }
}
