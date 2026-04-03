using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Society_Management.Models.DTOs.FinancialReport;
using Society_Management.Services;

namespace Society_Management.Controllers;

[ApiController]
[Route("api/societies/{societyId}/financial-reports")]
[Authorize]
public class FinancialReportController : ControllerBase
{
    private readonly IIncomeExpenseReportService _reportService;
    private readonly ILogger<FinancialReportController> _logger;

    public FinancialReportController(
        IIncomeExpenseReportService reportService,
        ILogger<FinancialReportController> logger)
    {
        _reportService = reportService;
        _logger = logger;
    }

    /// <summary>
    /// Get Income vs Expense (P&L) Report
    /// </summary>
    /// <param name="societyId">Society ID</param>
    /// <param name="query">Report query parameters</param>
    /// <returns>Complete P&L report with income, expenses, cash flow, and comparison</returns>
    [HttpGet("income-expense")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(IncomeExpenseReportResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetIncomeExpenseReport(
        [FromRoute] Guid societyId,
        [FromQuery] IncomeExpenseReportQueryDto query)
    {
        if (query.FromDate > query.ToDate)
        {
            return BadRequest(new IncomeExpenseReportResponseDto
            {
                Success = false,
                Message = "FromDate cannot be later than ToDate"
            });
        }

        var result = await _reportService.GetIncomeExpenseReportAsync(societyId, query);

        if (!result.Success)
        {
            if (result.Message.Contains("not found"))
                return NotFound(result);
            return BadRequest(result);
        }

        return Ok(result);
    }

    /// <summary>
    /// Get P&L Summary only
    /// </summary>
    [HttpGet("income-expense/summary")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPLSummary(
        [FromRoute] Guid societyId,
        [FromQuery] DateTime fromDate,
        [FromQuery] DateTime toDate)
    {
        var query = new IncomeExpenseReportQueryDto
        {
            FromDate = fromDate,
            ToDate = toDate,
            IncludeIncomeBreakdown = false,
            IncludeExpenseBreakdown = false,
            IncludeCashFlow = false,
            IncludeComparison = true,
            IncludeBuildingBreakdown = false
        };

        var result = await _reportService.GetIncomeExpenseReportAsync(societyId, query);

        if (result.Success && result.Report != null)
        {
            return Ok(new
            {
                Success = true,
                Message = "P&L summary retrieved successfully",
                SocietyId = societyId,
                Period = result.Report.ReportPeriod,
                Summary = result.Report.Summary,
                Comparison = result.Report.Comparison,
                Ratios = result.Report.Ratios,
                Alerts = result.Report.Alerts
            });
        }

        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>
    /// Get income breakdown
    /// </summary>
    [HttpGet("income-breakdown")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetIncomeBreakdown(
        [FromRoute] Guid societyId,
        [FromQuery] DateTime fromDate,
        [FromQuery] DateTime toDate,
        [FromQuery] Guid? buildingId = null)
    {
        var query = new IncomeExpenseReportQueryDto
        {
            FromDate = fromDate,
            ToDate = toDate,
            BuildingId = buildingId,
            IncludeIncomeBreakdown = true,
            IncludeExpenseBreakdown = false,
            IncludeCashFlow = false,
            IncludeComparison = false,
            IncludeBuildingBreakdown = buildingId == null
        };

        var result = await _reportService.GetIncomeExpenseReportAsync(societyId, query);

        if (result.Success && result.Report != null)
        {
            return Ok(new
            {
                Success = true,
                Message = "Income breakdown retrieved successfully",
                SocietyId = societyId,
                Period = result.Report.ReportPeriod,
                TotalIncome = result.Report.Summary.TotalIncome,
                IncomeBreakdown = result.Report.IncomeBreakdown,
                BuildingBreakdown = result.Report.BuildingBreakdown
            });
        }

        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>
    /// Get expense breakdown
    /// </summary>
    [HttpGet("expense-breakdown")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetExpenseBreakdown(
        [FromRoute] Guid societyId,
        [FromQuery] DateTime fromDate,
        [FromQuery] DateTime toDate,
        [FromQuery] Guid? categoryId = null,
        [FromQuery] Guid? vendorId = null)
    {
        var query = new IncomeExpenseReportQueryDto
        {
            FromDate = fromDate,
            ToDate = toDate,
            ExpenseCategoryId = categoryId,
            VendorId = vendorId,
            IncludeIncomeBreakdown = false,
            IncludeExpenseBreakdown = true,
            IncludeCashFlow = false,
            IncludeComparison = false
        };

        var result = await _reportService.GetIncomeExpenseReportAsync(societyId, query);

        if (result.Success && result.Report != null)
        {
            return Ok(new
            {
                Success = true,
                Message = "Expense breakdown retrieved successfully",
                SocietyId = societyId,
                Period = result.Report.ReportPeriod,
                TotalExpenses = result.Report.Summary.TotalExpenses,
                PaidExpenses = result.Report.Summary.PaidExpenses,
                PendingExpenses = result.Report.Summary.PendingExpenses,
                ExpenseBreakdown = result.Report.ExpenseBreakdown
            });
        }

        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>
    /// Get cash flow analysis
    /// </summary>
    [HttpGet("cash-flow")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCashFlow(
        [FromRoute] Guid societyId,
        [FromQuery] DateTime fromDate,
        [FromQuery] DateTime toDate,
        [FromQuery] string groupBy = "Monthly")
    {
        var query = new IncomeExpenseReportQueryDto
        {
            FromDate = fromDate,
            ToDate = toDate,
            GroupBy = groupBy,
            IncludeIncomeBreakdown = false,
            IncludeExpenseBreakdown = false,
            IncludeCashFlow = true,
            IncludeComparison = false
        };

        var result = await _reportService.GetIncomeExpenseReportAsync(societyId, query);

        if (result.Success && result.Report != null)
        {
            return Ok(new
            {
                Success = true,
                Message = "Cash flow analysis retrieved successfully",
                SocietyId = societyId,
                Period = result.Report.ReportPeriod,
                CashFlow = result.Report.CashFlow
            });
        }

        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>
    /// Get period-wise financial data
    /// </summary>
    [HttpGet("period-data")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPeriodData(
        [FromRoute] Guid societyId,
        [FromQuery] DateTime fromDate,
        [FromQuery] DateTime toDate,
        [FromQuery] string groupBy = "Monthly")
    {
        var query = new IncomeExpenseReportQueryDto
        {
            FromDate = fromDate,
            ToDate = toDate,
            GroupBy = groupBy,
            IncludeIncomeBreakdown = false,
            IncludeExpenseBreakdown = false,
            IncludeCashFlow = false,
            IncludeComparison = false
        };

        var result = await _reportService.GetIncomeExpenseReportAsync(societyId, query);

        if (result.Success && result.Report != null)
        {
            return Ok(new
            {
                Success = true,
                Message = "Period data retrieved successfully",
                SocietyId = societyId,
                FromDate = fromDate,
                ToDate = toDate,
                GroupBy = groupBy,
                Periods = result.Report.PeriodData
            });
        }

        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>
    /// Get period comparison
    /// </summary>
    [HttpGet("comparison")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPeriodComparison(
        [FromRoute] Guid societyId,
        [FromQuery] DateTime fromDate,
        [FromQuery] DateTime toDate)
    {
        var query = new IncomeExpenseReportQueryDto
        {
            FromDate = fromDate,
            ToDate = toDate,
            IncludeIncomeBreakdown = false,
            IncludeExpenseBreakdown = false,
            IncludeCashFlow = false,
            IncludeComparison = true
        };

        var result = await _reportService.GetIncomeExpenseReportAsync(societyId, query);

        if (result.Success && result.Report != null)
        {
            return Ok(new
            {
                Success = true,
                Message = "Period comparison retrieved successfully",
                SocietyId = societyId,
                Comparison = result.Report.Comparison
            });
        }

        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>
    /// Get detailed income transactions
    /// </summary>
    [HttpGet("income-details")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(IncomeDetailsResponseDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetIncomeDetails(
        [FromRoute] Guid societyId,
        [FromQuery] IncomeDetailsQueryDto query)
    {
        if (query.FromDate > query.ToDate)
        {
            return BadRequest(new IncomeDetailsResponseDto
            {
                Success = false,
                Message = "FromDate cannot be later than ToDate"
            });
        }

        var result = await _reportService.GetIncomeDetailsAsync(societyId, query);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>
    /// Get detailed expense transactions
    /// </summary>
    [HttpGet("expense-details")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(ExpenseDetailsResponseDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetExpenseDetails(
        [FromRoute] Guid societyId,
        [FromQuery] ExpenseDetailsQueryDto query)
    {
        if (query.FromDate > query.ToDate)
        {
            return BadRequest(new ExpenseDetailsResponseDto
            {
                Success = false,
                Message = "FromDate cannot be later than ToDate"
            });
        }

        var result = await _reportService.GetExpenseDetailsAsync(societyId, query);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>
    /// Get financial ratios
    /// </summary>
    [HttpGet("ratios")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetFinancialRatios(
        [FromRoute] Guid societyId,
        [FromQuery] DateTime fromDate,
        [FromQuery] DateTime toDate)
    {
        var query = new IncomeExpenseReportQueryDto
        {
            FromDate = fromDate,
            ToDate = toDate,
            IncludeIncomeBreakdown = false,
            IncludeExpenseBreakdown = false,
            IncludeCashFlow = false,
            IncludeComparison = false
        };

        var result = await _reportService.GetIncomeExpenseReportAsync(societyId, query);

        if (result.Success && result.Report != null)
        {
            return Ok(new
            {
                Success = true,
                Message = "Financial ratios retrieved successfully",
                SocietyId = societyId,
                Period = result.Report.ReportPeriod,
                Ratios = result.Report.Ratios,
                Summary = new
                {
                    result.Report.Summary.TotalIncome,
                    result.Report.Summary.TotalExpenses,
                    result.Report.Summary.NetIncome,
                    result.Report.Summary.OperatingMargin
                }
            });
        }

        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>
    /// Get financial alerts
    /// </summary>
    [HttpGet("alerts")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetFinancialAlerts(
        [FromRoute] Guid societyId,
        [FromQuery] DateTime? fromDate = null,
        [FromQuery] DateTime? toDate = null)
    {
        var query = new IncomeExpenseReportQueryDto
        {
            FromDate = fromDate ?? DateTime.UtcNow.AddMonths(-1),
            ToDate = toDate ?? DateTime.UtcNow,
            IncludeIncomeBreakdown = false,
            IncludeExpenseBreakdown = false,
            IncludeCashFlow = false,
            IncludeComparison = true
        };

        var result = await _reportService.GetIncomeExpenseReportAsync(societyId, query);

        if (result.Success && result.Report != null)
        {
            return Ok(new
            {
                Success = true,
                Message = "Financial alerts retrieved successfully",
                SocietyId = societyId,
                Period = result.Report.ReportPeriod,
                TotalAlerts = result.Report.Alerts.Count,
                CriticalCount = result.Report.Alerts.Count(a => a.AlertType == "Critical"),
                WarningCount = result.Report.Alerts.Count(a => a.AlertType == "Warning"),
                InfoCount = result.Report.Alerts.Count(a => a.AlertType == "Info"),
                Alerts = result.Report.Alerts
            });
        }

        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>
    /// Export financial report
    /// </summary>
    [HttpPost("export")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(FinancialReportExportResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ExportReport(
        [FromRoute] Guid societyId,
        [FromBody] FinancialReportExportRequestDto request)
    {
        if (request.FromDate > request.ToDate)
        {
            return BadRequest(new FinancialReportExportResponseDto
            {
                Success = false,
                Message = "FromDate cannot be later than ToDate"
            });
        }

        var validFormats = new[] { "xlsx", "pdf", "csv" };
        if (!validFormats.Contains(request.Format.ToLower()))
        {
            return BadRequest(new FinancialReportExportResponseDto
            {
                Success = false,
                Message = "Invalid format. Supported formats: xlsx, pdf, csv"
            });
        }

        var result = await _reportService.ExportReportAsync(societyId, request);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>
    /// Download financial report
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
        [FromQuery] string groupBy = "Monthly",
        [FromQuery] bool includeSummary = true,
        [FromQuery] bool includeIncomeDetails = true,
        [FromQuery] bool includeExpenseDetails = true,
        [FromQuery] bool includeCashFlow = true)
    {
        if (fromDate > toDate)
        {
            return BadRequest("FromDate cannot be later than ToDate");
        }

        var request = new FinancialReportExportRequestDto
        {
            FromDate = fromDate,
            ToDate = toDate,
            GroupBy = groupBy,
            Format = format,
            IncludeSummary = includeSummary,
            IncludeIncomeDetails = includeIncomeDetails,
            IncludeExpenseDetails = includeExpenseDetails,
            IncludeCashFlow = includeCashFlow
        };

        var result = await _reportService.DownloadReportAsync(societyId, request);

        if (result == null)
        {
            return BadRequest("Failed to generate report");
        }

        return File(result.Content, result.ContentType, result.FileName);
    }

    /// <summary>
    /// Get yearly financial trends
    /// </summary>
    [HttpGet("yearly-trends")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetYearlyTrends(
        [FromRoute] Guid societyId,
        [FromQuery] int? year = null)
    {
        var targetYear = year ?? DateTime.UtcNow.Year;
        var query = new IncomeExpenseReportQueryDto
        {
            FromDate = new DateTime(targetYear, 1, 1),
            ToDate = new DateTime(targetYear, 12, 31),
            GroupBy = "Monthly",
            IncludeIncomeBreakdown = true,
            IncludeExpenseBreakdown = true,
            IncludeCashFlow = true,
            IncludeComparison = false
        };

        var result = await _reportService.GetIncomeExpenseReportAsync(societyId, query);

        if (result.Success && result.Report != null)
        {
            return Ok(new
            {
                Success = true,
                Message = "Yearly trends retrieved successfully",
                SocietyId = societyId,
                Year = targetYear,
                Summary = result.Report.Summary,
                MonthlyData = result.Report.PeriodData,
                IncomeTrends = result.Report.IncomeBreakdown.MonthlyTrend,
                ExpenseTrends = result.Report.ExpenseBreakdown.MonthlyTrend,
                CashFlow = result.Report.CashFlow.PeriodWise
            });
        }

        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>
    /// Get quarterly comparison
    /// </summary>
    [HttpGet("quarterly")]
    [Authorize(Policy = "SocietyAdmin")]
    [ProducesResponseType(typeof(object), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetQuarterlyReport(
        [FromRoute] Guid societyId,
        [FromQuery] int? year = null)
    {
        var targetYear = year ?? DateTime.UtcNow.Year;
        var query = new IncomeExpenseReportQueryDto
        {
            FromDate = new DateTime(targetYear, 1, 1),
            ToDate = new DateTime(targetYear, 12, 31),
            GroupBy = "Quarterly",
            IncludeIncomeBreakdown = false,
            IncludeExpenseBreakdown = false,
            IncludeCashFlow = true,
            IncludeComparison = false
        };

        var result = await _reportService.GetIncomeExpenseReportAsync(societyId, query);

        if (result.Success && result.Report != null)
        {
            return Ok(new
            {
                Success = true,
                Message = "Quarterly report retrieved successfully",
                SocietyId = societyId,
                Year = targetYear,
                Summary = result.Report.Summary,
                Quarters = result.Report.PeriodData,
                CashFlow = result.Report.CashFlow.PeriodWise
            });
        }

        return result.Success ? Ok(result) : BadRequest(result);
    }
}
