using Microsoft.EntityFrameworkCore;
using System.Text;
using System.Text.Json;
using Society_Management.Data;
using Society_Management.Models.Entities;
using Society_Management.Models.DTOs.Receipt;
using Society_Management.Services;

namespace Society_Management.Services;

public interface IReceiptGenerationService
{
    // Receipt generation
    Task<ReceiptResponseDto> GenerateReceiptAsync(GenerateReceiptDto generateDto, Guid? currentUserId = null);
    Task<BulkReceiptResponseDto> GenerateBulkReceiptsAsync(BulkReceiptGenerationDto bulkDto, Guid? currentUserId = null);
    Task<ReceiptResponseDto> RegenerateReceiptAsync(Guid receiptId, Guid? currentUserId = null);

    // Receipt retrieval
    Task<ReceiptResponseDto> GetReceiptAsync(Guid receiptId, Guid? societyScope = null);
    Task<ReceiptResponseDto> GetReceiptByNumberAsync(string receiptNumber, Guid? societyScope = null);
    Task<ReceiptResponseDto> GetReceiptsAsync(ReceiptSearchDto searchDto, Guid? societyScope = null);
    Task<ReceiptResponseDto> GetUserReceiptsAsync(Guid userId, ReceiptSearchDto searchDto, Guid? societyScope = null);

    // Receipt download and delivery
    Task<ReceiptDownloadDto?> GetReceiptDownloadUrlAsync(Guid receiptId, Guid? societyScope = null);
    Task<(byte[] content, string fileName, string contentType)?> DownloadReceiptAsync(Guid receiptId, Guid? societyScope = null);
    Task<ReceiptResponseDto> SendReceiptAsync(SendReceiptDto sendDto, Guid? societyScope = null);

    // Statistics and analytics
    Task<ReceiptStatsDto> GetReceiptStatsAsync(Guid? societyId = null, Guid? userId = null, Guid? societyScope = null);

    // Template management
    Task<ReceiptTemplateDto> GetReceiptTemplateAsync(Guid societyId);
    Task<bool> UpdateReceiptTemplateAsync(Guid societyId, ReceiptTemplateDto templateDto, Guid? currentUserId = null);

    // Utility methods
    Task<bool> ReceiptExistsAsync(Guid paymentId, Guid? societyScope = null);
    Task<string> GenerateReceiptNumberAsync(Guid societyId);
    Task AutoGenerateReceiptForPaymentAsync(Guid paymentId);
}

public class ReceiptGenerationService : IReceiptGenerationService
{
    private readonly SocietyManagementDbContext _context;
    private readonly IBlobStorageService _blobStorageService;
    private readonly IEmailService _emailService;
    private readonly ISmsService _smsService;
    private readonly ILogger<ReceiptGenerationService> _logger;

    public ReceiptGenerationService(
        SocietyManagementDbContext context,
        IBlobStorageService blobStorageService,
        IEmailService emailService,
        ISmsService smsService,
        ILogger<ReceiptGenerationService> logger)
    {
        _context = context;
        _blobStorageService = blobStorageService;
        _emailService = emailService;
        _smsService = smsService;
        _logger = logger;
    }

    public async Task<ReceiptResponseDto> GenerateReceiptAsync(GenerateReceiptDto generateDto, Guid? currentUserId = null)
    {
        try
        {
            // Get payment with related data
            var payment = await _context.Payments
                .Include(p => p.Bill)
                    .ThenInclude(b => b.Unit)
                        .ThenInclude(u => u.Society)
                .Include(p => p.Bill)
                    .ThenInclude(b => b.Unit)
                        .ThenInclude(u => u.Building)
                .Include(p => p.Bill)
                    .ThenInclude(b => b.Unit)
                        .ThenInclude(u => u.Wing)
                .Include(p => p.User)
                .FirstOrDefaultAsync(p => p.PaymentId == generateDto.PaymentId);

            if (payment == null)
            {
                return new ReceiptResponseDto
                {
                    Success = false,
                    Message = "Payment not found"
                };
            }

            if (payment.PaymentStatus != "Success" && payment.PaymentStatus != "Completed")
            {
                return new ReceiptResponseDto
                {
                    Success = false,
                    Message = "Receipt can only be generated for successful payments"
                };
            }

            // Check if receipt already exists
            var existingReceipt = await _context.Receipts
                .FirstOrDefaultAsync(r => r.PaymentId == generateDto.PaymentId && r.IsActive);

            if (existingReceipt != null && !generateDto.ForceRegenerate)
            {
                var existingReceiptDto = await MapToReceiptDtoAsync(existingReceipt);
                return new ReceiptResponseDto
                {
                    Success = true,
                    Message = "Receipt already exists",
                    Receipt = existingReceiptDto
                };
            }

            // Generate receipt number
            var receiptNumber = !string.IsNullOrEmpty(generateDto.CustomReceiptNumber)
                ? generateDto.CustomReceiptNumber
                : await GenerateReceiptNumberAsync(payment.Bill.Unit.SocietyId);

            // Check receipt number uniqueness
            var numberExists = await _context.Receipts
                .AnyAsync(r => r.ReceiptNumber == receiptNumber && r.SocietyId == payment.Bill.Unit.SocietyId && r.IsActive);

            if (numberExists)
            {
                return new ReceiptResponseDto
                {
                    Success = false,
                    Message = "Receipt number already exists"
                };
            }

            // Create or update receipt entity
            Receipt receipt;
            if (existingReceipt != null)
            {
                receipt = existingReceipt;
                receipt.ReceiptNumber = receiptNumber;
                receipt.Status = "Regenerating";
                receipt.GenerationAttempts++;
                receipt.UpdatedAt = DateTime.UtcNow;
                receipt.GeneratedBy = currentUserId;
            }
            else
            {
                receipt = new Receipt
                {
                    ReceiptId = Guid.NewGuid(),
                    ReceiptNumber = receiptNumber,
                    PaymentId = payment.PaymentId,
                    BillId = payment.BillId ?? Guid.Empty,
                    SocietyId = payment.Bill.Unit.SocietyId,
                    UserId = payment.UserId,
                    UnitId = payment.Bill.UnitId,
                    GeneratedAt = DateTime.UtcNow,
                    Status = "Generating",
                    Notes = generateDto.Notes,
                    GenerationAttempts = 1,
                    GeneratedBy = currentUserId,
                    CreatedAt = DateTime.UtcNow
                };

                _context.Receipts.Add(receipt);
            }

            await _context.SaveChangesAsync();

            try
            {
                // Generate PDF
                var pdfContent = await GenerateReceiptPdfAsync(payment, receipt);

                // Upload to blob storage
                var fileName = $"receipt-{receipt.ReceiptNumber}-{DateTime.UtcNow:yyyyMMdd}.pdf";
                var containerName = "receipts";
                var blobName = $"{payment.Bill.Unit.SocietyId}/{DateTime.UtcNow:yyyy/MM}/{fileName}";

                var uploadResult = await _blobStorageService.UploadFileAsync(containerName, blobName, new MemoryStream(pdfContent), "application/pdf");

                if (!uploadResult.Success)
                {
                    throw new Exception($"Failed to upload PDF: {uploadResult.FileUrl}");
                }

                // Update receipt with PDF info
                receipt.PdfUrl = uploadResult.FileUrl;
                receipt.PdfFileName = fileName;
                receipt.PdfFileSize = pdfContent.Length;
                receipt.PdfGeneratedAt = DateTime.UtcNow;
                receipt.Status = "Generated";
                receipt.UpdatedAt = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                // Send notifications if requested
                if (generateDto.SendEmail || generateDto.SendSms)
                {
                    await SendReceiptNotificationsAsync(receipt, generateDto.SendEmail, generateDto.SendSms);
                }

                _logger.LogInformation("Receipt generated successfully: {ReceiptNumber} for payment: {PaymentId}",
                    receipt.ReceiptNumber, payment.PaymentId);

                var receiptDto = await MapToReceiptDtoAsync(receipt);

                return new ReceiptResponseDto
                {
                    Success = true,
                    Message = "Receipt generated successfully",
                    Receipt = receiptDto
                };
            }
            catch (Exception ex)
            {
                // Update receipt status to failed
                receipt.Status = "Failed";
                receipt.ErrorMessage = ex.Message;
                receipt.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();

                throw;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating receipt for payment: {PaymentId}", generateDto.PaymentId);
            return new ReceiptResponseDto
            {
                Success = false,
                Message = "An error occurred while generating the receipt"
            };
        }
    }

    public async Task<BulkReceiptResponseDto> GenerateBulkReceiptsAsync(BulkReceiptGenerationDto bulkDto, Guid? currentUserId = null)
    {
        var results = new List<BulkReceiptResultDto>();
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();

        try
        {
            var semaphore = new SemaphoreSlim(bulkDto.MaxConcurrency, bulkDto.MaxConcurrency);
            var tasks = bulkDto.PaymentIds.Select(async paymentId =>
            {
                await semaphore.WaitAsync();
                try
                {
                    var generateDto = new GenerateReceiptDto
                    {
                        PaymentId = paymentId,
                        ForceRegenerate = bulkDto.ForceRegenerate,
                        SendEmail = bulkDto.SendEmail,
                        SendSms = bulkDto.SendSms
                    };

                    var result = await GenerateReceiptAsync(generateDto, currentUserId);

                    return new BulkReceiptResultDto
                    {
                        PaymentId = paymentId,
                        Success = result.Success,
                        Message = result.Message,
                        Receipt = result.Receipt,
                        ErrorDetails = result.Success ? null : result.Message
                    };
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error in bulk receipt generation for payment: {PaymentId}", paymentId);

                    return new BulkReceiptResultDto
                    {
                        PaymentId = paymentId,
                        Success = false,
                        Message = "Failed to generate receipt",
                        ErrorDetails = ex.Message
                    };
                }
                finally
                {
                    semaphore.Release();
                }
            });

            if (bulkDto.ContinueOnError)
            {
                results = (await Task.WhenAll(tasks)).ToList();
            }
            else
            {
                foreach (var task in tasks)
                {
                    var result = await task;
                    results.Add(result);

                    if (!result.Success)
                    {
                        break;
                    }
                }
            }

            stopwatch.Stop();

            var successful = results.Count(r => r.Success);
            var failed = results.Count(r => !r.Success);
            var skipped = bulkDto.PaymentIds.Count - results.Count;

            return new BulkReceiptResponseDto
            {
                Success = failed == 0,
                Message = $"Processed {results.Count} of {bulkDto.PaymentIds.Count} receipts",
                TotalRequested = bulkDto.PaymentIds.Count,
                GeneratedSuccessfully = successful,
                Failed = failed,
                Skipped = skipped,
                TotalProcessingTime = stopwatch.Elapsed,
                Results = results,
                Errors = results.Where(r => !r.Success).Select(r => r.ErrorDetails ?? "Unknown error").ToList()
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in bulk receipt generation");
            stopwatch.Stop();

            return new BulkReceiptResponseDto
            {
                Success = false,
                Message = "Bulk receipt generation failed",
                TotalRequested = bulkDto.PaymentIds.Count,
                TotalProcessingTime = stopwatch.Elapsed,
                Errors = new List<string> { ex.Message }
            };
        }
    }

    public async Task<ReceiptResponseDto> RegenerateReceiptAsync(Guid receiptId, Guid? currentUserId = null)
    {
        try
        {
            var receipt = await _context.Receipts
                .Include(r => r.Payment)
                .FirstOrDefaultAsync(r => r.ReceiptId == receiptId && r.IsActive);

            if (receipt == null)
            {
                return new ReceiptResponseDto
                {
                    Success = false,
                    Message = "Receipt not found"
                };
            }

            var generateDto = new GenerateReceiptDto
            {
                PaymentId = receipt.PaymentId,
                ForceRegenerate = true
            };

            return await GenerateReceiptAsync(generateDto, currentUserId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error regenerating receipt: {ReceiptId}", receiptId);
            return new ReceiptResponseDto
            {
                Success = false,
                Message = "An error occurred while regenerating the receipt"
            };
        }
    }

    public async Task<ReceiptResponseDto> GetReceiptAsync(Guid receiptId, Guid? societyScope = null)
    {
        try
        {
            var query = _context.Receipts
                .Include(r => r.Payment)
                .Include(r => r.Bill)
                .Include(r => r.User)
                .Include(r => r.Unit)
                .Include(r => r.Society)
                .AsQueryable();

            if (societyScope.HasValue)
            {
                query = query.Where(r => r.SocietyId == societyScope.Value);
            }

            var receipt = await query.FirstOrDefaultAsync(r => r.ReceiptId == receiptId && r.IsActive);

            if (receipt == null)
            {
                return new ReceiptResponseDto
                {
                    Success = false,
                    Message = "Receipt not found"
                };
            }

            var receiptDto = await MapToReceiptDtoAsync(receipt);

            return new ReceiptResponseDto
            {
                Success = true,
                Message = "Receipt retrieved successfully",
                Receipt = receiptDto
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting receipt: {ReceiptId}", receiptId);
            return new ReceiptResponseDto
            {
                Success = false,
                Message = "An error occurred while retrieving the receipt"
            };
        }
    }

    public async Task<ReceiptResponseDto> GetReceiptByNumberAsync(string receiptNumber, Guid? societyScope = null)
    {
        try
        {
            var query = _context.Receipts
                .Include(r => r.Payment)
                .Include(r => r.Bill)
                .Include(r => r.User)
                .Include(r => r.Unit)
                .Include(r => r.Society)
                .AsQueryable();

            if (societyScope.HasValue)
            {
                query = query.Where(r => r.SocietyId == societyScope.Value);
            }

            var receipt = await query.FirstOrDefaultAsync(r => r.ReceiptNumber == receiptNumber && r.IsActive);

            if (receipt == null)
            {
                return new ReceiptResponseDto
                {
                    Success = false,
                    Message = "Receipt not found"
                };
            }

            var receiptDto = await MapToReceiptDtoAsync(receipt);

            return new ReceiptResponseDto
            {
                Success = true,
                Message = "Receipt retrieved successfully",
                Receipt = receiptDto
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting receipt by number: {ReceiptNumber}", receiptNumber);
            return new ReceiptResponseDto
            {
                Success = false,
                Message = "An error occurred while retrieving the receipt"
            };
        }
    }

    public async Task<ReceiptResponseDto> GetReceiptsAsync(ReceiptSearchDto searchDto, Guid? societyScope = null)
    {
        try
        {
            // Validate page size
            if (searchDto.PageSize > 100) searchDto.PageSize = 100;
            if (searchDto.PageSize < 1) searchDto.PageSize = 20;
            if (searchDto.Page < 1) searchDto.Page = 1;

            var query = _context.Receipts
                .Include(r => r.Payment)
                .Include(r => r.Bill)
                .Include(r => r.User)
                .Include(r => r.Unit)
                    .ThenInclude(u => u.Building)
                .Include(r => r.Unit)
                    .ThenInclude(u => u.Wing)
                .Include(r => r.Society)
                .Where(r => r.IsActive)
                .AsQueryable();

            // Apply society scope
            if (societyScope.HasValue)
            {
                query = query.Where(r => r.SocietyId == societyScope.Value);
            }
            else if (searchDto.SocietyId.HasValue)
            {
                query = query.Where(r => r.SocietyId == searchDto.SocietyId.Value);
            }

            // Apply filters
            if (searchDto.UserId.HasValue)
                query = query.Where(r => r.UserId == searchDto.UserId.Value);

            if (searchDto.UnitId.HasValue)
                query = query.Where(r => r.UnitId == searchDto.UnitId.Value);

            if (searchDto.PaymentId.HasValue)
                query = query.Where(r => r.PaymentId == searchDto.PaymentId.Value);

            if (!string.IsNullOrEmpty(searchDto.ReceiptNumber))
                query = query.Where(r => r.ReceiptNumber.Contains(searchDto.ReceiptNumber));

            if (!string.IsNullOrEmpty(searchDto.Status))
                query = query.Where(r => r.Status == searchDto.Status);

            if (!string.IsNullOrEmpty(searchDto.PaymentMethod))
                query = query.Where(r => r.Payment.PaymentMethod == searchDto.PaymentMethod);

            if (searchDto.GeneratedAfter.HasValue)
                query = query.Where(r => r.GeneratedAt >= searchDto.GeneratedAfter.Value);

            if (searchDto.GeneratedBefore.HasValue)
                query = query.Where(r => r.GeneratedAt <= searchDto.GeneratedBefore.Value);

            if (searchDto.MinAmount.HasValue)
                query = query.Where(r => r.Payment.Amount >= searchDto.MinAmount.Value);

            if (searchDto.MaxAmount.HasValue)
                query = query.Where(r => r.Payment.Amount <= searchDto.MaxAmount.Value);

            if (searchDto.EmailSent.HasValue)
                query = query.Where(r => r.EmailSent == searchDto.EmailSent.Value);

            if (searchDto.SmsSent.HasValue)
                query = query.Where(r => r.SmsSent == searchDto.SmsSent.Value);

            // Get total count
            var totalRecords = await query.CountAsync();
            var totalPages = (int)Math.Ceiling((double)totalRecords / searchDto.PageSize);

            // Apply sorting
            query = searchDto.SortBy.ToLower() switch
            {
                "receiptnumber" => searchDto.SortDescending 
                    ? query.OrderByDescending(r => r.ReceiptNumber)
                    : query.OrderBy(r => r.ReceiptNumber),
                "amount" => searchDto.SortDescending 
                    ? query.OrderByDescending(r => r.Payment.Amount)
                    : query.OrderBy(r => r.Payment.Amount),
                "status" => searchDto.SortDescending 
                    ? query.OrderByDescending(r => r.Status)
                    : query.OrderBy(r => r.Status),
                "user" => searchDto.SortDescending 
                    ? query.OrderByDescending(r => r.User.FullName)
                    : query.OrderBy(r => r.User.FullName),
                _ => searchDto.SortDescending 
                    ? query.OrderByDescending(r => r.GeneratedAt)
                    : query.OrderBy(r => r.GeneratedAt)
            };

            // Apply pagination
            var receipts = await query
                .Skip((searchDto.Page - 1) * searchDto.PageSize)
                .Take(searchDto.PageSize)
                .ToListAsync();

            var receiptDtos = new List<ReceiptDto>();
            foreach (var receipt in receipts)
            {
                receiptDtos.Add(await MapToReceiptDtoAsync(receipt));
            }

            return new ReceiptResponseDto
            {
                Success = true,
                Message = $"Retrieved {receiptDtos.Count} receipts",
                Receipts = receiptDtos,
                Page = searchDto.Page,
                PageSize = searchDto.PageSize,
                TotalRecords = totalRecords,
                TotalPages = totalPages
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting receipts");
            return new ReceiptResponseDto
            {
                Success = false,
                Message = "An error occurred while retrieving receipts"
            };
        }
    }

    public async Task<ReceiptResponseDto> GetUserReceiptsAsync(Guid userId, ReceiptSearchDto searchDto, Guid? societyScope = null)
    {
        searchDto.UserId = userId;
        return await GetReceiptsAsync(searchDto, societyScope);
    }

    public async Task<ReceiptDownloadDto?> GetReceiptDownloadUrlAsync(Guid receiptId, Guid? societyScope = null)
    {
        try
        {
            var query = _context.Receipts.AsQueryable();

            if (societyScope.HasValue)
            {
                query = query.Where(r => r.SocietyId == societyScope.Value);
            }

            var receipt = await query.FirstOrDefaultAsync(r => r.ReceiptId == receiptId && r.IsActive);

            if (receipt == null || string.IsNullOrEmpty(receipt.PdfUrl))
            {
                return null;
            }

            // Generate a signed URL that expires in 1 hour
            var expiryTime = DateTime.UtcNow.AddHours(1);
            var downloadUrl = await _blobStorageService.GetFileDownloadUrlAsync(receipt.PdfUrl, TimeSpan.FromHours(1));

            return new ReceiptDownloadDto
            {
                ReceiptId = receipt.ReceiptId,
                ReceiptNumber = receipt.ReceiptNumber,
                FileName = receipt.PdfFileName ?? $"receipt-{receipt.ReceiptNumber}.pdf",
                ContentType = "application/pdf",
                DownloadUrl = downloadUrl,
                ExpiresAt = expiryTime,
                FileSizeBytes = receipt.PdfFileSize ?? 0
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting receipt download URL: {ReceiptId}", receiptId);
            return null;
        }
    }

    public async Task<(byte[] content, string fileName, string contentType)?> DownloadReceiptAsync(Guid receiptId, Guid? societyScope = null)
    {
        try
        {
            var query = _context.Receipts.AsQueryable();

            if (societyScope.HasValue)
            {
                query = query.Where(r => r.SocietyId == societyScope.Value);
            }

            var receipt = await query.FirstOrDefaultAsync(r => r.ReceiptId == receiptId && r.IsActive);

            if (receipt == null || string.IsNullOrEmpty(receipt.PdfUrl))
            {
                return null;
            }

            var content = await _blobStorageService.DownloadFileAsync("receipts", receipt.PdfUrl);
            if (content == null)
            {
                return null;
            }

            var fileName = receipt.PdfFileName ?? $"receipt-{receipt.ReceiptNumber}.pdf";
            using var memoryStream = new MemoryStream();
            await content.CopyToAsync(memoryStream);
            return (memoryStream.ToArray(), fileName, "application/pdf");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error downloading receipt: {ReceiptId}", receiptId);
            return null;
        }
    }

    public async Task<ReceiptResponseDto> SendReceiptAsync(SendReceiptDto sendDto, Guid? societyScope = null)
    {
        try
        {
            var query = _context.Receipts
                .Include(r => r.User)
                .Include(r => r.Payment)
                .Include(r => r.Society)
                .AsQueryable();

            if (societyScope.HasValue)
            {
                query = query.Where(r => r.SocietyId == societyScope.Value);
            }

            var receipt = await query.FirstOrDefaultAsync(r => r.ReceiptId == sendDto.ReceiptId && r.IsActive);

            if (receipt == null)
            {
                return new ReceiptResponseDto
                {
                    Success = false,
                    Message = "Receipt not found"
                };
            }

            if (string.IsNullOrEmpty(receipt.PdfUrl))
            {
                return new ReceiptResponseDto
                {
                    Success = false,
                    Message = "Receipt PDF not available"
                };
            }

            await SendReceiptNotificationsAsync(receipt, sendDto.SendEmail, sendDto.SendSms, 
                sendDto.CustomEmail, sendDto.CustomMobile, sendDto.CustomMessage);

            var receiptDto = await MapToReceiptDtoAsync(receipt);

            return new ReceiptResponseDto
            {
                Success = true,
                Message = "Receipt sent successfully",
                Receipt = receiptDto
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending receipt: {ReceiptId}", sendDto.ReceiptId);
            return new ReceiptResponseDto
            {
                Success = false,
                Message = "An error occurred while sending the receipt"
            };
        }
    }

    public async Task<ReceiptStatsDto> GetReceiptStatsAsync(Guid? societyId = null, Guid? userId = null, Guid? societyScope = null)
    {
        try
        {
            var query = _context.Receipts
                .Include(r => r.Payment)
                .Include(r => r.User)
                .Where(r => r.IsActive)
                .AsQueryable();

            // Apply scopes
            if (societyScope.HasValue)
            {
                query = query.Where(r => r.SocietyId == societyScope.Value);
            }
            else if (societyId.HasValue)
            {
                query = query.Where(r => r.SocietyId == societyId.Value);
            }

            if (userId.HasValue)
            {
                query = query.Where(r => r.UserId == userId.Value);
            }

            var totalReceipts = await query.CountAsync();

            var thisMonth = DateTime.UtcNow.Date.AddDays(-DateTime.UtcNow.Day + 1);
            var thisYear = new DateTime(DateTime.UtcNow.Year, 1, 1);

            var receiptsThisMonth = await query.CountAsync(r => r.GeneratedAt >= thisMonth);
            var receiptsThisYear = await query.CountAsync(r => r.GeneratedAt >= thisYear);

            var totalAmount = await query.SumAsync(r => (decimal?)r.Payment.Amount) ?? 0;
            var amountThisMonth = await query
                .Where(r => r.GeneratedAt >= thisMonth)
                .SumAsync(r => (decimal?)r.Payment.Amount) ?? 0;
            var amountThisYear = await query
                .Where(r => r.GeneratedAt >= thisYear)
                .SumAsync(r => (decimal?)r.Payment.Amount) ?? 0;

            var receiptsByPaymentMethod = await query
                .GroupBy(r => r.Payment.PaymentMethod)
                .Select(g => new { Method = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Method, x => x.Count);

            var receiptsByStatus = await query
                .GroupBy(r => r.Status)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Status, x => x.Count);

            var amountByPaymentMethod = await query
                .GroupBy(r => r.Payment.PaymentMethod)
                .Select(g => new { Method = g.Key, Amount = g.Sum(r => (decimal?)r.Payment.Amount) ?? 0 })
                .ToDictionaryAsync(x => x.Method, x => x.Amount);

            var emailsSent = await query.CountAsync(r => r.EmailSent);
            var smssSent = await query.CountAsync(r => r.SmsSent);

            var emailDeliveryRate = totalReceipts > 0 ? (double)emailsSent / totalReceipts * 100 : 0;
            var smsDeliveryRate = totalReceipts > 0 ? (double)smssSent / totalReceipts * 100 : 0;

            var recentReceipts = await query
                .OrderByDescending(r => r.GeneratedAt)
                .Take(5)
                .ToListAsync();

            var largestReceipts = await query
                .OrderByDescending(r => r.Payment.Amount)
                .Take(5)
                .ToListAsync();

            var recentReceiptDtos = new List<ReceiptDto>();
            foreach (var receipt in recentReceipts)
            {
                recentReceiptDtos.Add(await MapToReceiptDtoAsync(receipt));
            }

            var largestReceiptDtos = new List<ReceiptDto>();
            foreach (var receipt in largestReceipts)
            {
                largestReceiptDtos.Add(await MapToReceiptDtoAsync(receipt));
            }

            return new ReceiptStatsDto
            {
                TotalReceipts = totalReceipts,
                ReceiptsThisMonth = receiptsThisMonth,
                ReceiptsThisYear = receiptsThisYear,
                TotalReceiptAmount = totalAmount,
                AmountThisMonth = amountThisMonth,
                AmountThisYear = amountThisYear,
                ReceiptsByPaymentMethod = receiptsByPaymentMethod,
                ReceiptsByStatus = receiptsByStatus,
                AmountByPaymentMethod = amountByPaymentMethod,
                EmailsSent = emailsSent,
                SmssSent = smssSent,
                EmailDeliveryRate = Math.Round(emailDeliveryRate, 2),
                SmsDeliveryRate = Math.Round(smsDeliveryRate, 2),
                RecentReceipts = recentReceiptDtos,
                LargestReceipts = largestReceiptDtos
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting receipt statistics");
            return new ReceiptStatsDto();
        }
    }

    public async Task<ReceiptTemplateDto> GetReceiptTemplateAsync(Guid societyId)
    {
        try
        {
            var template = await _context.ReceiptTemplateConfigurations
                .FirstOrDefaultAsync(t => t.SocietyId == societyId && t.IsDefault && t.IsActive);

            if (template == null)
            {
                // Return default template
                return new ReceiptTemplateDto
                {
                    TemplateName = "Default",
                    HeaderColor = "#2563eb",
                    AccentColor = "#1e40af",
                    FooterText = "Thank you for your payment!",
                    IncludeBillDetails = true,
                    IncludePaymentBreakdown = true
                };
            }

            var customFields = new Dictionary<string, string>();
            if (!string.IsNullOrEmpty(template.CustomFields))
            {
                customFields = JsonSerializer.Deserialize<Dictionary<string, string>>(template.CustomFields) ?? new();
            }

            return new ReceiptTemplateDto
            {
                TemplateName = template.TemplateName,
                LogoUrl = template.LogoUrl ?? string.Empty,
                CompanyName = template.CompanyName ?? string.Empty,
                CompanyAddress = template.CompanyAddress ?? string.Empty,
                CompanyPhone = template.CompanyPhone ?? string.Empty,
                CompanyEmail = template.CompanyEmail ?? string.Empty,
                CompanyWebsite = template.CompanyWebsite ?? string.Empty,
                HeaderColor = template.HeaderColor,
                AccentColor = template.AccentColor,
                FooterText = template.FooterText ?? string.Empty,
                IncludeBillDetails = template.IncludeBillDetails,
                IncludePaymentBreakdown = template.IncludePaymentBreakdown,
                IncludeQrCode = template.IncludeQrCode,
                CustomFields = customFields
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting receipt template for society: {SocietyId}", societyId);
            
            // Return default template on error
            return new ReceiptTemplateDto
            {
                TemplateName = "Default",
                HeaderColor = "#2563eb",
                AccentColor = "#1e40af",
                FooterText = "Thank you for your payment!"
            };
        }
    }

    public async Task<bool> UpdateReceiptTemplateAsync(Guid societyId, ReceiptTemplateDto templateDto, Guid? currentUserId = null)
    {
        try
        {
            var template = await _context.ReceiptTemplateConfigurations
                .FirstOrDefaultAsync(t => t.SocietyId == societyId && t.IsDefault && t.IsActive);

            if (template == null)
            {
                template = new ReceiptTemplateConfiguration
                {
                    ConfigurationId = Guid.NewGuid(),
                    SocietyId = societyId,
                    TemplateName = templateDto.TemplateName,
                    IsDefault = true,
                    CreatedBy = currentUserId,
                    CreatedAt = DateTime.UtcNow
                };

                _context.ReceiptTemplateConfigurations.Add(template);
            }

            template.LogoUrl = templateDto.LogoUrl;
            template.CompanyName = templateDto.CompanyName;
            template.CompanyAddress = templateDto.CompanyAddress;
            template.CompanyPhone = templateDto.CompanyPhone;
            template.CompanyEmail = templateDto.CompanyEmail;
            template.CompanyWebsite = templateDto.CompanyWebsite;
            template.HeaderColor = templateDto.HeaderColor;
            template.AccentColor = templateDto.AccentColor;
            template.FooterText = templateDto.FooterText;
            template.IncludeBillDetails = templateDto.IncludeBillDetails;
            template.IncludePaymentBreakdown = templateDto.IncludePaymentBreakdown;
            template.IncludeQrCode = templateDto.IncludeQrCode;
            template.CustomFields = JsonSerializer.Serialize(templateDto.CustomFields);
            template.UpdatedBy = currentUserId;
            template.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            _logger.LogInformation("Receipt template updated for society: {SocietyId}", societyId);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating receipt template for society: {SocietyId}", societyId);
            return false;
        }
    }

    public async Task<bool> ReceiptExistsAsync(Guid paymentId, Guid? societyScope = null)
    {
        try
        {
            var query = _context.Receipts.AsQueryable();

            if (societyScope.HasValue)
            {
                query = query.Where(r => r.SocietyId == societyScope.Value);
            }

            return await query.AnyAsync(r => r.PaymentId == paymentId && r.IsActive);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking receipt existence for payment: {PaymentId}", paymentId);
            return false;
        }
    }

    public async Task<string> GenerateReceiptNumberAsync(Guid societyId)
    {
        try
        {
            var year = DateTime.UtcNow.Year;
            var month = DateTime.UtcNow.Month;

            // Get the last receipt number for this society this month
            var lastReceipt = await _context.Receipts
                .Where(r => r.SocietyId == societyId && 
                           r.GeneratedAt.Year == year && 
                           r.GeneratedAt.Month == month &&
                           r.IsActive)
                .OrderByDescending(r => r.ReceiptNumber)
                .FirstOrDefaultAsync();

            int nextNumber = 1;
            if (lastReceipt != null)
            {
                // Extract number from last receipt number (format: RCP-YYYY-MM-NNNN)
                var parts = lastReceipt.ReceiptNumber.Split('-');
                if (parts.Length == 4 && int.TryParse(parts[3], out var lastNumber))
                {
                    nextNumber = lastNumber + 1;
                }
            }

            return $"RCP-{year:0000}-{month:00}-{nextNumber:0000}";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating receipt number for society: {SocietyId}", societyId);
            return $"RCP-{DateTime.UtcNow:yyyyMM}-{Guid.NewGuid().ToString("N")[..8].ToUpper()}";
        }
    }

    public async Task AutoGenerateReceiptForPaymentAsync(Guid paymentId)
    {
        try
        {
            // Check if receipt already exists
            if (await ReceiptExistsAsync(paymentId))
            {
                return;
            }

            var generateDto = new GenerateReceiptDto
            {
                PaymentId = paymentId,
                SendEmail = true,
                SendSms = false
            };

            await GenerateReceiptAsync(generateDto);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error auto-generating receipt for payment: {PaymentId}", paymentId);
        }
    }

    // Private helper methods
    private async Task<byte[]> GenerateReceiptPdfAsync(Payment payment, Receipt receipt)
    {
        // For now, generate a simple HTML receipt and convert to PDF later
        // TODO: Install and configure a proper PDF generation library (iText7, QuestPDF, etc.)

        var template = await GetReceiptTemplateAsync(payment.Bill.Unit.SocietyId);

        var htmlContent = GenerateReceiptHtml(payment, receipt, template);

        // Convert HTML to PDF bytes (simplified approach)
        // In production, you would use a proper HTML to PDF converter
        return Encoding.UTF8.GetBytes(htmlContent);
    }

    private string GenerateReceiptHtml(Payment payment, Receipt receipt, ReceiptTemplateDto template)
    {
        var html = new StringBuilder();

        html.AppendLine("<!DOCTYPE html>");
        html.AppendLine("<html>");
        html.AppendLine("<head>");
        html.AppendLine("<meta charset='UTF-8'>");
        html.AppendLine("<title>Payment Receipt</title>");
        html.AppendLine("<style>");
        html.AppendLine("body { font-family: Arial, sans-serif; margin: 20px; }");
        html.AppendLine(".header { text-align: center; border-bottom: 2px solid #333; padding-bottom: 20px; margin-bottom: 20px; }");
        html.AppendLine(".company-name { font-size: 24px; font-weight: bold; color: #2563eb; }");
        html.AppendLine(".receipt-title { font-size: 18px; font-weight: bold; margin: 20px 0; }");
        html.AppendLine(".details { display: table; width: 100%; margin-bottom: 20px; }");
        html.AppendLine(".details-row { display: table-row; }");
        html.AppendLine(".details-label { display: table-cell; font-weight: bold; padding: 5px; width: 30%; }");
        html.AppendLine(".details-value { display: table-cell; padding: 5px; }");
        html.AppendLine(".payment-table { width: 100%; border-collapse: collapse; margin: 20px 0; }");
        html.AppendLine(".payment-table th, .payment-table td { border: 1px solid #ddd; padding: 12px; text-align: left; }");
        html.AppendLine(".payment-table th { background-color: #f2f2f2; }");
        html.AppendLine(".total-row { font-weight: bold; background-color: #f9f9f9; }");
        html.AppendLine(".footer { text-align: center; margin-top: 40px; color: #666; font-size: 12px; }");
        html.AppendLine("</style>");
        html.AppendLine("</head>");
        html.AppendLine("<body>");

        // Header
        html.AppendLine("<div class='header'>");
        html.AppendLine($"<div class='company-name'>{template.CompanyName ?? payment.Bill.Unit.Society.Name}</div>");
        if (!string.IsNullOrEmpty(template.CompanyAddress))
        {
            html.AppendLine($"<div>{template.CompanyAddress}</div>");
        }
        if (!string.IsNullOrEmpty(template.CompanyPhone))
        {
            html.AppendLine($"<div>Phone: {template.CompanyPhone}</div>");
        }
        if (!string.IsNullOrEmpty(template.CompanyEmail))
        {
            html.AppendLine($"<div>Email: {template.CompanyEmail}</div>");
        }
        html.AppendLine("</div>");

        // Receipt Title
        html.AppendLine("<div class='receipt-title'>PAYMENT RECEIPT</div>");

        // Receipt Details
        html.AppendLine("<div class='details'>");
        html.AppendLine($"<div class='details-row'><div class='details-label'>Receipt Number:</div><div class='details-value'>{receipt.ReceiptNumber}</div></div>");
        html.AppendLine($"<div class='details-row'><div class='details-label'>Receipt Date:</div><div class='details-value'>{receipt.GeneratedAt:dd/MM/yyyy}</div></div>");
        html.AppendLine($"<div class='details-row'><div class='details-label'>Payment Method:</div><div class='details-value'>{payment.PaymentMethod}</div></div>");
        html.AppendLine($"<div class='details-row'><div class='details-label'>Transaction ID:</div><div class='details-value'>{payment.GatewayTransactionId}</div></div>");
        html.AppendLine("</div>");

        // Payer Details
        html.AppendLine("<h3>Paid By</h3>");
        html.AppendLine("<div class='details'>");
        html.AppendLine($"<div class='details-row'><div class='details-label'>Name:</div><div class='details-value'>{payment.User.FullName}</div></div>");
        if (!string.IsNullOrEmpty(payment.User.Email))
        {
            html.AppendLine($"<div class='details-row'><div class='details-label'>Email:</div><div class='details-value'>{payment.User.Email}</div></div>");
        }
        if (!string.IsNullOrEmpty(payment.User.Mobile))
        {
            html.AppendLine($"<div class='details-row'><div class='details-label'>Mobile:</div><div class='details-value'>{payment.User.Mobile}</div></div>");
        }
        html.AppendLine("</div>");

        // Property Details
        html.AppendLine("<h3>Property Details</h3>");
        html.AppendLine("<div class='details'>");
        html.AppendLine($"<div class='details-row'><div class='details-label'>Unit:</div><div class='details-value'>{payment.Bill.Unit.UnitNumber}</div></div>");
        if (payment.Bill.Unit.Building != null)
        {
            html.AppendLine($"<div class='details-row'><div class='details-label'>Building:</div><div class='details-value'>{payment.Bill.Unit.Building.Name}</div></div>");
        }
        if (payment.Bill.Unit.Wing != null)
        {
            html.AppendLine($"<div class='details-row'><div class='details-label'>Wing:</div><div class='details-value'>{payment.Bill.Unit.Wing.Name}</div></div>");
        }
        html.AppendLine($"<div class='details-row'><div class='details-label'>Society:</div><div class='details-value'>{payment.Bill.Unit.Society.Name}</div></div>");
        html.AppendLine("</div>");

        // Payment Details
        html.AppendLine("<h3>Payment Details</h3>");
        html.AppendLine("<table class='payment-table'>");
        html.AppendLine("<thead><tr><th>Description</th><th>Amount</th><th>Status</th></tr></thead>");
        html.AppendLine("<tbody>");

        if (template.IncludeBillDetails)
        {
            html.AppendLine($"<tr><td>{payment.Bill.Description ?? "Maintenance Fee"}</td><td>₹{payment.Bill.Amount:N2}</td><td>Paid</td></tr>");

            if (payment.Bill.LateFeeAmount.HasValue && payment.Bill.LateFeeAmount > 0)
            {
                html.AppendLine($"<tr><td>Late Fee</td><td>₹{payment.Bill.LateFeeAmount:N2}</td><td>Paid</td></tr>");
            }
        }

        html.AppendLine($"<tr class='total-row'><td><strong>TOTAL PAID</strong></td><td><strong>₹{payment.Amount:N2}</strong></td><td><strong>COMPLETED</strong></td></tr>");
        html.AppendLine("</tbody>");
        html.AppendLine("</table>");

        // Footer
        html.AppendLine("<div class='footer'>");
        if (!string.IsNullOrEmpty(template.FooterText))
        {
            html.AppendLine($"<p>{template.FooterText}</p>");
        }
        html.AppendLine($"<p>Generated on: {DateTime.UtcNow:dd/MM/yyyy HH:mm} UTC</p>");
        html.AppendLine("</div>");

        html.AppendLine("</body>");
        html.AppendLine("</html>");

        return html.ToString();
    }

    private async Task SendReceiptNotificationsAsync(Receipt receipt, bool sendEmail, bool sendSms, 
        string? customEmail = null, string? customMobile = null, string? customMessage = null)
    {
        try
        {
            var payment = await _context.Payments
                .Include(p => p.User)
                .Include(p => p.Bill)
                    .ThenInclude(b => b.Unit)
                        .ThenInclude(u => u.Society)
                .FirstOrDefaultAsync(p => p.PaymentId == receipt.PaymentId);

            if (payment == null) return;

            if (sendEmail)
            {
                try
                {
                    var emailAddress = customEmail ?? payment.User.Email;
                    if (!string.IsNullOrEmpty(emailAddress))
                    {
                        var subject = $"Payment Receipt - {receipt.ReceiptNumber}";
                        var body = $@"
Dear {payment.User.FullName},

Thank you for your payment. Please find your receipt details below:

Receipt Number: {receipt.ReceiptNumber}
Payment Amount: ₹{payment.Amount:N2}
Payment Method: {payment.PaymentMethod}
Transaction ID: {payment.GatewayTransactionId}
Property: Unit {payment.Bill.Unit.UnitNumber}, {payment.Bill.Unit.Society.Name}

{customMessage}

You can download your receipt using the link in this email.

Best regards,
{payment.Bill.Unit.Society.Name}
                        ";

                        // Get PDF download URL
                        string? attachmentUrl = null;
                        if (!string.IsNullOrEmpty(receipt.PdfUrl))
                        {
                            attachmentUrl = await _blobStorageService.GetFileDownloadUrlAsync(receipt.PdfUrl, TimeSpan.FromHours(24));
                        }

                        await _emailService.SendEmailAsync(emailAddress, subject, body);

                        // Log delivery attempt (simplified since we don't have return values)
                        var emailAttempt = new ReceiptDeliveryAttempt
                        {
                            DeliveryAttemptId = Guid.NewGuid(),
                            ReceiptId = receipt.ReceiptId,
                            DeliveryMethod = "Email",
                            RecipientAddress = emailAddress,
                            AttemptedAt = DateTime.UtcNow,
                            Success = true, // Assume success since no return value
                            Status = "Sent"
                        };

                        _context.ReceiptDeliveryAttempts.Add(emailAttempt);

                        receipt.EmailSent = true;
                        receipt.EmailSentAt = DateTime.UtcNow;
                        receipt.EmailStatus = "Sent";
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error sending receipt email for receipt: {ReceiptId}", receipt.ReceiptId);
                    receipt.EmailStatus = "Failed";
                }
            }

            if (sendSms)
            {
                try
                {
                    var mobileNumber = customMobile ?? payment.User.Mobile;
                    if (!string.IsNullOrEmpty(mobileNumber))
                    {
                        var message = $@"
Payment receipt {receipt.ReceiptNumber}
Amount: ₹{payment.Amount:N2}
Unit: {payment.Bill.Unit.UnitNumber}
Transaction: {payment.GatewayTransactionId}
{customMessage}
                        ";

                        await _smsService.SendSmsAsync(mobileNumber, message);

                        // Log delivery attempt (simplified since we don't have return values)
                        var smsAttempt = new ReceiptDeliveryAttempt
                        {
                            DeliveryAttemptId = Guid.NewGuid(),
                            ReceiptId = receipt.ReceiptId,
                            DeliveryMethod = "SMS",
                            RecipientAddress = mobileNumber,
                            AttemptedAt = DateTime.UtcNow,
                            Success = true, // Assume success since no return value
                            Status = "Sent"
                        };

                        _context.ReceiptDeliveryAttempts.Add(smsAttempt);

                        receipt.SmsSent = true;
                        receipt.SmsSentAt = DateTime.UtcNow;
                        receipt.SmsStatus = "Sent";
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error sending receipt SMS for receipt: {ReceiptId}", receipt.ReceiptId);
                    receipt.SmsStatus = "Failed";
                }
            }

            receipt.UpdatedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending receipt notifications for receipt: {ReceiptId}", receipt.ReceiptId);
        }
    }

    private async Task<ReceiptDto> MapToReceiptDtoAsync(Receipt receipt)
    {
        // Load related data if not already loaded
        if (receipt.Payment == null)
        {
            await _context.Entry(receipt)
                .Reference(r => r.Payment)
                .LoadAsync();
        }

        if (receipt.Bill == null)
        {
            await _context.Entry(receipt)
                .Reference(r => r.Bill)
                .LoadAsync();
        }

        if (receipt.User == null)
        {
            await _context.Entry(receipt)
                .Reference(r => r.User)
                .LoadAsync();
        }

        if (receipt.Unit == null)
        {
            await _context.Entry(receipt)
                .Reference(r => r.Unit)
                .Query()
                .Include(u => u.Building)
                .Include(u => u.Wing)
                .LoadAsync();
        }

        if (receipt.Society == null)
        {
            await _context.Entry(receipt)
                .Reference(r => r.Society)
                .LoadAsync();
        }

        var formattedAddress = FormatUnitAddress(receipt.Unit);
        var timeAgo = GetTimeAgoString(receipt.GeneratedAt);

        var receiptDetails = new ReceiptDetailsDto
        {
            ReceiptNumber = receipt.ReceiptNumber,
            ReceiptDate = receipt.GeneratedAt,
            PaymentMethod = receipt.Payment.PaymentMethod,
            GatewayTransactionId = receipt.Payment.GatewayTransactionId,
            AmountPaid = receipt.Payment.Amount ?? 0,
            Currency = receipt.Payment.Currency,
            PayerName = receipt.User.FullName,
            PayerEmail = receipt.User.Email ?? string.Empty,
            PayerMobile = receipt.User.Mobile ?? string.Empty,
            SocietyName = receipt.Society.Name,
            UnitNumber = receipt.Unit.UnitNumber,
            BuildingName = receipt.Unit.Building?.Name ?? string.Empty,
            WingName = receipt.Unit.Wing?.Name ?? string.Empty,
            FullAddress = formattedAddress,
            BillNumber = receipt.Bill.BillNumber ?? string.Empty,
            BillDate = receipt.Bill.GeneratedAt,
            BillDueDate = receipt.Bill.DueDate,
            BillType = receipt.Bill.BillType ?? "Maintenance",
            BillDescription = receipt.Bill.Description ?? string.Empty,
            BillAmount = receipt.Bill.Amount,
            LateFeeAmount = receipt.Bill.LateFeeAmount,
            TotalBillAmount = receipt.Bill.TotalAmount,
            PaymentBreakdown = new List<PaymentBreakdownItemDto>
            {
                new PaymentBreakdownItemDto
                {
                    Description = receipt.Bill.Description ?? "Maintenance Fee",
                    Amount = receipt.Bill.Amount,
                    Type = "MaintenanceFee"
                }
            }
        };

        if (receipt.Bill.LateFeeAmount.HasValue && receipt.Bill.LateFeeAmount > 0)
        {
            receiptDetails.PaymentBreakdown.Add(new PaymentBreakdownItemDto
            {
                Description = "Late Fee",
                Amount = receipt.Bill.LateFeeAmount.Value,
                Type = "LateFee"
            });
        }

        return new ReceiptDto
        {
            ReceiptId = receipt.ReceiptId,
            ReceiptNumber = receipt.ReceiptNumber,
            PaymentId = receipt.PaymentId,
            BillId = receipt.BillId,
            SocietyId = receipt.SocietyId,
            UserId = receipt.UserId,
            UnitId = receipt.UnitId,
            GeneratedAt = receipt.GeneratedAt,
            Status = receipt.Status,
            PdfUrl = receipt.PdfUrl ?? string.Empty,
            PdfFileName = receipt.PdfFileName ?? string.Empty,
            PdfFileSize = receipt.PdfFileSize,
            EmailSent = receipt.EmailSent,
            SmsSent = receipt.SmsSent,
            EmailSentAt = receipt.EmailSentAt,
            SmsSentAt = receipt.SmsSentAt,
            Notes = receipt.Notes,
            CreatedAt = receipt.CreatedAt,
            UpdatedAt = receipt.UpdatedAt,
            SocietyName = receipt.Society.Name,
            UserFullName = receipt.User.FullName,
            UserEmail = receipt.User.Email ?? string.Empty,
            UserMobile = receipt.User.Mobile ?? string.Empty,
            UnitNumber = receipt.Unit.UnitNumber,
            PaymentMethod = receipt.Payment.PaymentMethod,
            PaymentAmount = receipt.Payment.Amount ?? 0,
            BillDescription = receipt.Bill.Description ?? string.Empty,
            FormattedAddress = formattedAddress,
            TimeAgo = timeAgo,
            ReceiptDetails = receiptDetails
        };
    }

    private static string FormatUnitAddress(Unit unit)
    {
        var parts = new List<string>();

        if (!string.IsNullOrEmpty(unit.UnitNumber))
            parts.Add($"Unit {unit.UnitNumber}");

        if (unit.Wing != null)
            parts.Add(unit.Wing.Name);

        if (unit.Building != null)
            parts.Add(unit.Building.Name);

        return string.Join(", ", parts);
    }

    private static string GetTimeAgoString(DateTime dateTime)
    {
        var timeSpan = DateTime.UtcNow - dateTime;

        if (timeSpan.TotalDays >= 365)
            return $"{(int)(timeSpan.TotalDays / 365)} year{((int)(timeSpan.TotalDays / 365) == 1 ? "" : "s")} ago";

        if (timeSpan.TotalDays >= 30)
            return $"{(int)(timeSpan.TotalDays / 30)} month{((int)(timeSpan.TotalDays / 30) == 1 ? "" : "s")} ago";

        if (timeSpan.TotalDays >= 1)
            return $"{(int)timeSpan.TotalDays} day{((int)timeSpan.TotalDays == 1 ? "" : "s")} ago";

        if (timeSpan.TotalHours >= 1)
            return $"{(int)timeSpan.TotalHours} hour{((int)timeSpan.TotalHours == 1 ? "" : "s")} ago";

        if (timeSpan.TotalMinutes >= 1)
            return $"{(int)timeSpan.TotalMinutes} minute{((int)timeSpan.TotalMinutes == 1 ? "" : "s")} ago";

        return "Just now";
    }
}