using Microsoft.EntityFrameworkCore;
using Society_Management.Data;
using Society_Management.Models.Entities;
using Society_Management.Models.DTOs.Billing;
using Society_Management.Services;
using System.IO.Compression;
using System.Text.Json;
using System.Text;

namespace Society_Management.Services;

public interface IBillPdfService
{
    // PDF Generation
    Task<BillPdfResponseDto> GenerateBillPdfAsync(Guid billId, bool regenerateIfExists = false, string? customTemplate = null);
    Task<BulkBillPdfResponseDto> GenerateBulkBillPdfsAsync(List<Guid> billIds, bool regenerateIfExists = false, bool generateZip = true, string? customTemplate = null);
    
    // PDF Download and Access
    Task<Stream?> GetBillPdfStreamAsync(Guid billId);
    Task<string?> GetBillPdfUrlAsync(Guid billId);
    Task<bool> DeleteBillPdfAsync(Guid billId);
    
    // Template Management
    Task<List<BillPdfTemplateDto>> GetAvailableTemplatesAsync();
    Task<BillPdfTemplateConfigDto> GetTemplateConfigAsync(string templateName);
    
    // Utility Methods
    Task<BillPdfStatsDto> GetPdfGenerationStatsAsync(Guid? societyId = null);
    Task<BillPdfDataDto> PrepareBillDataAsync(Guid billId);
    Task<bool> RegeneratePdfsForSocietyAsync(Guid societyId);
    
    // Background Processing
    Task ProcessPendingPdfGenerationAsync();
    Task CleanupExpiredPdfsAsync(int retentionDays = 365);
}

public class BillPdfService : IBillPdfService
{
    private readonly SocietyManagementDbContext _context;
    private readonly IBlobStorageService _blobStorageService;
    private readonly ILogger<BillPdfService> _logger;
    
    private const string PDF_CONTAINER_NAME = "bill-pdfs";
    private const string ZIP_CONTAINER_NAME = "bulk-pdfs";

    public BillPdfService(
        SocietyManagementDbContext context,
        IBlobStorageService blobStorageService,
        ILogger<BillPdfService> logger)
    {
        _context = context;
        _blobStorageService = blobStorageService;
        _logger = logger;
    }

    public async Task<BillPdfResponseDto> GenerateBillPdfAsync(Guid billId, bool regenerateIfExists = false, string? customTemplate = null)
    {
        try
        {
            var bill = await _context.Bills
                .Include(b => b.Society)
                .Include(b => b.Unit)
                    .ThenInclude(u => u.Building)
                .Include(b => b.Unit)
                    .ThenInclude(u => u.Wing)
                .Include(b => b.Unit)
                    .ThenInclude(u => u.PrimaryOwner)
                .Include(b => b.MaintenanceSetting)
                .FirstOrDefaultAsync(b => b.BillId == billId);

            if (bill == null)
            {
                return new BillPdfResponseDto
                {
                    Success = false,
                    Message = "Bill not found"
                };
            }

            // Check if PDF already exists
            if (!regenerateIfExists && !string.IsNullOrEmpty(bill.PdfUrl))
            {
                return new BillPdfResponseDto
                {
                    Success = true,
                    Message = "PDF already exists",
                    PdfUrl = bill.PdfUrl,
                    FileName = bill.PdfFileName,
                    GeneratedAt = bill.PdfGeneratedAt,
                    IsNewGeneration = false
                };
            }

            // Prepare bill data
            var billData = await PrepareBillDataAsync(billId);
            
            // Generate PDF
            var pdfBytes = GeneratePdfDocument(billData, customTemplate ?? "Standard");
            
            // Generate file name
            var fileName = $"Bill_{bill.BillNumber}_{DateTime.UtcNow:yyyyMMdd_HHmmss}.pdf";
            var blobPath = $"bills/{bill.Society.SocietyId}/{bill.BillId}/{fileName}";

            // Upload to blob storage
            var uploadResult = await _blobStorageService.UploadFileAsync(
                PDF_CONTAINER_NAME, 
                blobPath, 
                new MemoryStream(pdfBytes), 
                "text/html"); // Using HTML content type for now

            if (!uploadResult.Success)
            {
                return new BillPdfResponseDto
                {
                    Success = false,
                    Message = "Failed to upload PDF to storage"
                };
            }

            // Update bill record
            bill.PdfUrl = uploadResult.FileUrl;
            bill.PdfFileName = fileName;
            bill.PdfGeneratedAt = DateTime.UtcNow;
            bill.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            _logger.LogInformation("Generated PDF for bill {BillId} - {BillNumber}", billId, bill.BillNumber);

            return new BillPdfResponseDto
            {
                Success = true,
                Message = "PDF generated successfully",
                PdfUrl = uploadResult.FileUrl,
                FileName = fileName,
                GeneratedAt = bill.PdfGeneratedAt,
                FileSizeBytes = pdfBytes.Length,
                ContentType = "text/html", // Using HTML for now
                IsNewGeneration = true
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating PDF for bill: {BillId}", billId);
            return new BillPdfResponseDto
            {
                Success = false,
                Message = "An error occurred while generating PDF"
            };
        }
    }

    public async Task<BulkBillPdfResponseDto> GenerateBulkBillPdfsAsync(List<Guid> billIds, bool regenerateIfExists = false, bool generateZip = true, string? customTemplate = null)
    {
        try
        {
            var results = new List<BillPdfResponseDto>();
            var successCount = 0;
            var failureCount = 0;
            var errorMessages = new List<string>();

            foreach (var billId in billIds)
            {
                var result = await GenerateBillPdfAsync(billId, regenerateIfExists, customTemplate);
                results.Add(result);

                if (result.Success)
                {
                    successCount++;
                }
                else
                {
                    failureCount++;
                    errorMessages.Add($"Bill {billId}: {result.Message}");
                }
            }

            string? zipUrl = null;
            string? zipFileName = null;

            if (generateZip && successCount > 0)
            {
                var zipResult = await CreateBulkPdfZipAsync(results.Where(r => r.Success).ToList());
                zipUrl = zipResult.zipUrl;
                zipFileName = zipResult.fileName;
            }

            return new BulkBillPdfResponseDto
            {
                Success = successCount > 0,
                Message = $"Processed {billIds.Count} bills. Success: {successCount}, Failed: {failureCount}",
                GeneratedPdfs = results,
                ZipFileUrl = zipUrl,
                ZipFileName = zipFileName,
                SuccessCount = successCount,
                FailureCount = failureCount,
                ErrorMessages = errorMessages
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in bulk PDF generation");
            return new BulkBillPdfResponseDto
            {
                Success = false,
                Message = "An error occurred during bulk PDF generation"
            };
        }
    }

    public async Task<Stream?> GetBillPdfStreamAsync(Guid billId)
    {
        try
        {
            var bill = await _context.Bills.FirstOrDefaultAsync(b => b.BillId == billId);
            
            if (bill == null || string.IsNullOrEmpty(bill.PdfUrl))
            {
                return null;
            }

            var blobPath = ExtractBlobPathFromUrl(bill.PdfUrl);
            return await _blobStorageService.DownloadFileAsync(PDF_CONTAINER_NAME, blobPath);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting PDF stream for bill: {BillId}", billId);
            return null;
        }
    }

    public async Task<string?> GetBillPdfUrlAsync(Guid billId)
    {
        try
        {
            var bill = await _context.Bills.FirstOrDefaultAsync(b => b.BillId == billId);
            return bill?.PdfUrl;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting PDF URL for bill: {BillId}", billId);
            return null;
        }
    }

    public async Task<bool> DeleteBillPdfAsync(Guid billId)
    {
        try
        {
            var bill = await _context.Bills.FirstOrDefaultAsync(b => b.BillId == billId);
            
            if (bill == null || string.IsNullOrEmpty(bill.PdfUrl))
            {
                return true; // Already deleted or doesn't exist
            }

            var blobPath = ExtractBlobPathFromUrl(bill.PdfUrl);
            var deleteResult = await _blobStorageService.DeleteFileAsync(PDF_CONTAINER_NAME, blobPath);

            if (deleteResult)
            {
                bill.PdfUrl = null;
                bill.PdfFileName = null;
                bill.PdfGeneratedAt = null;
                bill.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();
            }

            return deleteResult;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting PDF for bill: {BillId}", billId);
            return false;
        }
    }

    public async Task<List<BillPdfTemplateDto>> GetAvailableTemplatesAsync()
    {
        return new List<BillPdfTemplateDto>
        {
            new()
            {
                TemplateName = "Standard",
                DisplayName = "Standard Template",
                Description = "Default professional bill template with society branding",
                IsDefault = true
            },
            new()
            {
                TemplateName = "Minimal",
                DisplayName = "Minimal Template",
                Description = "Clean and simple bill layout with essential information",
                IsDefault = false
            },
            new()
            {
                TemplateName = "Detailed",
                DisplayName = "Detailed Template",
                Description = "Comprehensive template with payment history and breakdown",
                IsDefault = false
            },
            new()
            {
                TemplateName = "Modern",
                DisplayName = "Modern Template",
                Description = "Contemporary design with enhanced visual appeal",
                IsDefault = false
            }
        };
    }

    public async Task<BillPdfTemplateConfigDto> GetTemplateConfigAsync(string templateName)
    {
        // Return template configuration based on template name
        return templateName.ToLower() switch
        {
            "minimal" => new BillPdfTemplateConfigDto
            {
                TemplateName = "Minimal",
                ShowSocietyLogo = false,
                ShowQrCode = false,
                ShowPaymentHistory = false,
                ColorScheme = "Gray",
                FontSize = 9
            },
            "detailed" => new BillPdfTemplateConfigDto
            {
                TemplateName = "Detailed",
                ShowSocietyLogo = true,
                ShowQrCode = true,
                ShowPaymentHistory = true,
                ShowWatermark = true,
                WatermarkText = "SOCIETY BILL",
                ColorScheme = "Blue",
                FontSize = 10
            },
            "modern" => new BillPdfTemplateConfigDto
            {
                TemplateName = "Modern",
                ShowSocietyLogo = true,
                ShowQrCode = true,
                ShowPaymentHistory = false,
                ColorScheme = "Green",
                FontSize = 11
            },
            _ => new BillPdfTemplateConfigDto
            {
                TemplateName = "Standard",
                ShowSocietyLogo = true,
                ShowQrCode = true,
                ShowPaymentHistory = false,
                ColorScheme = "Blue",
                FontSize = 10
            }
        };
    }

    public async Task<BillPdfStatsDto> GetPdfGenerationStatsAsync(Guid? societyId = null)
    {
        try
        {
            var query = _context.Bills.AsQueryable();
            
            if (societyId.HasValue)
            {
                query = query.Where(b => b.SocietyId == societyId.Value);
            }

            var today = DateTime.UtcNow.Date;
            var monthStart = new DateTime(today.Year, today.Month, 1);

            var totalPdfs = await query.CountAsync(b => b.PdfUrl != null);
            var pdfsToday = await query.CountAsync(b => b.PdfGeneratedAt.HasValue && b.PdfGeneratedAt.Value.Date == today);
            var pdfsThisMonth = await query.CountAsync(b => b.PdfGeneratedAt.HasValue && b.PdfGeneratedAt.Value >= monthStart);

            var recentActivity = await query
                .Where(b => b.PdfUrl != null)
                .OrderByDescending(b => b.PdfGeneratedAt)
                .Take(10)
                .Select(b => new BillPdfRecentActivityDto
                {
                    BillId = b.BillId,
                    BillNumber = b.BillNumber ?? "N/A",
                    UnitNumber = b.Unit.UnitNumber,
                    GeneratedAt = b.PdfGeneratedAt ?? DateTime.MinValue,
                    Template = "Standard", // Default since we don't store template info
                    FileSizeBytes = 0, // Would need to query blob storage for actual size
                    Status = "Generated"
                })
                .ToListAsync();

            return new BillPdfStatsDto
            {
                TotalPdfsGenerated = totalPdfs,
                PdfsGeneratedToday = pdfsToday,
                PdfsGeneratedThisMonth = pdfsThisMonth,
                TotalStorageUsedBytes = 0, // Would need blob storage integration
                AverageGenerationTimeMs = 0, // Would need performance tracking
                PendingGenerationRequests = 0,
                TemplateUsageStats = new Dictionary<string, int> { { "Standard", totalPdfs } },
                RecentActivity = recentActivity
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting PDF generation statistics");
            return new BillPdfStatsDto();
        }
    }

    public async Task<BillPdfDataDto> PrepareBillDataAsync(Guid billId)
    {
        var bill = await _context.Bills
            .Include(b => b.Society)
            .Include(b => b.Unit)
                .ThenInclude(u => u.Building)
            .Include(b => b.Unit)
                .ThenInclude(u => u.Wing)
            .Include(b => b.Unit)
                .ThenInclude(u => u.PrimaryOwner)
            .Include(b => b.MaintenanceSetting)
            .Include(b => b.Payments)
            .FirstOrDefaultAsync(b => b.BillId == billId);

        if (bill == null)
        {
            throw new ArgumentException("Bill not found");
        }

        var billData = new BillPdfDataDto
        {
            BillNumber = bill.BillNumber ?? "N/A",
            BillDate = bill.GeneratedAt,
            DueDate = bill.DueDate,
            Status = bill.Status,
            BillType = bill.BillType ?? "Maintenance",
            Amount = bill.Amount,
            LateFeeAmount = bill.LateFeeAmount,
            TotalAmount = bill.TotalAmount,
            Description = bill.Description,

            SocietyName = bill.Society.Name,
            SocietyAddress = bill.Society.Address,
            SocietyPhone = bill.Society.ContactPhone,
            SocietyEmail = bill.Society.ContactEmail,
            SocietyRegistrationNumber = bill.Society.RegistrationNumber,

            UnitNumber = bill.Unit.UnitNumber,
            BuildingName = bill.Unit.Building?.Name,
            WingName = bill.Unit.Wing?.Name,
            UnitArea = bill.Unit.CarpetArea ?? bill.Unit.BuiltUpArea,
            UnitType = bill.Unit.UnitType,

            OwnerName = bill.Unit.PrimaryOwner?.FullName ?? "N/A",
            OwnerPhone = bill.Unit.PrimaryOwner?.Mobile,
            OwnerEmail = bill.Unit.PrimaryOwner?.Email,

            MaintenanceSettingName = bill.MaintenanceSetting?.Name,
            ChargeFrequency = bill.MaintenanceSetting?.ChargeFrequency,
            ChargeType = bill.MaintenanceSetting?.ChargeType,
            BaseAmount = bill.MaintenanceSetting?.BaseAmount,
            RatePerSqFt = bill.MaintenanceSetting?.RatePerSqFt,

            QrCodeData = GenerateQrCodeData(bill),
        };

        // Add line items
        billData.LineItems.Add(new BillLineItemDto
        {
            Description = bill.MaintenanceSetting?.Name ?? "Maintenance Charge",
            Quantity = 1,
            UnitPrice = bill.Amount,
            Amount = bill.Amount,
            ItemType = "Maintenance"
        });

        if (bill.LateFeeAmount > 0)
        {
            billData.LineItems.Add(new BillLineItemDto
            {
                Description = "Late Fee",
                Quantity = 1,
                UnitPrice = bill.LateFeeAmount.Value,
                Amount = bill.LateFeeAmount.Value,
                ItemType = "LateFee"
            });
        }

        // Add payment history (simplified since Payment entity structure might differ)
        if (bill.Payments?.Any() == true)
        {
            billData.PaymentHistory = bill.Payments.Select(p => new PaymentHistoryDto
            {
                PaymentDate = p.CreatedAt, // Using CreatedAt as payment date
                Amount = p.Amount ?? 0,
                PaymentMethod = "Online", // Default since we don't have this field
                TransactionId = p.PaymentId.ToString(), // Using PaymentId as transaction reference
                Status = "Completed"
            }).ToList();
        }

        return billData;
    }

    public async Task<bool> RegeneratePdfsForSocietyAsync(Guid societyId)
    {
        try
        {
            var billIds = await _context.Bills
                .Where(b => b.SocietyId == societyId && b.PdfUrl != null)
                .Select(b => b.BillId)
                .ToListAsync();

            var result = await GenerateBulkBillPdfsAsync(billIds, regenerateIfExists: true, generateZip: false);

            _logger.LogInformation("Regenerated PDFs for society {SocietyId}. Success: {Success}, Failed: {Failed}",
                societyId, result.SuccessCount, result.FailureCount);

            return result.Success;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error regenerating PDFs for society: {SocietyId}", societyId);
            return false;
        }
    }

    public async Task ProcessPendingPdfGenerationAsync()
    {
        try
        {
            // Get bills that need PDF generation (new bills without PDFs)
            var pendingBills = await _context.Bills
                .Where(b => b.PdfUrl == null && b.GeneratedAt >= DateTime.UtcNow.AddDays(-7))
                .Take(50)
                .Select(b => b.BillId)
                .ToListAsync();

            if (pendingBills.Any())
            {
                await GenerateBulkBillPdfsAsync(pendingBills, regenerateIfExists: false, generateZip: false);
                _logger.LogInformation("Processed {Count} pending PDF generation requests", pendingBills.Count);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing pending PDF generation");
        }
    }

    public async Task CleanupExpiredPdfsAsync(int retentionDays = 365)
    {
        try
        {
            var cutoffDate = DateTime.UtcNow.AddDays(-retentionDays);
            
            var expiredBills = await _context.Bills
                .Where(b => b.PdfGeneratedAt.HasValue && 
                           b.PdfGeneratedAt.Value < cutoffDate &&
                           b.PdfUrl != null)
                .ToListAsync();

            var deletedCount = 0;
            
            foreach (var bill in expiredBills)
            {
                if (await DeleteBillPdfAsync(bill.BillId))
                {
                    deletedCount++;
                }
            }

            _logger.LogInformation("Cleaned up {Count} expired PDF files", deletedCount);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error cleaning up expired PDFs");
        }
    }

    // Private helper methods
    private byte[] GeneratePdfDocument(BillPdfDataDto billData, string template)
    {
        // For now, create a simple HTML-based PDF representation
        // In production, you would use a proper PDF library like QuestPDF, iTextSharp, or PuppeteerSharp
        var html = GenerateHtmlBill(billData, template);
        return Encoding.UTF8.GetBytes(html);
    }

    private string GenerateHtmlBill(BillPdfDataDto billData, string template)
    {
        var html = $@"
<!DOCTYPE html>
<html>
<head>
    <title>Bill - {billData.BillNumber}</title>
    <style>
        body {{ font-family: Arial, sans-serif; margin: 20px; }}
        .header {{ text-align: center; border-bottom: 2px solid #333; padding-bottom: 20px; }}
        .bill-info {{ margin: 20px 0; }}
        .bill-to {{ margin: 20px 0; }}
        .line-items {{ width: 100%; border-collapse: collapse; margin: 20px 0; }}
        .line-items th, .line-items td {{ border: 1px solid #ddd; padding: 8px; text-align: left; }}
        .line-items th {{ background-color: #f2f2f2; }}
        .summary {{ text-align: right; margin: 20px 0; }}
        .footer {{ text-align: center; margin-top: 40px; font-size: 12px; color: #666; }}
    </style>
</head>
<body>
    <div class='header'>
        <h1>{billData.SocietyName}</h1>
        <p>{billData.SocietyAddress}</p>
        <p>Phone: {billData.SocietyPhone} | Email: {billData.SocietyEmail}</p>
        <h2>MAINTENANCE BILL</h2>
        <p>Bill #: {billData.BillNumber} | Date: {billData.BillDate:dd/MM/yyyy}</p>
    </div>

    <div class='bill-to'>
        <h3>Bill To:</h3>
        <p><strong>{billData.OwnerName}</strong></p>
        <p>Unit: {billData.UnitNumber}</p>
        <p>Building: {billData.BuildingName}</p>
        <p>Phone: {billData.OwnerPhone}</p>
        <p>Email: {billData.OwnerEmail}</p>
    </div>

    <table class='line-items'>
        <thead>
            <tr>
                <th>Description</th>
                <th>Quantity</th>
                <th>Rate</th>
                <th>Amount</th>
            </tr>
        </thead>
        <tbody>";

        foreach (var item in billData.LineItems)
        {
            html += $@"
            <tr>
                <td>{item.Description}</td>
                <td>{item.Quantity}</td>
                <td>₹{item.UnitPrice:N2}</td>
                <td>₹{item.Amount:N2}</td>
            </tr>";
        }

        html += $@"
        </tbody>
    </table>

    <div class='summary'>
        <p><strong>Subtotal: ₹{billData.Amount:N2}</strong></p>";

        if (billData.LateFeeAmount > 0)
        {
            html += $"<p>Late Fee: ₹{billData.LateFeeAmount:N2}</p>";
        }

        html += $@"
        <p style='font-size: 18px;'><strong>Total Amount: ₹{billData.TotalAmount:N2}</strong></p>
        <p style='background-color: #f0f0f0; padding: 10px; display: inline-block;'>
            <strong>Due Date: {billData.DueDate:dd MMMM yyyy}</strong>
        </p>
    </div>

    <div class='footer'>
        <p>QR Code Data: {billData.QrCodeData}</p>
        <p>Generated on {DateTime.UtcNow:dd/MM/yyyy HH:mm} | This is a computer generated bill</p>
    </div>
</body>
</html>";

        return html;
    }

    private async Task<(string? zipUrl, string? fileName)> CreateBulkPdfZipAsync(List<BillPdfResponseDto> pdfResponses)
    {
        try
        {
            using var zipStream = new MemoryStream();
            using (var archive = new ZipArchive(zipStream, ZipArchiveMode.Create, true))
            {
                foreach (var pdfResponse in pdfResponses)
                {
                    if (!string.IsNullOrEmpty(pdfResponse.PdfUrl))
                    {
                        var pdfStream = await GetBillPdfStreamFromUrl(pdfResponse.PdfUrl);
                        if (pdfStream != null)
                        {
                            var entry = archive.CreateEntry(pdfResponse.FileName ?? $"bill_{Guid.NewGuid()}.pdf");
                            using var entryStream = entry.Open();
                            await pdfStream.CopyToAsync(entryStream);
                        }
                    }
                }
            }

            zipStream.Position = 0;
            var zipFileName = $"Bills_Bulk_{DateTime.UtcNow:yyyyMMdd_HHmmss}.zip";
            var zipPath = $"bulk/{DateTime.UtcNow:yyyy/MM}/{zipFileName}";

            var uploadResult = await _blobStorageService.UploadFileAsync(
                ZIP_CONTAINER_NAME,
                zipPath,
                zipStream,
                "application/zip");

            return uploadResult.Success ? (uploadResult.FileUrl, zipFileName) : (null, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating bulk PDF zip");
            return (null, null);
        }
    }

    private async Task<Stream?> GetBillPdfStreamFromUrl(string pdfUrl)
    {
        try
        {
            var blobPath = ExtractBlobPathFromUrl(pdfUrl);
            return await _blobStorageService.DownloadFileAsync(PDF_CONTAINER_NAME, blobPath);
        }
        catch
        {
            return null;
        }
    }

    private string GenerateQrCodeData(Bill bill)
    {
        return $"BILL:{bill.BillNumber}|AMOUNT:{bill.TotalAmount}|DUE:{bill.DueDate:yyyy-MM-dd}|UNIT:{bill.Unit.UnitNumber}";
    }

    private string ExtractBlobPathFromUrl(string url)
    {
        var uri = new Uri(url);
        return uri.AbsolutePath.TrimStart('/').Substring(PDF_CONTAINER_NAME.Length + 1);
    }
}