using Microsoft.EntityFrameworkCore;
using Society_Management.Data;
using Society_Management.Models.Entities;
using Society_Management.Services;

namespace Society_Management.BackgroundServices;

/// <summary>
/// Background service for automated receipt generation when payments are completed
/// </summary>
public class AutoReceiptGenerationService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<AutoReceiptGenerationService> _logger;
    private readonly TimeSpan _processingInterval = TimeSpan.FromMinutes(2);

    public AutoReceiptGenerationService(
        IServiceProvider serviceProvider,
        ILogger<AutoReceiptGenerationService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Auto Receipt Generation Service started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessPendingReceiptsAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in auto receipt generation service");
            }

            try
            {
                await Task.Delay(_processingInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }

        _logger.LogInformation("Auto Receipt Generation Service stopped");
    }

    private async Task ProcessPendingReceiptsAsync(CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<SocietyManagementDbContext>();
        var receiptService = scope.ServiceProvider.GetRequiredService<IReceiptGenerationService>();

        try
        {
            // Find payments that are successful but don't have receipts yet
            // Look back 24 hours to catch any missed payments
            var cutoffTime = DateTime.UtcNow.AddHours(-24);
            
            var paymentsNeedingReceipts = await context.Payments
                .Include(p => p.Bill)
                    .ThenInclude(b => b.Unit)
                        .ThenInclude(u => u.Society)
                .Where(p => (p.PaymentStatus == "Success" || p.PaymentStatus == "Completed") &&
                           p.CompletedAt.HasValue &&
                           p.CompletedAt >= cutoffTime &&
                           !context.Receipts.Any(r => r.PaymentId == p.PaymentId && r.IsActive))
                .OrderBy(p => p.CompletedAt)
                .Take(50) // Process in batches to avoid overwhelming the system
                .ToListAsync(cancellationToken);

            if (!paymentsNeedingReceipts.Any())
            {
                _logger.LogDebug("No payments requiring receipt generation found");
                return;
            }

            _logger.LogInformation("Found {Count} payments requiring receipt generation", paymentsNeedingReceipts.Count);

            var successCount = 0;
            var failCount = 0;

            // Process each payment
            foreach (var payment in paymentsNeedingReceipts)
            {
                if (cancellationToken.IsCancellationRequested)
                    break;

                try
                {
                    _logger.LogDebug("Generating receipt for payment: {PaymentId}", payment.PaymentId);

                    // Generate receipt automatically
                    await receiptService.AutoGenerateReceiptForPaymentAsync(payment.PaymentId);

                    successCount++;

                    // Add a small delay between receipts to avoid overwhelming external services
                    await Task.Delay(1000, cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to generate receipt for payment: {PaymentId}", payment.PaymentId);
                    failCount++;
                }
            }

            _logger.LogInformation("Receipt generation batch completed: {SuccessCount} successful, {FailCount} failed", 
                successCount, failCount);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing pending receipts");
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Auto Receipt Generation Service is stopping");
        await base.StopAsync(cancellationToken);
    }
}

/// <summary>
/// Background service for cleaning up old receipt files and failed generation attempts
/// </summary>
public class ReceiptCleanupService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<ReceiptCleanupService> _logger;
    private readonly TimeSpan _processingInterval = TimeSpan.FromHours(6); // Run every 6 hours

    public ReceiptCleanupService(
        IServiceProvider serviceProvider,
        ILogger<ReceiptCleanupService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Receipt Cleanup Service started");

        // Wait a bit after startup before first run
        await Task.Delay(TimeSpan.FromMinutes(10), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CleanupReceiptsAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in receipt cleanup service");
            }

            try
            {
                await Task.Delay(_processingInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }

        _logger.LogInformation("Receipt Cleanup Service stopped");
    }

    private async Task CleanupReceiptsAsync(CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<SocietyManagementDbContext>();
        var blobService = scope.ServiceProvider.GetRequiredService<IBlobStorageService>();

        try
        {
            // Clean up failed receipt generation attempts older than 7 days
            var failedReceiptsCutoff = DateTime.UtcNow.AddDays(-7);
            
            var failedReceipts = await context.Receipts
                .Where(r => r.Status == "Failed" && 
                           r.CreatedAt < failedReceiptsCutoff &&
                           r.IsActive)
                .ToListAsync(cancellationToken);

            var cleanedFailed = 0;
            foreach (var receipt in failedReceipts)
            {
                if (cancellationToken.IsCancellationRequested)
                    break;

                try
                {
                    receipt.IsActive = false;
                    receipt.UpdatedAt = DateTime.UtcNow;
                    cleanedFailed++;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to clean up failed receipt: {ReceiptId}", receipt.ReceiptId);
                }
            }

            // Clean up old delivery attempts older than 30 days
            var deliveryAttemptsCutoff = DateTime.UtcNow.AddDays(-30);
            
            var oldDeliveryAttempts = await context.ReceiptDeliveryAttempts
                .Where(rda => rda.AttemptedAt < deliveryAttemptsCutoff)
                .ToListAsync(cancellationToken);

            context.ReceiptDeliveryAttempts.RemoveRange(oldDeliveryAttempts);

            // Clean up orphaned receipt files (receipts that are inactive)
            var orphanedReceipts = await context.Receipts
                .Where(r => !r.IsActive && 
                           !string.IsNullOrEmpty(r.PdfUrl) &&
                           r.UpdatedAt < failedReceiptsCutoff)
                .ToListAsync(cancellationToken);

            var cleanedBlobs = 0;
            foreach (var receipt in orphanedReceipts)
            {
                if (cancellationToken.IsCancellationRequested)
                    break;

                try
                {
                    if (!string.IsNullOrEmpty(receipt.PdfUrl))
                    {
                        await blobService.DeleteFileAsync("receipts", receipt.PdfUrl);
                        receipt.PdfUrl = null;
                        receipt.PdfFileName = null;
                        receipt.PdfFileSize = null;
                        cleanedBlobs++;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to delete receipt blob for receipt: {ReceiptId}", receipt.ReceiptId);
                }
            }

            // Retry failed receipt generations that are less than 24 hours old
            var retryReceipts = await context.Receipts
                .Where(r => r.Status == "Failed" && 
                           r.GenerationAttempts < 3 &&
                           r.UpdatedAt >= DateTime.UtcNow.AddHours(-24) &&
                           r.IsActive)
                .ToListAsync(cancellationToken);

            var retriedCount = 0;
            if (retryReceipts.Any())
            {
                var receiptService = scope.ServiceProvider.GetRequiredService<IReceiptGenerationService>();
                
                foreach (var receipt in retryReceipts)
                {
                    if (cancellationToken.IsCancellationRequested)
                        break;

                    try
                    {
                        await receiptService.RegenerateReceiptAsync(receipt.ReceiptId);
                        retriedCount++;
                        
                        // Add delay to avoid overwhelming the system
                        await Task.Delay(2000, cancellationToken);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Failed to retry receipt generation: {ReceiptId}", receipt.ReceiptId);
                    }
                }
            }

            // Save all changes
            await context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation("Receipt cleanup completed: {CleanedFailed} failed receipts cleaned, " +
                                 "{CleanedBlobs} blob files deleted, {DeliveryAttempts} old delivery attempts removed, " +
                                 "{RetriedCount} receipts retried",
                cleanedFailed, cleanedBlobs, oldDeliveryAttempts.Count, retriedCount);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during receipt cleanup");
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Receipt Cleanup Service is stopping");
        await base.StopAsync(cancellationToken);
    }
}

/// <summary>
/// Background service for processing receipt delivery retries
/// </summary>
public class ReceiptDeliveryRetryService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<ReceiptDeliveryRetryService> _logger;
    private readonly TimeSpan _processingInterval = TimeSpan.FromMinutes(30);

    public ReceiptDeliveryRetryService(
        IServiceProvider serviceProvider,
        ILogger<ReceiptDeliveryRetryService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Receipt Delivery Retry Service started");

        // Wait before first run
        await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessDeliveryRetriesAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in receipt delivery retry service");
            }

            try
            {
                await Task.Delay(_processingInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }

        _logger.LogInformation("Receipt Delivery Retry Service stopped");
    }

    private async Task ProcessDeliveryRetriesAsync(CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<SocietyManagementDbContext>();

        try
        {
            // Find receipts that failed email/SMS delivery and can be retried
            var retryTime = DateTime.UtcNow.AddHours(-1); // Wait at least 1 hour between retry attempts
            
            var receiptsForRetry = await context.Receipts
                .Include(r => r.DeliveryAttempts)
                .Include(r => r.User)
                .Where(r => r.IsActive && 
                           r.Status == "Generated" &&
                           (!r.EmailSent || !r.SmsSent) &&
                           r.DeliveryAttempts
                               .Where(da => !da.Success)
                               .GroupBy(da => da.DeliveryMethod)
                               .Any(g => g.Count() < 3 && // Maximum 3 attempts per method
                                       g.Max(da => da.AttemptedAt) < retryTime))
                .Take(20) // Process in small batches
                .ToListAsync(cancellationToken);

            if (!receiptsForRetry.Any())
            {
                _logger.LogDebug("No receipts requiring delivery retry found");
                return;
            }

            _logger.LogInformation("Found {Count} receipts requiring delivery retry", receiptsForRetry.Count);

            var receiptService = scope.ServiceProvider.GetRequiredService<IReceiptGenerationService>();

            foreach (var receipt in receiptsForRetry)
            {
                if (cancellationToken.IsCancellationRequested)
                    break;

                try
                {
                    // Check which delivery methods need retry
                    var emailAttempts = receipt.DeliveryAttempts
                        .Where(da => da.DeliveryMethod == "Email")
                        .OrderByDescending(da => da.AttemptedAt)
                        .ToList();

                    var smsAttempts = receipt.DeliveryAttempts
                        .Where(da => da.DeliveryMethod == "SMS")
                        .OrderByDescending(da => da.AttemptedAt)
                        .ToList();

                    var needEmailRetry = !receipt.EmailSent && 
                                        emailAttempts.Count < 3 && 
                                        (emailAttempts.Count == 0 || emailAttempts.First().AttemptedAt < retryTime);

                    var needSmsRetry = !receipt.SmsSent && 
                                      smsAttempts.Count < 3 && 
                                      (smsAttempts.Count == 0 || smsAttempts.First().AttemptedAt < retryTime);

                    if (needEmailRetry || needSmsRetry)
                    {
                        var sendDto = new Models.DTOs.Receipt.SendReceiptDto
                        {
                            ReceiptId = receipt.ReceiptId,
                            SendEmail = needEmailRetry,
                            SendSms = needSmsRetry
                        };

                        await receiptService.SendReceiptAsync(sendDto);
                        
                        _logger.LogInformation("Retried receipt delivery for receipt: {ReceiptId} (Email: {Email}, SMS: {Sms})", 
                            receipt.ReceiptId, needEmailRetry, needSmsRetry);

                        // Add delay to avoid overwhelming notification services
                        await Task.Delay(3000, cancellationToken);
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to retry receipt delivery for receipt: {ReceiptId}", receipt.ReceiptId);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing receipt delivery retries");
        }
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Receipt Delivery Retry Service is stopping");
        await base.StopAsync(cancellationToken);
    }
}