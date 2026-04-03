using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Society_Management.Authorization.Attributes;
using Society_Management.Models.DTOs.Ledger;
using Society_Management.Services;

namespace Society_Management.Controllers;

/// <summary>
/// Controller for society-level ledger operations, financial reporting, and analytics
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class SocietyLedgerController : ControllerBase
{
    private readonly ISocietyLedgerService _societyLedgerService;
    private readonly ILogger<SocietyLedgerController> _logger;

    public SocietyLedgerController(ISocietyLedgerService societyLedgerService, ILogger<SocietyLedgerController> logger)
    {
        _societyLedgerService = societyLedgerService;
        _logger = logger;
    }

    #region Society Ledger Summary and Aggregation

    /// <summary>
    /// Get aggregated society ledger summary with flexible filtering and grouping
    /// </summary>
    /// <param name="societyId">Society ID to get ledger summary for</param>
    /// <param name="searchDto">Search and filtering parameters</param>
    /// <returns>Aggregated society ledger summary</returns>
    [HttpPost("{societyId}/summary")]
    [RequireSocietyAccess("Admin", "Manager", "Accountant")]
    public async Task<ActionResult<SocietyLedgerResponseDto>> GetSocietyLedgerSummary(
        Guid societyId, 
        [FromBody] SocietyLedgerSearchDto searchDto)
    {
        try
        {
            _logger.LogInformation("Getting society ledger summary for society: {SocietyId} with filters", societyId);

            var societyScope = GetSocietyScope();
            var result = await _societyLedgerService.GetSocietyLedgerSummaryAsync(societyId, searchDto, societyScope);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting society ledger summary for society: {SocietyId}", societyId);
            return StatusCode(500, new SocietyLedgerResponseDto
            {
                Success = false,
                Message = "An error occurred while retrieving society ledger summary"
            });
        }
    }

    /// <summary>
    /// Get unit-level ledger aggregates for detailed analysis
    /// </summary>
    /// <param name="societyId">Society ID to get unit aggregates for</param>
    /// <param name="searchDto">Search and filtering parameters</param>
    /// <returns>Unit-level aggregated data</returns>
    [HttpPost("{societyId}/units/aggregates")]
    [RequireSocietyAccess("Admin", "Manager", "Accountant")]
    public async Task<ActionResult<SocietyLedgerResponseDto>> GetUnitLedgerAggregates(
        Guid societyId, 
        [FromBody] SocietyLedgerSearchDto searchDto)
    {
        try
        {
            _logger.LogInformation("Getting unit ledger aggregates for society: {SocietyId}", societyId);

            var societyScope = GetSocietyScope();
            var result = await _societyLedgerService.GetUnitLedgerAggregatesAsync(societyId, searchDto, societyScope);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting unit ledger aggregates for society: {SocietyId}", societyId);
            return StatusCode(500, new SocietyLedgerResponseDto
            {
                Success = false,
                Message = "An error occurred while retrieving unit ledger aggregates"
            });
        }
    }

    /// <summary>
    /// Perform bulk analysis of units based on specified criteria
    /// </summary>
    /// <param name="analysisDto">Bulk analysis parameters</param>
    /// <returns>Bulk analysis results</returns>
    [HttpPost("bulk-analysis")]
    [RequireSocietyAccess("Admin", "Manager", "Accountant")]
    public async Task<ActionResult<SocietyLedgerResponseDto>> BulkAnalyzeUnits([FromBody] BulkLedgerAnalysisDto analysisDto)
    {
        try
        {
            _logger.LogInformation("Performing bulk ledger analysis");

            var societyScope = GetSocietyScope();
            var result = await _societyLedgerService.BulkAnalyzeUnitsAsync(analysisDto, societyScope);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error performing bulk ledger analysis");
            return StatusCode(500, new SocietyLedgerResponseDto
            {
                Success = false,
                Message = "An error occurred during bulk analysis"
            });
        }
    }

    #endregion

    #region Financial Reports

    /// <summary>
    /// Generate comprehensive financial report for a society
    /// </summary>
    /// <param name="societyId">Society ID to generate report for</param>
    /// <param name="fromDate">Report start date</param>
    /// <param name="toDate">Report end date</param>
    /// <returns>Comprehensive financial report</returns>
    [HttpGet("{societyId}/financial-report")]
    [RequireSocietyAccess("Admin", "Manager", "Accountant")]
    public async Task<ActionResult<SocietyFinancialReportDto>> GenerateFinancialReport(
        Guid societyId, 
        [FromQuery] DateTime fromDate, 
        [FromQuery] DateTime toDate)
    {
        try
        {
            if (fromDate >= toDate)
            {
                return BadRequest(new { Message = "From date must be before to date" });
            }

            var timeSpan = toDate - fromDate;
            if (timeSpan.TotalDays > 365)
            {
                return BadRequest(new { Message = "Report period cannot exceed 365 days" });
            }

            _logger.LogInformation("Generating financial report for society: {SocietyId} from {FromDate} to {ToDate}", 
                societyId, fromDate, toDate);

            var societyScope = GetSocietyScope();
            var result = await _societyLedgerService.GenerateFinancialReportAsync(societyId, fromDate, toDate, societyScope);

            if (result.SocietyId == Guid.Empty)
            {
                return NotFound(new { Message = "Society not found or access denied" });
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating financial report for society: {SocietyId}", societyId);
            return StatusCode(500, new { Message = "An error occurred while generating the financial report" });
        }
    }

    /// <summary>
    /// Generate cash flow statement for a society
    /// </summary>
    /// <param name="societyId">Society ID to generate statement for</param>
    /// <param name="fromDate">Statement start date</param>
    /// <param name="toDate">Statement end date</param>
    /// <returns>Cash flow statement</returns>
    [HttpGet("{societyId}/cash-flow-statement")]
    [RequireSocietyAccess("Admin", "Manager", "Accountant")]
    public async Task<ActionResult<CashFlowStatementDto>> GenerateCashFlowStatement(
        Guid societyId, 
        [FromQuery] DateTime fromDate, 
        [FromQuery] DateTime toDate)
    {
        try
        {
            if (fromDate >= toDate)
            {
                return BadRequest(new { Message = "From date must be before to date" });
            }

            _logger.LogInformation("Generating cash flow statement for society: {SocietyId} from {FromDate} to {ToDate}", 
                societyId, fromDate, toDate);

            var societyScope = GetSocietyScope();
            var result = await _societyLedgerService.GenerateCashFlowStatementAsync(societyId, fromDate, toDate, societyScope);

            if (result.SocietyId == Guid.Empty)
            {
                return NotFound(new { Message = "Society not found or access denied" });
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating cash flow statement for society: {SocietyId}", societyId);
            return StatusCode(500, new { Message = "An error occurred while generating the cash flow statement" });
        }
    }

    /// <summary>
    /// Get society ledger statistics and key metrics
    /// </summary>
    /// <param name="societyId">Society ID to get statistics for</param>
    /// <returns>Society ledger statistics</returns>
    [HttpGet("{societyId}/statistics")]
    [RequireSocietyAccess("Admin", "Manager", "Accountant", "Viewer")]
    public async Task<ActionResult<SocietyLedgerStatsDto>> GetSocietyLedgerStats(Guid societyId)
    {
        try
        {
            _logger.LogInformation("Getting society ledger statistics for society: {SocietyId}", societyId);

            var societyScope = GetSocietyScope();
            var result = await _societyLedgerService.GetSocietyLedgerStatsAsync(societyId, societyScope);

            if (result.SocietyId == Guid.Empty)
            {
                return NotFound(new { Message = "Society not found or access denied" });
            }

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting society ledger statistics for society: {SocietyId}", societyId);
            return StatusCode(500, new { Message = "An error occurred while retrieving ledger statistics" });
        }
    }

    #endregion

    #region Collection and Outstanding Analysis

    /// <summary>
    /// Get collection efficiency trends over time
    /// </summary>
    /// <param name="societyId">Society ID to get trends for</param>
    /// <param name="months">Number of months to analyze (default: 12)</param>
    /// <returns>Collection efficiency trends</returns>
    [HttpGet("{societyId}/collection-efficiency")]
    [RequireSocietyAccess("Admin", "Manager", "Accountant", "Viewer")]
    public async Task<ActionResult<List<CollectionEfficiencyDto>>> GetCollectionEfficiencyTrends(
        Guid societyId, 
        [FromQuery] int months = 12)
    {
        try
        {
            if (months < 1 || months > 36)
            {
                return BadRequest(new { Message = "Months must be between 1 and 36" });
            }

            _logger.LogInformation("Getting collection efficiency trends for society: {SocietyId} for {Months} months", 
                societyId, months);

            var societyScope = GetSocietyScope();
            var result = await _societyLedgerService.GetCollectionEfficiencyTrendsAsync(societyId, months, societyScope);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting collection efficiency trends for society: {SocietyId}", societyId);
            return StatusCode(500, new { Message = "An error occurred while retrieving collection efficiency trends" });
        }
    }

    /// <summary>
    /// Get top units with highest outstanding amounts
    /// </summary>
    /// <param name="societyId">Society ID to analyze</param>
    /// <param name="count">Number of top units to return (default: 10)</param>
    /// <returns>Top outstanding units</returns>
    [HttpGet("{societyId}/top-outstanding")]
    [RequireSocietyAccess("Admin", "Manager", "Accountant")]
    public async Task<ActionResult<List<UnitFinancialSummaryDto>>> GetTopOutstandingUnits(
        Guid societyId, 
        [FromQuery] int count = 10)
    {
        try
        {
            if (count < 1 || count > 100)
            {
                return BadRequest(new { Message = "Count must be between 1 and 100" });
            }

            _logger.LogInformation("Getting top {Count} outstanding units for society: {SocietyId}", count, societyId);

            var societyScope = GetSocietyScope();
            var result = await _societyLedgerService.GetTopOutstandingUnitsAsync(societyId, count, societyScope);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting top outstanding units for society: {SocietyId}", societyId);
            return StatusCode(500, new { Message = "An error occurred while retrieving top outstanding units" });
        }
    }

    /// <summary>
    /// Get top units with highest payment amounts
    /// </summary>
    /// <param name="societyId">Society ID to analyze</param>
    /// <param name="count">Number of top units to return (default: 10)</param>
    /// <returns>Top paying units</returns>
    [HttpGet("{societyId}/top-paying")]
    [RequireSocietyAccess("Admin", "Manager", "Accountant")]
    public async Task<ActionResult<List<UnitFinancialSummaryDto>>> GetTopPayingUnits(
        Guid societyId, 
        [FromQuery] int count = 10)
    {
        try
        {
            if (count < 1 || count > 100)
            {
                return BadRequest(new { Message = "Count must be between 1 and 100" });
            }

            _logger.LogInformation("Getting top {Count} paying units for society: {SocietyId}", count, societyId);

            var societyScope = GetSocietyScope();
            var result = await _societyLedgerService.GetTopPayingUnitsAsync(societyId, count, societyScope);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting top paying units for society: {SocietyId}", societyId);
            return StatusCode(500, new { Message = "An error occurred while retrieving top paying units" });
        }
    }

    /// <summary>
    /// Get high-risk units based on outstanding amounts and payment history
    /// </summary>
    /// <param name="societyId">Society ID to analyze</param>
    /// <returns>High-risk units</returns>
    [HttpGet("{societyId}/high-risk-units")]
    [RequireSocietyAccess("Admin", "Manager", "Accountant")]
    public async Task<ActionResult<List<UnitFinancialSummaryDto>>> GetHighRiskUnits(Guid societyId)
    {
        try
        {
            _logger.LogInformation("Getting high-risk units for society: {SocietyId}", societyId);

            var societyScope = GetSocietyScope();
            var result = await _societyLedgerService.GetHighRiskUnitsAsync(societyId, societyScope);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting high-risk units for society: {SocietyId}", societyId);
            return StatusCode(500, new { Message = "An error occurred while retrieving high-risk units" });
        }
    }

    /// <summary>
    /// Calculate overall collection risk score for the society
    /// </summary>
    /// <param name="societyId">Society ID to calculate risk score for</param>
    /// <returns>Collection risk score</returns>
    [HttpGet("{societyId}/collection-risk-score")]
    [RequireSocietyAccess("Admin", "Manager", "Accountant")]
    public async Task<ActionResult<decimal>> CalculateCollectionRiskScore(Guid societyId)
    {
        try
        {
            _logger.LogInformation("Calculating collection risk score for society: {SocietyId}", societyId);

            var societyScope = GetSocietyScope();
            var result = await _societyLedgerService.CalculateCollectionRiskScoreAsync(societyId, societyScope);

            return Ok(new { 
                SocietyId = societyId, 
                RiskScore = result,
                RiskLevel = GetRiskLevel(result),
                CalculatedAt = DateTime.UtcNow
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calculating collection risk score for society: {SocietyId}", societyId);
            return StatusCode(500, new { Message = "An error occurred while calculating risk score" });
        }
    }

    #endregion

    #region Building and Wing Analysis

    /// <summary>
    /// Get building-wise financial summary
    /// </summary>
    /// <param name="societyId">Society ID to analyze</param>
    /// <param name="fromDate">Analysis start date (optional)</param>
    /// <param name="toDate">Analysis end date (optional)</param>
    /// <returns>Building-wise financial breakdown</returns>
    [HttpGet("{societyId}/building-summary")]
    [RequireSocietyAccess("Admin", "Manager", "Accountant")]
    public async Task<ActionResult<List<BuildingFinancialSummaryDto>>> GetBuildingWiseFinancialSummary(
        Guid societyId,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null)
    {
        try
        {
            if (fromDate.HasValue && toDate.HasValue && fromDate >= toDate)
            {
                return BadRequest(new { Message = "From date must be before to date" });
            }

            _logger.LogInformation("Getting building-wise financial summary for society: {SocietyId}", societyId);

            var societyScope = GetSocietyScope();
            var result = await _societyLedgerService.GetBuildingWiseFinancialSummaryAsync(
                societyId, fromDate, toDate, societyScope);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting building-wise financial summary for society: {SocietyId}", societyId);
            return StatusCode(500, new { Message = "An error occurred while retrieving building financial summary" });
        }
    }

    #endregion

    #region Trends and Projections

    /// <summary>
    /// Get monthly financial trends for the society
    /// </summary>
    /// <param name="societyId">Society ID to analyze</param>
    /// <param name="months">Number of months to analyze (default: 12)</param>
    /// <returns>Monthly financial trends</returns>
    [HttpGet("{societyId}/monthly-trends")]
    [RequireSocietyAccess("Admin", "Manager", "Accountant", "Viewer")]
    public async Task<ActionResult<List<MonthlyTrendDto>>> GetMonthlyFinancialTrends(
        Guid societyId, 
        [FromQuery] int months = 12)
    {
        try
        {
            if (months < 1 || months > 36)
            {
                return BadRequest(new { Message = "Months must be between 1 and 36" });
            }

            _logger.LogInformation("Getting monthly financial trends for society: {SocietyId} for {Months} months", 
                societyId, months);

            var societyScope = GetSocietyScope();
            var result = await _societyLedgerService.GetMonthlyFinancialTrendsAsync(societyId, months, societyScope);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting monthly financial trends for society: {SocietyId}", societyId);
            return StatusCode(500, new { Message = "An error occurred while retrieving financial trends" });
        }
    }

    /// <summary>
    /// Project next month's collection based on historical data
    /// </summary>
    /// <param name="societyId">Society ID to project for</param>
    /// <returns>Projected monthly collection amount</returns>
    [HttpGet("{societyId}/collection-projection")]
    [RequireSocietyAccess("Admin", "Manager", "Accountant")]
    public async Task<ActionResult<decimal>> ProjectMonthlyCollection(Guid societyId)
    {
        try
        {
            _logger.LogInformation("Projecting monthly collection for society: {SocietyId}", societyId);

            var societyScope = GetSocietyScope();
            var result = await _societyLedgerService.ProjectMonthlyCollectionAsync(societyId, societyScope);

            return Ok(new {
                SocietyId = societyId,
                ProjectedCollection = result,
                ProjectionDate = DateTime.UtcNow,
                ForMonth = DateTime.UtcNow.AddMonths(1).ToString("MMM yyyy")
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error projecting monthly collection for society: {SocietyId}", societyId);
            return StatusCode(500, new { Message = "An error occurred while projecting collection" });
        }
    }

    #endregion

    #region Export and Download

    /// <summary>
    /// Export society financial report to Excel
    /// </summary>
    /// <param name="societyId">Society ID to export</param>
    /// <param name="fromDate">Report start date</param>
    /// <param name="toDate">Report end date</param>
    /// <returns>Excel file download</returns>
    [HttpGet("{societyId}/export/financial-report")]
    [RequireSocietyAccess("Admin", "Manager", "Accountant")]
    public async Task<ActionResult> ExportFinancialReport(
        Guid societyId, 
        [FromQuery] DateTime fromDate, 
        [FromQuery] DateTime toDate)
    {
        try
        {
            if (fromDate >= toDate)
            {
                return BadRequest(new { Message = "From date must be before to date" });
            }

            _logger.LogInformation("Exporting financial report for society: {SocietyId}", societyId);

            var societyScope = GetSocietyScope();
            var report = await _societyLedgerService.GenerateFinancialReportAsync(societyId, fromDate, toDate, societyScope);

            if (report.SocietyId == Guid.Empty)
            {
                return NotFound(new { Message = "Society not found or access denied" });
            }

            // TODO: Implement Excel export functionality
            // For now, return the JSON data with appropriate headers
            var fileName = $"{report.SocietyName}_Financial_Report_{fromDate:yyyyMMdd}_{toDate:yyyyMMdd}.json";
            return File(System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(report), 
                "application/json", fileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting financial report for society: {SocietyId}", societyId);
            return StatusCode(500, new { Message = "An error occurred while exporting the report" });
        }
    }

    /// <summary>
    /// Export ledger summary to CSV
    /// </summary>
    /// <param name="societyId">Society ID to export</param>
    /// <param name="searchDto">Search and filtering parameters</param>
    /// <returns>CSV file download</returns>
    [HttpPost("{societyId}/export/ledger-summary")]
    [RequireSocietyAccess("Admin", "Manager", "Accountant")]
    public async Task<ActionResult> ExportLedgerSummary(
        Guid societyId, 
        [FromBody] SocietyLedgerSearchDto searchDto)
    {
        try
        {
            _logger.LogInformation("Exporting ledger summary for society: {SocietyId}", societyId);

            // Set high page size to get all data for export
            searchDto.PageSize = 10000;
            searchDto.Page = 1;

            var societyScope = GetSocietyScope();
            var result = await _societyLedgerService.GetSocietyLedgerSummaryAsync(societyId, searchDto, societyScope);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            // TODO: Implement CSV export functionality
            // For now, return the JSON data with appropriate headers
            var fileName = $"Society_{societyId}_Ledger_Summary_{DateTime.UtcNow:yyyyMMddHHmmss}.json";
            return File(System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(result), 
                "application/json", fileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting ledger summary for society: {SocietyId}", societyId);
            return StatusCode(500, new { Message = "An error occurred while exporting the data" });
        }
    }

    #endregion

    #region Helper Methods

    /// <summary>
    /// Get society scope for authorization (from JWT claims or context)
    /// </summary>
    /// <returns>Society ID that the current user has access to</returns>
    private Guid? GetSocietyScope()
    {
        // This should extract society ID from JWT claims or user context
        // Implementation depends on your authentication setup
        var societyIdClaim = User.FindFirst("SocietyId")?.Value;
        if (Guid.TryParse(societyIdClaim, out var societyId))
        {
            return societyId;
        }
        return null;
    }

    /// <summary>
    /// Determine risk level based on risk score
    /// </summary>
    /// <param name="riskScore">Numeric risk score</param>
    /// <returns>Risk level description</returns>
    private string GetRiskLevel(decimal riskScore)
    {
        return riskScore switch
        {
            >= 80 => "Very High",
            >= 60 => "High",
            >= 40 => "Medium",
            >= 20 => "Low",
            _ => "Very Low"
        };
    }

    #endregion
}