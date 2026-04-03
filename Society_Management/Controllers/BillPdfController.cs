using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Society_Management.Services;
using Society_Management.Models.DTOs.Billing;

namespace Society_Management.Controllers;

[ApiController]
[Route("api/bills")]
[Authorize]
public class BillPdfController : ControllerBase
{
    private readonly IBillPdfService _billPdfService;
    private readonly ILogger<BillPdfController> _logger;

    public BillPdfController(IBillPdfService billPdfService, ILogger<BillPdfController> logger)
    {
        _billPdfService = billPdfService;
        _logger = logger;
    }

    /// <summary>
    /// Generate PDF for a specific bill
    /// </summary>
    /// <param name="billId">Bill ID to generate PDF for</param>
    /// <param name="request">PDF generation options</param>
    /// <returns>PDF generation result with download URL</returns>
    [HttpPost("{billId:guid}/pdf")]
    [Authorize(Policy = "SocietyScope")]
    public async Task<IActionResult> GenerateBillPdf(Guid billId, [FromBody] BillPdfRequestDto? request = null)
    {
        try
        {
            request ??= new BillPdfRequestDto { BillId = billId };
            
            var result = await _billPdfService.GenerateBillPdfAsync(
                billId, 
                request.RegenerateIfExists, 
                request.CustomTemplate);

            if (!result.Success)
            {
                return BadRequest(result);
            }

            _logger.LogInformation("Generated PDF for bill {BillId} by user: {UserId}",
                billId, HttpContext.Items["UserId"]);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating PDF for bill: {BillId}", billId);
            return StatusCode(500, new { message = "Internal server error occurred while generating PDF" });
        }
    }

    /// <summary>
    /// Generate PDFs for multiple bills
    /// </summary>
    /// <param name="request">Bulk PDF generation request</param>
    /// <returns>Bulk PDF generation results</returns>
    [HttpPost("bulk/pdf")]
    [Authorize(Policy = "SocietyScope")]
    public async Task<IActionResult> GenerateBulkBillPdfs([FromBody] BulkBillPdfRequestDto request)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var result = await _billPdfService.GenerateBulkBillPdfsAsync(
                request.BillIds,
                request.RegenerateIfExists,
                request.GenerateZipFile,
                request.CustomTemplate);

            _logger.LogInformation("Generated bulk PDFs for {Count} bills by user: {UserId}",
                request.BillIds.Count, HttpContext.Items["UserId"]);

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating bulk PDFs for bills");
            return StatusCode(500, new { message = "Internal server error occurred while generating bulk PDFs" });
        }
    }

    /// <summary>
    /// Download PDF for a specific bill
    /// </summary>
    /// <param name="billId">Bill ID to download PDF for</param>
    /// <returns>PDF file stream</returns>
    [HttpGet("{billId:guid}/pdf/download")]
    [Authorize(Policy = "SocietyScope")]
    public async Task<IActionResult> DownloadBillPdf(Guid billId)
    {
        try
        {
            var pdfStream = await _billPdfService.GetBillPdfStreamAsync(billId);
            
            if (pdfStream == null)
            {
                return NotFound(new { message = "Bill PDF not found" });
            }

            _logger.LogInformation("Downloaded PDF for bill {BillId} by user: {UserId}",
                billId, HttpContext.Items["UserId"]);

            return File(pdfStream, "application/pdf", $"Bill_{billId}.pdf");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error downloading PDF for bill: {BillId}", billId);
            return StatusCode(500, new { message = "Internal server error occurred while downloading PDF" });
        }
    }

    /// <summary>
    /// Get PDF URL for a specific bill
    /// </summary>
    /// <param name="billId">Bill ID to get PDF URL for</param>
    /// <returns>PDF URL</returns>
    [HttpGet("{billId:guid}/pdf/url")]
    [Authorize(Policy = "SocietyScope")]
    public async Task<IActionResult> GetBillPdfUrl(Guid billId)
    {
        try
        {
            var pdfUrl = await _billPdfService.GetBillPdfUrlAsync(billId);
            
            if (string.IsNullOrEmpty(pdfUrl))
            {
                return NotFound(new { message = "Bill PDF not found" });
            }

            return Ok(new
            {
                success = true,
                message = "PDF URL retrieved successfully",
                pdfUrl,
                billId
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting PDF URL for bill: {BillId}", billId);
            return StatusCode(500, new { message = "Internal server error occurred while getting PDF URL" });
        }
    }

    /// <summary>
    /// Delete PDF for a specific bill
    /// </summary>
    /// <param name="billId">Bill ID to delete PDF for</param>
    /// <returns>Delete confirmation</returns>
    [HttpDelete("{billId:guid}/pdf")]
    [Authorize(Policy = "ManagementOperations")]
    public async Task<IActionResult> DeleteBillPdf(Guid billId)
    {
        try
        {
            var success = await _billPdfService.DeleteBillPdfAsync(billId);
            
            if (!success)
            {
                return BadRequest(new { message = "Failed to delete PDF" });
            }

            _logger.LogInformation("Deleted PDF for bill {BillId} by user: {UserId}",
                billId, HttpContext.Items["UserId"]);

            return Ok(new
            {
                success = true,
                message = "PDF deleted successfully"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting PDF for bill: {BillId}", billId);
            return StatusCode(500, new { message = "Internal server error occurred while deleting PDF" });
        }
    }

    /// <summary>
    /// Get available PDF templates
    /// </summary>
    /// <returns>List of available PDF templates</returns>
    [HttpGet("pdf/templates")]
    [Authorize(Policy = "SocietyScope")]
    public async Task<IActionResult> GetPdfTemplates()
    {
        try
        {
            var templates = await _billPdfService.GetAvailableTemplatesAsync();

            return Ok(new
            {
                success = true,
                message = "PDF templates retrieved successfully",
                templates
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting PDF templates");
            return StatusCode(500, new { message = "Internal server error occurred while retrieving PDF templates" });
        }
    }

    /// <summary>
    /// Get PDF template configuration
    /// </summary>
    /// <param name="templateName">Template name to get configuration for</param>
    /// <returns>Template configuration details</returns>
    [HttpGet("pdf/templates/{templateName}/config")]
    [Authorize(Policy = "SocietyScope")]
    public async Task<IActionResult> GetTemplateConfig(string templateName)
    {
        try
        {
            var config = await _billPdfService.GetTemplateConfigAsync(templateName);

            return Ok(new
            {
                success = true,
                message = "Template configuration retrieved successfully",
                config
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting template configuration for: {TemplateName}", templateName);
            return StatusCode(500, new { message = "Internal server error occurred while retrieving template configuration" });
        }
    }

    /// <summary>
    /// Get PDF generation statistics
    /// </summary>
    /// <param name="societyId">Society ID to get statistics for (optional if user is society-scoped)</param>
    /// <returns>PDF generation statistics</returns>
    [HttpGet("pdf/statistics")]
    [Authorize(Policy = "ManagementOperations")]
    public async Task<IActionResult> GetPdfStatistics([FromQuery] Guid? societyId = null)
    {
        try
        {
            var societyScope = HttpContext.Items["SocietyId"] as Guid?;
            var stats = await _billPdfService.GetPdfGenerationStatsAsync(societyId ?? societyScope);

            return Ok(new
            {
                success = true,
                message = "PDF generation statistics retrieved successfully",
                statistics = stats
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting PDF generation statistics");
            return StatusCode(500, new { message = "Internal server error occurred while retrieving PDF statistics" });
        }
    }

    /// <summary>
    /// Prepare bill data for PDF generation (preview)
    /// </summary>
    /// <param name="billId">Bill ID to prepare data for</param>
    /// <returns>Bill data formatted for PDF generation</returns>
    [HttpGet("{billId:guid}/pdf/preview-data")]
    [Authorize(Policy = "SocietyScope")]
    public async Task<IActionResult> GetBillPdfPreviewData(Guid billId)
    {
        try
        {
            var billData = await _billPdfService.PrepareBillDataAsync(billId);

            return Ok(new
            {
                success = true,
                message = "Bill PDF data prepared successfully",
                data = billData
            });
        }
        catch (ArgumentException)
        {
            return NotFound(new { message = "Bill not found" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error preparing bill PDF data for: {BillId}", billId);
            return StatusCode(500, new { message = "Internal server error occurred while preparing bill data" });
        }
    }

    /// <summary>
    /// Regenerate all PDFs for a society
    /// </summary>
    /// <param name="societyId">Society ID to regenerate PDFs for</param>
    /// <returns>Regeneration result</returns>
    [HttpPost("society/{societyId:guid}/pdf/regenerate")]
    [Authorize(Policy = "ManagementOperations")]
    public async Task<IActionResult> RegenerateSocietyPdfs(Guid societyId)
    {
        try
        {
            // Validate society access if user is society-scoped
            var societyScope = HttpContext.Items["SocietyId"] as Guid?;
            if (societyScope.HasValue && societyScope.Value != societyId)
            {
                return Forbid("Access denied to this society's bills");
            }

            var success = await _billPdfService.RegeneratePdfsForSocietyAsync(societyId);

            if (!success)
            {
                return BadRequest(new { message = "Failed to regenerate PDFs" });
            }

            _logger.LogInformation("Regenerated PDFs for society {SocietyId} by user: {UserId}",
                societyId, HttpContext.Items["UserId"]);

            return Ok(new
            {
                success = true,
                message = "PDF regeneration initiated successfully"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error regenerating PDFs for society: {SocietyId}", societyId);
            return StatusCode(500, new { message = "Internal server error occurred while regenerating PDFs" });
        }
    }

    /// <summary>
    /// Process pending PDF generation requests
    /// </summary>
    /// <returns>Processing result</returns>
    [HttpPost("pdf/process-pending")]
    [Authorize(Policy = "SuperAdminOnly")]
    public async Task<IActionResult> ProcessPendingPdfGeneration()
    {
        try
        {
            await _billPdfService.ProcessPendingPdfGenerationAsync();

            _logger.LogInformation("Processed pending PDF generation requests by user: {UserId}",
                HttpContext.Items["UserId"]);

            return Ok(new
            {
                success = true,
                message = "Pending PDF generation processed successfully"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing pending PDF generation");
            return StatusCode(500, new { message = "Internal server error occurred while processing pending PDFs" });
        }
    }

    /// <summary>
    /// Cleanup expired PDF files
    /// </summary>
    /// <param name="retentionDays">Number of days to retain PDFs (default: 365)</param>
    /// <returns>Cleanup result</returns>
    [HttpPost("pdf/cleanup")]
    [Authorize(Policy = "SuperAdminOnly")]
    public async Task<IActionResult> CleanupExpiredPdfs([FromQuery] int retentionDays = 365)
    {
        try
        {
            if (retentionDays < 30)
            {
                return BadRequest(new { message = "Retention period must be at least 30 days" });
            }

            await _billPdfService.CleanupExpiredPdfsAsync(retentionDays);

            _logger.LogInformation("Cleaned up expired PDFs (retention: {Days} days) by user: {UserId}",
                retentionDays, HttpContext.Items["UserId"]);

            return Ok(new
            {
                success = true,
                message = "Expired PDF cleanup completed successfully"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error cleaning up expired PDFs");
            return StatusCode(500, new { message = "Internal server error occurred while cleaning up PDFs" });
        }
    }

    /// <summary>
    /// Get bill information with PDF status
    /// </summary>
    /// <param name="billId">Bill ID to get information for</param>
    /// <returns>Bill information including PDF status</returns>
    [HttpGet("{billId:guid}/info")]
    [Authorize(Policy = "SocietyScope")]
    public async Task<IActionResult> GetBillInfo(Guid billId)
    {
        try
        {
            var pdfUrl = await _billPdfService.GetBillPdfUrlAsync(billId);
            var billData = await _billPdfService.PrepareBillDataAsync(billId);

            return Ok(new
            {
                success = true,
                message = "Bill information retrieved successfully",
                billInfo = new
                {
                    billId,
                    billNumber = billData.BillNumber,
                    amount = billData.TotalAmount,
                    dueDate = billData.DueDate,
                    status = billData.Status,
                    hasPdf = !string.IsNullOrEmpty(pdfUrl),
                    pdfUrl,
                    unitNumber = billData.UnitNumber,
                    ownerName = billData.OwnerName
                }
            });
        }
        catch (ArgumentException)
        {
            return NotFound(new { message = "Bill not found" });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting bill information for: {BillId}", billId);
            return StatusCode(500, new { message = "Internal server error occurred while retrieving bill information" });
        }
    }
}