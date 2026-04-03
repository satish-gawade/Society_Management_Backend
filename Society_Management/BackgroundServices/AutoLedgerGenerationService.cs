using Society_Management.Services;
using Society_Management.Data;
using Microsoft.EntityFrameworkCore;

namespace Society_Management.BackgroundServices;

/// <summary>
/// Background service to automatically create ledger entries for bills, payments, and late fees
/// </summary>
public class AutoLedgerGenerationService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<AutoLedgerGenerationService> _logger;
    private readonly TimeSpan _processingInterval = TimeSpan.FromMinutes(5); // Run every 5 minutes

    public AutoLedgerGenerationService(IServiceProvider serviceProvider, ILogger<AutoLedgerGenerationService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Auto Ledger Generation Service starting");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessPendingLedgerEntries();
                await Task.Delay(_processingInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                // Expected when cancellation is requested
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in Auto Ledger Generation Service");
                
                // Wait a bit longer before retrying on error
                await Task.Delay(TimeSpan.FromMinutes(10), stoppingToken);
            }
        }

        _logger.LogInformation("Auto Ledger Generation Service stopping");
    }

    private async Task ProcessPendingLedgerEntries()
    {
        using var scope = _serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<SocietyManagementDbContext>();
        var ledgerService = scope.ServiceProvider.GetRequiredService<IUnitLedgerService>();

        try
        {
            // Process bills without ledger entries
            await ProcessPendingBillEntries(context, ledgerService);

            // Process payments without ledger entries
            await ProcessPendingPaymentEntries(context, ledgerService);

            // Process late fees without ledger entries
            await ProcessPendingLateFeeEntries(context, ledgerService);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing pending ledger entries");
        }
    }

    private async Task ProcessPendingBillEntries(SocietyManagementDbContext context, IUnitLedgerService ledgerService)
    {
        try
        {
            // Find bills that don't have ledger entries yet
            var billsWithoutLedger = await context.Bills
                .Where(b => b.UnitId != null && 
                           !context.UnitLedgers.Any(l => l.BillId == b.BillId))
                .Take(50) // Process in batches
                .ToListAsync();

            if (!billsWithoutLedger.Any())
                return;

            _logger.LogInformation("Processing {Count} bills for ledger entry creation", billsWithoutLedger.Count);

            foreach (var bill in billsWithoutLedger)
            {
                try
                {
                    await ledgerService.CreateBillLedgerEntryAsync(bill.BillId, null);
                    _logger.LogDebug("Created ledger entry for bill: {BillId}", bill.BillId);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to create ledger entry for bill: {BillId}", bill.BillId);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing pending bill entries");
        }
    }

    private async Task ProcessPendingPaymentEntries(SocietyManagementDbContext context, IUnitLedgerService ledgerService)
    {
        try
        {
            // Find completed payments that don't have ledger entries yet
            var paymentsWithoutLedger = await context.Payments
                .Include(p => p.Bill)
                .Where(p => p.PaymentStatus == "Completed" && 
                           p.Bill != null &&
                           p.Bill.UnitId != null &&
                           !context.UnitLedgers.Any(l => l.PaymentId == p.PaymentId))
                .Take(50) // Process in batches
                .ToListAsync();

            if (!paymentsWithoutLedger.Any())
                return;

            _logger.LogInformation("Processing {Count} payments for ledger entry creation", paymentsWithoutLedger.Count);

            foreach (var payment in paymentsWithoutLedger)
            {
                try
                {
                    await ledgerService.CreatePaymentLedgerEntryAsync(payment.PaymentId, null);
                    _logger.LogDebug("Created ledger entry for payment: {PaymentId}", payment.PaymentId);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to create ledger entry for payment: {PaymentId}", payment.PaymentId);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing pending payment entries");
        }
    }

    private async Task ProcessPendingLateFeeEntries(SocietyManagementDbContext context, IUnitLedgerService ledgerService)
    {
        try
        {
            // Find late fees that don't have ledger entries yet
            var lateFeesWithoutLedger = await context.LateFeeHistories
                .Include(lf => lf.Bill)
                .Where(lf => lf.Bill != null &&
                            lf.Bill.UnitId != null &&
                            !context.UnitLedgers.Any(l => l.LateFeeHistoryId == lf.HistoryId))
                .Take(50) // Process in batches
                .ToListAsync();

            if (!lateFeesWithoutLedger.Any())
                return;

            _logger.LogInformation("Processing {Count} late fees for ledger entry creation", lateFeesWithoutLedger.Count);

            foreach (var lateFee in lateFeesWithoutLedger)
            {
                try
                {
                    await ledgerService.CreateLateFeeLedgerEntryAsync(lateFee.HistoryId, null);
                    _logger.LogDebug("Created ledger entry for late fee: {HistoryId}", lateFee.HistoryId);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to create ledger entry for late fee: {HistoryId}", lateFee.HistoryId);
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing pending late fee entries");
        }
    }
}