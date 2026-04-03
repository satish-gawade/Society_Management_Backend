using Microsoft.EntityFrameworkCore;
using Society_Management.Data;
using Society_Management.Models.Entities;
using Society_Management.Models.DTOs.Ledger;
using System.Globalization;

namespace Society_Management.Services;

public interface IUnitLedgerService
{
    // Ledger Entry Operations
    Task<LedgerResponseDto> CreateLedgerEntryAsync(CreateLedgerEntryDto createDto, Guid? currentUserId = null, Guid? societyScope = null);
    Task<LedgerResponseDto> GetLedgerEntryAsync(Guid ledgerId, Guid? societyScope = null);
    Task<LedgerResponseDto> GetUnitLedgerAsync(Guid unitId, LedgerSearchDto searchDto, Guid? societyScope = null);
    Task<LedgerResponseDto> SearchLedgerAsync(LedgerSearchDto searchDto, Guid? societyScope = null);
    Task<LedgerResponseDto> ReverseLedgerEntryAsync(Guid ledgerId, string reason, Guid? currentUserId = null, Guid? societyScope = null);

    // Adjustment Operations
    Task<AdjustmentResponseDto> CreateAdjustmentAsync(CreateAdjustmentDto createDto, Guid? currentUserId = null, Guid? societyScope = null);
    Task<AdjustmentResponseDto> ApproveAdjustmentAsync(ApproveAdjustmentDto approveDto, Guid? currentUserId = null, Guid? societyScope = null);
    Task<AdjustmentResponseDto> GetPendingAdjustmentsAsync(Guid? societyId = null, Guid? societyScope = null);

    // Statement and Reports
    Task<UnitLedgerStatementDto> GenerateStatementAsync(Guid unitId, DateTime fromDate, DateTime toDate, Guid? societyScope = null);
    Task<LedgerSummaryDto> GetLedgerSummaryAsync(Guid unitId, Guid? societyScope = null);
    Task<LedgerBalanceDto> GetLedgerBalanceAsync(Guid unitId, Guid? societyScope = null);
    Task<LedgerStatsDto> GetLedgerStatsAsync(Guid? societyId = null, Guid? societyScope = null);

    // Bulk Operations
    Task<BulkLedgerResponseDto> BulkCreateEntriesAsync(BulkLedgerOperationDto bulkDto, Guid? currentUserId = null, Guid? societyScope = null);

    // Auto Entry Creation (called from other services)
    Task CreateBillLedgerEntryAsync(Guid billId, Guid? currentUserId = null);
    Task CreatePaymentLedgerEntryAsync(Guid paymentId, Guid? currentUserId = null);
    Task CreateLateFeeLedgerEntryAsync(Guid lateFeeHistoryId, Guid? currentUserId = null);

    // Balance Management
    Task<bool> RecalculateUnitBalanceAsync(Guid unitId, Guid? currentUserId = null);
    Task<LedgerReconciliationDto> ReconcileUnitLedgerAsync(Guid unitId, Guid? societyScope = null);

    // Utility Methods
    Task<bool> UnitHasLedgerEntriesAsync(Guid unitId);
    Task<decimal> GetUnitCurrentBalanceAsync(Guid unitId);
}

public class UnitLedgerService : IUnitLedgerService
{
    private readonly SocietyManagementDbContext _context;
    private readonly ILogger<UnitLedgerService> _logger;

    public UnitLedgerService(SocietyManagementDbContext context, ILogger<UnitLedgerService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<LedgerResponseDto> CreateLedgerEntryAsync(CreateLedgerEntryDto createDto, Guid? currentUserId = null, Guid? societyScope = null)
    {
        try
        {
            // Verify unit exists and access
            var unit = await _context.Units
                .Include(u => u.Society)
                .FirstOrDefaultAsync(u => u.UnitId == createDto.UnitId && 
                    (!societyScope.HasValue || u.SocietyId == societyScope));

            if (unit == null)
            {
                return new LedgerResponseDto
                {
                    Success = false,
                    Message = "Unit not found or access denied"
                };
            }

            // Validate entry type
            if (createDto.EntryType != "Debit" && createDto.EntryType != "Credit")
            {
                return new LedgerResponseDto
                {
                    Success = false,
                    Message = "Entry type must be 'Debit' or 'Credit'"
                };
            }

            // Check if approval is required
            if (createDto.RequireApproval)
            {
                // Create adjustment entry instead
                var adjustmentDto = new CreateAdjustmentDto
                {
                    UnitId = createDto.UnitId,
                    AdjustmentType = createDto.EntryType,
                    Amount = createDto.Amount,
                    Reason = createDto.Description,
                    Description = createDto.Notes,
                    AdjustmentDate = createDto.TransactionDate
                };

                var adjustmentResult = await CreateAdjustmentAsync(adjustmentDto, currentUserId, societyScope);
                
                return new LedgerResponseDto
                {
                    Success = adjustmentResult.Success,
                    Message = adjustmentResult.Success ? 
                        "Adjustment created and pending approval" : 
                        adjustmentResult.Message
                };
            }

            // Get current balance
            var currentBalance = await GetCurrentBalanceAsync(createDto.UnitId);

            // Calculate new running balance
            var newBalance = createDto.EntryType == "Debit" 
                ? currentBalance - createDto.Amount 
                : currentBalance + createDto.Amount;

            // Create ledger entry
            var ledgerEntry = new UnitLedger
            {
                LedgerId = Guid.NewGuid(),
                UnitId = createDto.UnitId,
                SocietyId = unit.SocietyId,
                TransactionType = "Manual",
                EntryType = createDto.EntryType,
                Amount = createDto.Amount,
                RunningBalance = newBalance,
                Description = createDto.Description,
                Mode = "Manual",
                ReferenceNumber = createDto.ReferenceNumber,
                Notes = createDto.Notes,
                TransactionDate = createDto.TransactionDate ?? DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = currentUserId
            };

            _context.UnitLedgers.Add(ledgerEntry);

            // Update balance record
            await UpdateBalanceRecordAsync(createDto.UnitId, ledgerEntry);

            await _context.SaveChangesAsync();

            _logger.LogInformation("Manual ledger entry created: {LedgerId} for unit: {UnitId}", 
                ledgerEntry.LedgerId, createDto.UnitId);

            // Retrieve created entry with details
            var createdEntry = await GetLedgerWithDetailsAsync(ledgerEntry.LedgerId);
            var entryDto = MapToLedgerEntryDto(createdEntry!);

            return new LedgerResponseDto
            {
                Success = true,
                Message = "Ledger entry created successfully",
                Entry = entryDto
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating ledger entry for unit: {UnitId}", createDto.UnitId);
            return new LedgerResponseDto
            {
                Success = false,
                Message = "An error occurred while creating ledger entry"
            };
        }
    }

    public async Task<LedgerResponseDto> GetLedgerEntryAsync(Guid ledgerId, Guid? societyScope = null)
    {
        try
        {
            var query = _context.UnitLedgers
                .Include(l => l.Unit)
                .Include(l => l.Society)
                .Include(l => l.Bill)
                .Include(l => l.Payment)
                .Include(l => l.LateFeeHistory)
                .Include(l => l.CreatedByUser)
                .AsQueryable();

            if (societyScope.HasValue)
            {
                query = query.Where(l => l.SocietyId == societyScope.Value);
            }

            var ledgerEntry = await query.FirstOrDefaultAsync(l => l.LedgerId == ledgerId);

            if (ledgerEntry == null)
            {
                return new LedgerResponseDto
                {
                    Success = false,
                    Message = "Ledger entry not found"
                };
            }

            var entryDto = MapToLedgerEntryDto(ledgerEntry);

            return new LedgerResponseDto
            {
                Success = true,
                Message = "Ledger entry retrieved successfully",
                Entry = entryDto
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting ledger entry: {LedgerId}", ledgerId);
            return new LedgerResponseDto
            {
                Success = false,
                Message = "An error occurred while retrieving ledger entry"
            };
        }
    }

    public async Task<LedgerResponseDto> GetUnitLedgerAsync(Guid unitId, LedgerSearchDto searchDto, Guid? societyScope = null)
    {
        try
        {
            // Verify unit access
            var unitExists = await _context.Units
                .AnyAsync(u => u.UnitId == unitId && (!societyScope.HasValue || u.SocietyId == societyScope));

            if (!unitExists)
            {
                return new LedgerResponseDto
                {
                    Success = false,
                    Message = "Unit not found or access denied"
                };
            }

            // Set unit filter
            searchDto.UnitId = unitId;

            return await SearchLedgerAsync(searchDto, societyScope);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting unit ledger: {UnitId}", unitId);
            return new LedgerResponseDto
            {
                Success = false,
                Message = "An error occurred while retrieving unit ledger"
            };
        }
    }

    public async Task<LedgerResponseDto> SearchLedgerAsync(LedgerSearchDto searchDto, Guid? societyScope = null)
    {
        try
        {
            // Validate page size
            if (searchDto.PageSize > 100) searchDto.PageSize = 100;
            if (searchDto.PageSize < 1) searchDto.PageSize = 20;
            if (searchDto.Page < 1) searchDto.Page = 1;

            var query = _context.UnitLedgers
                .Include(l => l.Unit)
                .Include(l => l.Society)
                .Include(l => l.Bill)
                .Include(l => l.Payment)
                .Include(l => l.LateFeeHistory)
                .Include(l => l.CreatedByUser)
                .AsQueryable();

            // Apply society scope
            if (societyScope.HasValue)
            {
                query = query.Where(l => l.SocietyId == societyScope.Value);
            }
            else if (searchDto.SocietyId.HasValue)
            {
                query = query.Where(l => l.SocietyId == searchDto.SocietyId.Value);
            }

            // Apply filters
            if (searchDto.UnitId.HasValue)
            {
                query = query.Where(l => l.UnitId == searchDto.UnitId.Value);
            }

            if (!string.IsNullOrEmpty(searchDto.TransactionType))
            {
                query = query.Where(l => l.TransactionType == searchDto.TransactionType);
            }

            if (!string.IsNullOrEmpty(searchDto.EntryType))
            {
                query = query.Where(l => l.EntryType == searchDto.EntryType);
            }

            if (!string.IsNullOrEmpty(searchDto.Mode))
            {
                query = query.Where(l => l.Mode == searchDto.Mode);
            }

            if (searchDto.MinAmount.HasValue)
            {
                query = query.Where(l => l.Amount >= searchDto.MinAmount.Value);
            }

            if (searchDto.MaxAmount.HasValue)
            {
                query = query.Where(l => l.Amount <= searchDto.MaxAmount.Value);
            }

            if (searchDto.FromDate.HasValue)
            {
                query = query.Where(l => l.TransactionDate >= searchDto.FromDate.Value);
            }

            if (searchDto.ToDate.HasValue)
            {
                query = query.Where(l => l.TransactionDate <= searchDto.ToDate.Value);
            }

            if (searchDto.BillId.HasValue)
            {
                query = query.Where(l => l.BillId == searchDto.BillId.Value);
            }

            if (searchDto.PaymentId.HasValue)
            {
                query = query.Where(l => l.PaymentId == searchDto.PaymentId.Value);
            }

            if (!string.IsNullOrEmpty(searchDto.ReferenceNumber))
            {
                query = query.Where(l => l.ReferenceNumber != null && l.ReferenceNumber.Contains(searchDto.ReferenceNumber));
            }

            if (!string.IsNullOrEmpty(searchDto.SearchText))
            {
                query = query.Where(l => l.Description.Contains(searchDto.SearchText) ||
                                       (l.Notes != null && l.Notes.Contains(searchDto.SearchText)) ||
                                       (l.ReferenceNumber != null && l.ReferenceNumber.Contains(searchDto.SearchText)));
            }

            if (!searchDto.IncludeReversed)
            {
                query = query.Where(l => !l.IsReversed);
            }

            // Get total count
            var totalRecords = await query.CountAsync();
            var totalPages = (int)Math.Ceiling((double)totalRecords / searchDto.PageSize);

            // Apply sorting
            query = searchDto.SortBy.ToLower() switch
            {
                "transactiondate" => searchDto.SortDescending 
                    ? query.OrderByDescending(l => l.TransactionDate)
                    : query.OrderBy(l => l.TransactionDate),
                "amount" => searchDto.SortDescending 
                    ? query.OrderByDescending(l => l.Amount)
                    : query.OrderBy(l => l.Amount),
                "runningbalance" => searchDto.SortDescending 
                    ? query.OrderByDescending(l => l.RunningBalance)
                    : query.OrderBy(l => l.RunningBalance),
                "transactiontype" => searchDto.SortDescending 
                    ? query.OrderByDescending(l => l.TransactionType)
                    : query.OrderBy(l => l.TransactionType),
                "entrytype" => searchDto.SortDescending 
                    ? query.OrderByDescending(l => l.EntryType)
                    : query.OrderBy(l => l.EntryType),
                _ => searchDto.SortDescending 
                    ? query.OrderByDescending(l => l.CreatedAt)
                    : query.OrderBy(l => l.CreatedAt)
            };

            // Apply pagination
            var entries = await query
                .Skip((searchDto.Page - 1) * searchDto.PageSize)
                .Take(searchDto.PageSize)
                .ToListAsync();

            var entryDtos = entries.Select(MapToLedgerEntryDto).ToList();

            return new LedgerResponseDto
            {
                Success = true,
                Message = $"Retrieved {entryDtos.Count} ledger entries",
                Entries = entryDtos,
                Page = searchDto.Page,
                PageSize = searchDto.PageSize,
                TotalRecords = totalRecords,
                TotalPages = totalPages
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching ledger entries");
            return new LedgerResponseDto
            {
                Success = false,
                Message = "An error occurred while searching ledger entries"
            };
        }
    }

    public async Task<UnitLedgerStatementDto> GenerateStatementAsync(Guid unitId, DateTime fromDate, DateTime toDate, Guid? societyScope = null)
    {
        try
        {
            // Verify unit exists and get details
            var unit = await _context.Units
                .Include(u => u.Society)
                .Include(u => u.PrimaryOwner)
                .FirstOrDefaultAsync(u => u.UnitId == unitId && (!societyScope.HasValue || u.SocietyId == societyScope));

            if (unit == null)
            {
                return new UnitLedgerStatementDto();
            }

            // Get opening balance (balance at start of period)
            var openingBalance = await GetBalanceAtDateAsync(unitId, fromDate.AddDays(-1));

            // Get transactions in period
            var transactions = await _context.UnitLedgers
                .Include(l => l.Bill)
                .Include(l => l.Payment)
                .Include(l => l.LateFeeHistory)
                .Include(l => l.CreatedByUser)
                .Where(l => l.UnitId == unitId && 
                           l.TransactionDate >= fromDate && 
                           l.TransactionDate <= toDate &&
                           !l.IsReversed)
                .OrderBy(l => l.TransactionDate)
                .ThenBy(l => l.CreatedAt)
                .ToListAsync();

            var transactionDtos = transactions.Select(MapToLedgerEntryDto).ToList();

            // Calculate totals
            var totalDebits = transactions.Where(t => t.EntryType == "Debit").Sum(t => t.Amount);
            var totalCredits = transactions.Where(t => t.EntryType == "Credit").Sum(t => t.Amount);
            var closingBalance = openingBalance + totalCredits - totalDebits;

            // Get summary
            var summary = await GetLedgerSummaryAsync(unitId, societyScope);

            var statement = new UnitLedgerStatementDto
            {
                UnitId = unitId,
                UnitNumber = unit.UnitNumber,
                SocietyName = unit.Society.Name,
                OwnerName = unit.PrimaryOwner?.FullName ?? "Not Assigned",
                StatementDate = DateTime.UtcNow,
                FromDate = fromDate,
                ToDate = toDate,
                OpeningBalance = openingBalance,
                ClosingBalance = closingBalance,
                TotalDebits = totalDebits,
                TotalCredits = totalCredits,
                TotalTransactions = transactions.Count,
                Transactions = transactionDtos,
                Summary = summary ?? new LedgerSummaryDto()
            };

            return statement;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating ledger statement for unit: {UnitId}", unitId);
            return new UnitLedgerStatementDto();
        }
    }

    public async Task CreateBillLedgerEntryAsync(Guid billId, Guid? currentUserId = null)
    {
        try
        {
            var bill = await _context.Bills
                .Include(b => b.Unit)
                .FirstOrDefaultAsync(b => b.BillId == billId);

            if (bill == null || bill.UnitId == null)
            {
                _logger.LogWarning("Bill not found or has no unit: {BillId}", billId);
                return;
            }

            // Check if entry already exists
            var existingEntry = await _context.UnitLedgers
                .AnyAsync(l => l.BillId == billId);

            if (existingEntry)
            {
                _logger.LogDebug("Ledger entry already exists for bill: {BillId}", billId);
                return;
            }

            var currentBalance = await GetCurrentBalanceAsync(bill.UnitId);
            var newBalance = currentBalance - bill.Amount;

            var ledgerEntry = new UnitLedger
            {
                LedgerId = Guid.NewGuid(),
                UnitId = bill.UnitId,
                SocietyId = bill.Unit.SocietyId,
                TransactionType = "Bill",
                EntryType = "Debit",
                Amount = bill.Amount,
                RunningBalance = newBalance,
                Description = $"Bill Generated - {bill.BillType}",
                Mode = "Auto",
                BillId = billId,
                ReferenceNumber = bill.BillNumber,
                Notes = $"Bill for period: {bill.GeneratedAt:MMM yyyy}",
                TransactionDate = bill.GeneratedAt,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = currentUserId
            };

            _context.UnitLedgers.Add(ledgerEntry);
            await UpdateBalanceRecordAsync(bill.UnitId, ledgerEntry);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Bill ledger entry created: {LedgerId} for bill: {BillId}", 
                ledgerEntry.LedgerId, billId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating bill ledger entry: {BillId}", billId);
        }
    }

    public async Task CreatePaymentLedgerEntryAsync(Guid paymentId, Guid? currentUserId = null)
    {
        try
        {
            var payment = await _context.Payments
                .Include(p => p.Bill)
                    .ThenInclude(b => b.Unit)
                .FirstOrDefaultAsync(p => p.PaymentId == paymentId);

            if (payment?.Bill?.Unit == null)
            {
                _logger.LogWarning("Payment or associated bill/unit not found: {PaymentId}", paymentId);
                return;
            }

            // Check if entry already exists
            var existingEntry = await _context.UnitLedgers
                .AnyAsync(l => l.PaymentId == paymentId);

            if (existingEntry)
            {
                _logger.LogDebug("Ledger entry already exists for payment: {PaymentId}", paymentId);
                return;
            }

            var currentBalance = await GetCurrentBalanceAsync(payment.Bill.UnitId);
            var newBalance = currentBalance + (payment.Amount ?? 0);

            var ledgerEntry = new UnitLedger
            {
                LedgerId = Guid.NewGuid(),
                UnitId = payment.Bill.UnitId,
                SocietyId = payment.Bill.Unit.SocietyId,
                TransactionType = "Payment",
                EntryType = "Credit",
                Amount = payment.Amount ?? 0,
                RunningBalance = newBalance,
                Description = $"Payment Received - {payment.PaymentMethod}",
                Mode = "Auto",
                PaymentId = paymentId,
                ReferenceNumber = payment.GatewayTransactionId ?? payment.PaymentIntentId,
                Notes = $"Payment for bill: {payment.Bill.BillNumber}",
                TransactionDate = payment.CompletedAt ?? DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = currentUserId
            };

            _context.UnitLedgers.Add(ledgerEntry);
            await UpdateBalanceRecordAsync(payment.Bill.UnitId, ledgerEntry);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Payment ledger entry created: {LedgerId} for payment: {PaymentId}", 
                ledgerEntry.LedgerId, paymentId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating payment ledger entry: {PaymentId}", paymentId);
        }
    }

    public async Task CreateLateFeeLedgerEntryAsync(Guid lateFeeHistoryId, Guid? currentUserId = null)
    {
        try
        {
            var lateFee = await _context.LateFeeHistories
                .Include(lf => lf.Bill)
                    .ThenInclude(b => b.Unit)
                .FirstOrDefaultAsync(lf => lf.HistoryId == lateFeeHistoryId);

            if (lateFee?.Bill?.Unit == null)
            {
                _logger.LogWarning("Late fee or associated bill/unit not found: {LateFeeHistoryId}", lateFeeHistoryId);
                return;
            }

            // Check if entry already exists
            var existingEntry = await _context.UnitLedgers
                .AnyAsync(l => l.LateFeeHistoryId == lateFeeHistoryId);

            if (existingEntry)
            {
                _logger.LogDebug("Ledger entry already exists for late fee: {LateFeeHistoryId}", lateFeeHistoryId);
                return;
            }

            var currentBalance = await GetCurrentBalanceAsync(lateFee.Bill.UnitId);
            var newBalance = currentBalance - lateFee.LateFeeApplied;

            var ledgerEntry = new UnitLedger
            {
                LedgerId = Guid.NewGuid(),
                UnitId = lateFee.Bill.UnitId,
                SocietyId = lateFee.Bill.Unit.SocietyId,
                TransactionType = "LateFee",
                EntryType = "Debit",
                Amount = lateFee.LateFeeApplied,
                RunningBalance = newBalance,
                Description = $"Late Fee Applied - {lateFee.CalculationMethod}",
                Mode = "Auto",
                LateFeeHistoryId = lateFeeHistoryId,
                ReferenceNumber = lateFee.Bill.BillNumber,
                Notes = $"Late fee for {lateFee.DaysOverdue} days overdue",
                TransactionDate = lateFee.CalculationDate,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = currentUserId
            };

            _context.UnitLedgers.Add(ledgerEntry);
            await UpdateBalanceRecordAsync(lateFee.Bill.UnitId, ledgerEntry);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Late fee ledger entry created: {LedgerId} for late fee: {LateFeeHistoryId}", 
                ledgerEntry.LedgerId, lateFeeHistoryId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating late fee ledger entry: {LateFeeHistoryId}", lateFeeHistoryId);
        }
    }

    // Private helper methods
    private async Task<UnitLedger?> GetLedgerWithDetailsAsync(Guid ledgerId)
    {
        return await _context.UnitLedgers
            .Include(l => l.Unit)
            .Include(l => l.Society)
            .Include(l => l.Bill)
            .Include(l => l.Payment)
            .Include(l => l.LateFeeHistory)
            .Include(l => l.CreatedByUser)
            .FirstOrDefaultAsync(l => l.LedgerId == ledgerId);
    }

    private async Task<decimal> GetCurrentBalanceAsync(Guid unitId)
    {
        var balanceRecord = await _context.UnitLedgerBalances
            .FirstOrDefaultAsync(b => b.UnitId == unitId);

        return balanceRecord?.CurrentBalance ?? 0;
    }

    private async Task<decimal> GetBalanceAtDateAsync(Guid unitId, DateTime date)
    {
        var entries = await _context.UnitLedgers
            .Where(l => l.UnitId == unitId && l.TransactionDate <= date && !l.IsReversed)
            .OrderBy(l => l.TransactionDate)
            .ThenBy(l => l.CreatedAt)
            .ToListAsync();

        decimal balance = 0;
        foreach (var entry in entries)
        {
            balance = entry.EntryType == "Credit" ? balance + entry.Amount : balance - entry.Amount;
        }

        return balance;
    }

    private async Task UpdateBalanceRecordAsync(Guid unitId, UnitLedger ledgerEntry)
    {
        var balanceRecord = await _context.UnitLedgerBalances
            .FirstOrDefaultAsync(b => b.UnitId == unitId);

        if (balanceRecord == null)
        {
            balanceRecord = new UnitLedgerBalance
            {
                BalanceId = Guid.NewGuid(),
                UnitId = unitId,
                SocietyId = ledgerEntry.SocietyId,
                CurrentBalance = ledgerEntry.RunningBalance,
                TotalDebits = ledgerEntry.EntryType == "Debit" ? ledgerEntry.Amount : 0,
                TotalCredits = ledgerEntry.EntryType == "Credit" ? ledgerEntry.Amount : 0,
                TotalTransactions = 1,
                LastTransactionDate = ledgerEntry.TransactionDate,
                LastCalculatedAt = DateTime.UtcNow,
                LastLedgerId = ledgerEntry.LedgerId
            };
            _context.UnitLedgerBalances.Add(balanceRecord);
        }
        else
        {
            balanceRecord.CurrentBalance = ledgerEntry.RunningBalance;
            if (ledgerEntry.EntryType == "Debit")
                balanceRecord.TotalDebits += ledgerEntry.Amount;
            else
                balanceRecord.TotalCredits += ledgerEntry.Amount;
            
            balanceRecord.TotalTransactions++;
            balanceRecord.LastTransactionDate = ledgerEntry.TransactionDate;
            balanceRecord.LastCalculatedAt = DateTime.UtcNow;
            balanceRecord.LastLedgerId = ledgerEntry.LedgerId;
        }
    }

    private static LedgerEntryDto MapToLedgerEntryDto(UnitLedger ledger)
    {
        return new LedgerEntryDto
        {
            LedgerId = ledger.LedgerId,
            UnitId = ledger.UnitId,
            SocietyId = ledger.SocietyId,
            UnitNumber = ledger.Unit?.UnitNumber ?? "Unknown",
            SocietyName = ledger.Society?.Name ?? "Unknown",
            TransactionType = ledger.TransactionType,
            EntryType = ledger.EntryType,
            Amount = ledger.Amount,
            RunningBalance = ledger.RunningBalance,
            Description = ledger.Description,
            Mode = ledger.Mode,
            BillId = ledger.BillId,
            PaymentId = ledger.PaymentId,
            LateFeeHistoryId = ledger.LateFeeHistoryId,
            AdjustmentId = ledger.AdjustmentId,
            ReferenceNumber = ledger.ReferenceNumber,
            Notes = ledger.Notes,
            CreatedByName = ledger.CreatedByUser?.FullName ?? "System",
            TransactionDate = ledger.TransactionDate,
            CreatedAt = ledger.CreatedAt,
            IsReversed = ledger.IsReversed,
            ReversalLedgerId = ledger.ReversalLedgerId,
            ReversalReason = ledger.ReversalReason,
            TimeAgo = GetTimeAgoString(ledger.TransactionDate),
            TransactionTypeDisplay = GetTransactionTypeDisplay(ledger.TransactionType, ledger.Description)
        };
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

    private static string GetTransactionTypeDisplay(string transactionType, string description)
    {
        return transactionType switch
        {
            "Bill" => "Bill Generated",
            "Payment" => "Payment Received",
            "LateFee" => "Late Fee Applied",
            "Adjustment" => "Adjustment",
            "Manual" => "Manual Entry",
            _ => description
        };
    }

    // Additional interface implementations would continue here...
    // I'll implement the remaining methods in the next part to keep this manageable

    public async Task<AdjustmentResponseDto> CreateAdjustmentAsync(CreateAdjustmentDto createDto, Guid? currentUserId = null, Guid? societyScope = null)
    {
        try
        {
            // Verify unit exists and access
            var unit = await _context.Units
                .FirstOrDefaultAsync(u => u.UnitId == createDto.UnitId && 
                    (!societyScope.HasValue || u.SocietyId == societyScope));

            if (unit == null)
            {
                return new AdjustmentResponseDto
                {
                    Success = false,
                    Message = "Unit not found or access denied"
                };
            }

            if (!currentUserId.HasValue)
            {
                return new AdjustmentResponseDto
                {
                    Success = false,
                    Message = "User authentication required"
                };
            }

            var adjustment = new UnitLedgerAdjustment
            {
                AdjustmentId = Guid.NewGuid(),
                UnitId = createDto.UnitId,
                SocietyId = unit.SocietyId,
                AdjustmentType = createDto.AdjustmentType,
                Amount = createDto.Amount,
                Reason = createDto.Reason,
                Description = createDto.Description,
                AdjustmentDate = createDto.AdjustmentDate ?? DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = currentUserId.Value,
                Status = createDto.RequireApproval ? "Pending" : "Approved"
            };

            if (!createDto.RequireApproval)
            {
                adjustment.ApprovedBy = currentUserId.Value.ToString();
                adjustment.ApprovedAt = DateTime.UtcNow;
                adjustment.Status = "Approved";
            }

            _context.UnitLedgerAdjustments.Add(adjustment);
            await _context.SaveChangesAsync();

            // If auto-approved, create ledger entry immediately
            if (!createDto.RequireApproval)
            {
                await CreateAdjustmentLedgerEntryAsync(adjustment.AdjustmentId, currentUserId);
            }

            var adjustmentDto = await MapToAdjustmentDtoAsync(adjustment);

            return new AdjustmentResponseDto
            {
                Success = true,
                Message = createDto.RequireApproval ? 
                    "Adjustment created and pending approval" : 
                    "Adjustment created and applied",
                Adjustment = adjustmentDto
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating adjustment for unit: {UnitId}", createDto.UnitId);
            return new AdjustmentResponseDto
            {
                Success = false,
                Message = "An error occurred while creating adjustment"
            };
        }
    }

    public async Task<AdjustmentResponseDto> ApproveAdjustmentAsync(ApproveAdjustmentDto approveDto, Guid? currentUserId = null, Guid? societyScope = null)
    {
        try
        {
            var adjustment = await _context.UnitLedgerAdjustments
                .Include(a => a.Unit)
                .FirstOrDefaultAsync(a => a.AdjustmentId == approveDto.AdjustmentId &&
                    (!societyScope.HasValue || a.SocietyId == societyScope));

            if (adjustment == null)
            {
                return new AdjustmentResponseDto
                {
                    Success = false,
                    Message = "Adjustment not found or access denied"
                };
            }

            if (adjustment.Status != "Pending")
            {
                return new AdjustmentResponseDto
                {
                    Success = false,
                    Message = $"Adjustment is already {adjustment.Status}"
                };
            }

            adjustment.Status = approveDto.Action;
            adjustment.ApprovedBy = currentUserId?.ToString();
            adjustment.ApprovedAt = DateTime.UtcNow;
            adjustment.UpdatedAt = DateTime.UtcNow;
            adjustment.UpdatedBy = currentUserId;

            if (!string.IsNullOrEmpty(approveDto.Comments))
            {
                adjustment.Description = (adjustment.Description ?? "") + $"\nApproval Comments: {approveDto.Comments}";
            }

            await _context.SaveChangesAsync();

            // If approved, create ledger entry
            if (approveDto.Action == "Approve")
            {
                await CreateAdjustmentLedgerEntryAsync(adjustment.AdjustmentId, currentUserId);
            }

            var adjustmentDto = await MapToAdjustmentDtoAsync(adjustment);

            return new AdjustmentResponseDto
            {
                Success = true,
                Message = $"Adjustment {approveDto.Action.ToLower()}d successfully",
                Adjustment = adjustmentDto
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error approving adjustment: {AdjustmentId}", approveDto.AdjustmentId);
            return new AdjustmentResponseDto
            {
                Success = false,
                Message = "An error occurred while processing adjustment approval"
            };
        }
    }

    public async Task<AdjustmentResponseDto> GetPendingAdjustmentsAsync(Guid? societyId = null, Guid? societyScope = null)
    {
        try
        {
            var query = _context.UnitLedgerAdjustments
                .Include(a => a.Unit)
                .Include(a => a.CreatedByUser)
                .Where(a => a.Status == "Pending")
                .AsQueryable();

            if (societyScope.HasValue)
            {
                query = query.Where(a => a.SocietyId == societyScope.Value);
            }
            else if (societyId.HasValue)
            {
                query = query.Where(a => a.SocietyId == societyId.Value);
            }

            var adjustments = await query
                .OrderByDescending(a => a.CreatedAt)
                .ToListAsync();

            var adjustmentDtos = new List<AdjustmentDto>();
            foreach (var adjustment in adjustments)
            {
                adjustmentDtos.Add(await MapToAdjustmentDtoAsync(adjustment));
            }

            return new AdjustmentResponseDto
            {
                Success = true,
                Message = $"Retrieved {adjustmentDtos.Count} pending adjustments",
                Adjustments = adjustmentDtos
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting pending adjustments");
            return new AdjustmentResponseDto
            {
                Success = false,
                Message = "An error occurred while retrieving pending adjustments"
            };
        }
    }

    public async Task<LedgerSummaryDto> GetLedgerSummaryAsync(Guid unitId, Guid? societyScope = null)
    {
        try
        {
            var unit = await _context.Units
                .FirstOrDefaultAsync(u => u.UnitId == unitId && (!societyScope.HasValue || u.SocietyId == societyScope));

            if (unit == null)
            {
                return new LedgerSummaryDto();
            }

            var balanceRecord = await _context.UnitLedgerBalances
                .FirstOrDefaultAsync(b => b.UnitId == unitId);

            var entries = await _context.UnitLedgers
                .Where(l => l.UnitId == unitId && !l.IsReversed)
                .ToListAsync();

            // Transaction counts by type
            var billTransactions = entries.Count(e => e.TransactionType == "Bill");
            var paymentTransactions = entries.Count(e => e.TransactionType == "Payment");
            var lateFeeTransactions = entries.Count(e => e.TransactionType == "LateFee");
            var adjustmentTransactions = entries.Count(e => e.TransactionType == "Adjustment");
            var manualTransactions = entries.Count(e => e.TransactionType == "Manual");

            // Amount breakdowns
            var totalBillAmount = entries.Where(e => e.TransactionType == "Bill").Sum(e => e.Amount);
            var totalPaymentAmount = entries.Where(e => e.TransactionType == "Payment").Sum(e => e.Amount);
            var totalLateFeeAmount = entries.Where(e => e.TransactionType == "LateFee").Sum(e => e.Amount);
            var totalAdjustmentAmount = entries.Where(e => e.TransactionType == "Adjustment").Sum(e => e.Amount);
            var totalManualAmount = entries.Where(e => e.TransactionType == "Manual").Sum(e => e.Amount);

            // Recent transactions
            var recentEntries = await _context.UnitLedgers
                .Include(l => l.Unit)
                .Include(l => l.Society)
                .Include(l => l.Bill)
                .Include(l => l.Payment)
                .Include(l => l.LateFeeHistory)
                .Include(l => l.CreatedByUser)
                .Where(l => l.UnitId == unitId && !l.IsReversed)
                .OrderByDescending(l => l.TransactionDate)
                .Take(5)
                .ToListAsync();

            var recentTransactionDtos = recentEntries.Select(MapToLedgerEntryDto).ToList();

            // Monthly summaries (last 12 months)
            var monthlySummaries = await GetMonthlySummariesAsync(unitId, 12);

            return new LedgerSummaryDto
            {
                UnitId = unitId,
                UnitNumber = unit.UnitNumber,
                CurrentBalance = balanceRecord?.CurrentBalance ?? 0,
                TotalDebits = balanceRecord?.TotalDebits ?? 0,
                TotalCredits = balanceRecord?.TotalCredits ?? 0,
                TotalTransactions = balanceRecord?.TotalTransactions ?? 0,
                LastTransactionDate = balanceRecord?.LastTransactionDate ?? DateTime.MinValue,
                LastCalculatedAt = balanceRecord?.LastCalculatedAt ?? DateTime.UtcNow,
                BillTransactions = billTransactions,
                PaymentTransactions = paymentTransactions,
                LateFeeTransactions = lateFeeTransactions,
                AdjustmentTransactions = adjustmentTransactions,
                ManualTransactions = manualTransactions,
                TotalBillAmount = totalBillAmount,
                TotalPaymentAmount = totalPaymentAmount,
                TotalLateFeeAmount = totalLateFeeAmount,
                TotalAdjustmentAmount = totalAdjustmentAmount,
                TotalManualAmount = totalManualAmount,
                RecentTransactions = recentTransactionDtos,
                MonthlySummaries = monthlySummaries
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting ledger summary for unit: {UnitId}", unitId);
            return new LedgerSummaryDto();
        }
    }

    public async Task<LedgerBalanceDto> GetLedgerBalanceAsync(Guid unitId, Guid? societyScope = null)
    {
        try
        {
            var unit = await _context.Units
                .FirstOrDefaultAsync(u => u.UnitId == unitId && (!societyScope.HasValue || u.SocietyId == societyScope));

            if (unit == null)
            {
                return new LedgerBalanceDto
                {
                    UnitId = unitId,
                    Warnings = new List<string> { "Unit not found or access denied" }
                };
            }

            var balanceRecord = await _context.UnitLedgerBalances
                .FirstOrDefaultAsync(b => b.UnitId == unitId);

            // Calculate pending amounts
            var pendingDebits = await _context.UnitLedgerAdjustments
                .Where(a => a.UnitId == unitId && a.Status == "Pending" && a.AdjustmentType == "Debit")
                .SumAsync(a => a.Amount);

            var pendingCredits = await _context.UnitLedgerAdjustments
                .Where(a => a.UnitId == unitId && a.Status == "Pending" && a.AdjustmentType == "Credit")
                .SumAsync(a => a.Amount);

            var currentBalance = balanceRecord?.CurrentBalance ?? 0;
            var availableBalance = currentBalance - pendingDebits + pendingCredits;

            // Check for reconciliation issues
            var calculatedBalance = await RecalculateBalanceAsync(unitId);
            var isReconciled = Math.Abs(currentBalance - calculatedBalance) < 0.01m;

            var warnings = new List<string>();
            if (!isReconciled)
            {
                warnings.Add($"Balance discrepancy detected: Recorded={currentBalance:C}, Calculated={calculatedBalance:C}");
            }

            if (pendingDebits > 0 || pendingCredits > 0)
            {
                warnings.Add($"Pending adjustments: {pendingDebits:C} debits, {pendingCredits:C} credits");
            }

            return new LedgerBalanceDto
            {
                UnitId = unitId,
                UnitNumber = unit.UnitNumber,
                CurrentBalance = currentBalance,
                PendingDebits = pendingDebits,
                PendingCredits = pendingCredits,
                AvailableBalance = availableBalance,
                LastCalculated = balanceRecord?.LastCalculatedAt ?? DateTime.UtcNow,
                IsReconciled = isReconciled,
                Warnings = warnings
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting ledger balance for unit: {UnitId}", unitId);
            return new LedgerBalanceDto
            {
                UnitId = unitId,
                Warnings = new List<string> { "Error retrieving balance information" }
            };
        }
    }

    public async Task<LedgerStatsDto> GetLedgerStatsAsync(Guid? societyId = null, Guid? societyScope = null)
    {
        try
        {
            var query = _context.UnitLedgers
                .Include(l => l.Unit)
                .AsQueryable();

            if (societyScope.HasValue)
            {
                query = query.Where(l => l.SocietyId == societyScope.Value);
            }
            else if (societyId.HasValue)
            {
                query = query.Where(l => l.SocietyId == societyId.Value);
            }

            var thisMonth = DateTime.UtcNow.Date.AddDays(-DateTime.UtcNow.Day + 1);
            var entries = await query.Where(l => !l.IsReversed).ToListAsync();
            var thisMonthEntries = entries.Where(e => e.TransactionDate >= thisMonth).ToList();

            var totalUnitsWithLedger = entries.Select(e => e.UnitId).Distinct().Count();
            var totalLedgerBalance = entries
                .GroupBy(e => e.UnitId)
                .Sum(g => g.Sum(e => e.EntryType == "Credit" ? e.Amount : -e.Amount));

            var totalDebitsThisMonth = thisMonthEntries.Where(e => e.EntryType == "Debit").Sum(e => e.Amount);
            var totalCreditsThisMonth = thisMonthEntries.Where(e => e.EntryType == "Credit").Sum(e => e.Amount);

            var transactionsByType = entries
                .GroupBy(e => e.TransactionType)
                .ToDictionary(g => g.Key, g => g.Count());

            var amountsByType = entries
                .GroupBy(e => e.TransactionType)
                .ToDictionary(g => g.Key, g => g.Sum(e => e.Amount));

            var unitsQuery = _context.Units.AsQueryable();
            if (societyScope.HasValue)
                unitsQuery = unitsQuery.Where(u => u.SocietyId == societyScope.Value);
            else if (societyId.HasValue)
                unitsQuery = unitsQuery.Where(u => u.SocietyId == societyId.Value);

            var monthlyBalancesByFloor = await unitsQuery
                .GroupBy(u => u.Floor)
                .Select(g => new { Floor = g.Key, UnitIds = g.Select(u => u.UnitId).ToList() })
                .ToDictionaryAsync(
                    x => x.Floor,
                    x => entries.Where(e => x.UnitIds.Contains(e.UnitId))
                               .GroupBy(e => e.UnitId)
                               .Sum(g => g.Sum(e => e.EntryType == "Credit" ? e.Amount : -e.Amount))
                );

            // Get pending adjustments count
            var pendingAdjustments = await _context.UnitLedgerAdjustments
                .CountAsync(a => a.Status == "Pending" && 
                    (!societyScope.HasValue || a.SocietyId == societyScope) &&
                    (!societyId.HasValue || a.SocietyId == societyId));

            // Calculate unreconciledunits (simplified - would need more complex logic in production)
            var unitsWithBalanceRecords = await _context.UnitLedgerBalances
                .Where(b => !societyScope.HasValue || b.SocietyId == societyScope)
                .Where(b => !societyId.HasValue || b.SocietyId == societyId)
                .CountAsync();

            var unreconciledUnits = Math.Max(0, totalUnitsWithLedger - unitsWithBalanceRecords);

            return new LedgerStatsDto
            {
                TotalUnitsWithLedger = totalUnitsWithLedger,
                TotalLedgerBalance = totalLedgerBalance,
                TotalDebitsThisMonth = totalDebitsThisMonth,
                TotalCreditsThisMonth = totalCreditsThisMonth,
                TotalTransactionsThisMonth = thisMonthEntries.Count,
                UnreconciledUnits = unreconciledUnits,
                PendingAdjustments = pendingAdjustments,
                TransactionsByType = transactionsByType,
                AmountsByType = amountsByType,
                MonthlyBalancesByFloor = monthlyBalancesByFloor
                // TopDebitUnits, TopCreditUnits, and RecentTransactions would be calculated here
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting ledger statistics");
            return new LedgerStatsDto();
        }
    }

    public async Task<BulkLedgerResponseDto> BulkCreateEntriesAsync(BulkLedgerOperationDto bulkDto, Guid? currentUserId = null, Guid? societyScope = null)
    {
        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        var results = new List<BulkLedgerResultDto>();

        try
        {
            for (int i = 0; i < bulkDto.Entries.Count; i++)
            {
                var entry = bulkDto.Entries[i];

                try
                {
                    var result = await CreateLedgerEntryAsync(entry, currentUserId, societyScope);

                    results.Add(new BulkLedgerResultDto
                    {
                        Index = i,
                        UnitId = entry.UnitId,
                        Success = result.Success,
                        Message = result.Message,
                        LedgerId = result.Entry?.LedgerId
                    });

                    if (!result.Success && !bulkDto.ContinueOnError)
                    {
                        break;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error in bulk entry {Index} for unit {UnitId}", i, entry.UnitId);

                    results.Add(new BulkLedgerResultDto
                    {
                        Index = i,
                        UnitId = entry.UnitId,
                        Success = false,
                        Message = ex.Message
                    });

                    if (!bulkDto.ContinueOnError)
                    {
                        break;
                    }
                }
            }

            stopwatch.Stop();

            var successCount = results.Count(r => r.Success);
            var failCount = results.Count(r => !r.Success);

            return new BulkLedgerResponseDto
            {
                Success = successCount > 0,
                Message = $"Processed {results.Count} entries: {successCount} successful, {failCount} failed",
                TotalRequested = bulkDto.Entries.Count,
                ProcessedSuccessfully = successCount,
                Failed = failCount,
                ProcessingTime = stopwatch.Elapsed,
                Results = results
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in bulk ledger operation");
            stopwatch.Stop();

            return new BulkLedgerResponseDto
            {
                Success = false,
                Message = "Bulk operation failed",
                ProcessingTime = stopwatch.Elapsed,
                Results = results
            };
        }
    }

    public async Task<LedgerResponseDto> ReverseLedgerEntryAsync(Guid ledgerId, string reason, Guid? currentUserId = null, Guid? societyScope = null)
    {
        try
        {
            var originalEntry = await _context.UnitLedgers
                .Include(l => l.Unit)
                .FirstOrDefaultAsync(l => l.LedgerId == ledgerId &&
                    (!societyScope.HasValue || l.SocietyId == societyScope));

            if (originalEntry == null)
            {
                return new LedgerResponseDto
                {
                    Success = false,
                    Message = "Ledger entry not found or access denied"
                };
            }

            if (originalEntry.IsReversed)
            {
                return new LedgerResponseDto
                {
                    Success = false,
                    Message = "Entry is already reversed"
                };
            }

            if (originalEntry.Mode == "Auto")
            {
                return new LedgerResponseDto
                {
                    Success = false,
                    Message = "Cannot reverse auto-generated entries"
                };
            }

            // Create reversal entry
            var currentBalance = await GetCurrentBalanceAsync(originalEntry.UnitId);
            var reversalAmount = originalEntry.Amount;
            var reversalEntryType = originalEntry.EntryType == "Debit" ? "Credit" : "Debit";
            var newBalance = reversalEntryType == "Debit" 
                ? currentBalance - reversalAmount 
                : currentBalance + reversalAmount;

            var reversalEntry = new UnitLedger
            {
                LedgerId = Guid.NewGuid(),
                UnitId = originalEntry.UnitId,
                SocietyId = originalEntry.SocietyId,
                TransactionType = "Reversal",
                EntryType = reversalEntryType,
                Amount = reversalAmount,
                RunningBalance = newBalance,
                Description = $"Reversal of: {originalEntry.Description}",
                Mode = "Manual",
                ReferenceNumber = originalEntry.ReferenceNumber,
                Notes = $"Reversal Reason: {reason}",
                TransactionDate = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = currentUserId
            };

            // Mark original as reversed
            originalEntry.IsReversed = true;
            originalEntry.ReversalLedgerId = reversalEntry.LedgerId;
            originalEntry.ReversalReason = reason;
            originalEntry.UpdatedAt = DateTime.UtcNow;
            originalEntry.UpdatedBy = currentUserId;

            _context.UnitLedgers.Add(reversalEntry);
            await UpdateBalanceRecordAsync(originalEntry.UnitId, reversalEntry);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Ledger entry reversed: {OriginalId} -> {ReversalId}", 
                originalEntry.LedgerId, reversalEntry.LedgerId);

            var entryDto = MapToLedgerEntryDto(reversalEntry);

            return new LedgerResponseDto
            {
                Success = true,
                Message = "Ledger entry reversed successfully",
                Entry = entryDto
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error reversing ledger entry: {LedgerId}", ledgerId);
            return new LedgerResponseDto
            {
                Success = false,
                Message = "An error occurred while reversing ledger entry"
            };
        }
    }

    public async Task<bool> RecalculateUnitBalanceAsync(Guid unitId, Guid? currentUserId = null)
    {
        try
        {
            var calculatedBalance = await RecalculateBalanceAsync(unitId);

            var balanceRecord = await _context.UnitLedgerBalances
                .FirstOrDefaultAsync(b => b.UnitId == unitId);

            if (balanceRecord != null)
            {
                var previousBalance = balanceRecord.CurrentBalance;
                var variance = calculatedBalance - previousBalance;

                balanceRecord.CurrentBalance = calculatedBalance;
                balanceRecord.LastCalculatedAt = DateTime.UtcNow;

                // Log recalculation
                var recalculationLog = new UnitLedgerRecalculation
                {
                    RecalculationId = Guid.NewGuid(),
                    UnitId = unitId,
                    SocietyId = balanceRecord.SocietyId,
                    PreviousBalance = previousBalance,
                    NewBalance = calculatedBalance,
                    Variance = variance,
                    Reason = "Manual recalculation",
                    TriggerType = "Manual",
                    RecalculatedAt = DateTime.UtcNow,
                    RecalculatedBy = currentUserId ?? Guid.Empty
                };

                _context.UnitLedgerRecalculations.Add(recalculationLog);
                await _context.SaveChangesAsync();

                _logger.LogInformation("Unit balance recalculated: {UnitId}, Variance: {Variance}", 
                    unitId, variance);

                return true;
            }

            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error recalculating balance for unit: {UnitId}", unitId);
            return false;
        }
    }

    public async Task<LedgerReconciliationDto> ReconcileUnitLedgerAsync(Guid unitId, Guid? societyScope = null)
    {
        try
        {
            var unit = await _context.Units
                .FirstOrDefaultAsync(u => u.UnitId == unitId && (!societyScope.HasValue || u.SocietyId == societyScope));

            if (unit == null)
            {
                return new LedgerReconciliationDto
                {
                    UnitId = unitId,
                    DiscrepancyReasons = new List<string> { "Unit not found or access denied" },
                    ReconciliationDate = DateTime.UtcNow
                };
            }

            var balanceRecord = await _context.UnitLedgerBalances
                .FirstOrDefaultAsync(b => b.UnitId == unitId);

            var recordedBalance = balanceRecord?.CurrentBalance ?? 0;
            var calculatedBalance = await RecalculateBalanceAsync(unitId);
            var variance = calculatedBalance - recordedBalance;

            var discrepancyReasons = new List<string>();

            if (Math.Abs(variance) >= 0.01m)
            {
                discrepancyReasons.Add($"Balance variance of {variance:C} detected");

                // Check for common causes
                var reversedEntries = await _context.UnitLedgers
                    .CountAsync(l => l.UnitId == unitId && l.IsReversed);

                if (reversedEntries > 0)
                {
                    discrepancyReasons.Add($"Found {reversedEntries} reversed entries");
                }
            }

            return new LedgerReconciliationDto
            {
                UnitId = unitId,
                CalculatedBalance = calculatedBalance,
                RecordedBalance = recordedBalance,
                Variance = variance,
                DiscrepancyReasons = discrepancyReasons,
                ReconciliationDate = DateTime.UtcNow
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error reconciling ledger for unit: {UnitId}", unitId);
            return new LedgerReconciliationDto
            {
                UnitId = unitId,
                DiscrepancyReasons = new List<string> { "Error during reconciliation" },
                ReconciliationDate = DateTime.UtcNow
            };
        }
    }

    // Additional private helper methods
    private async Task CreateAdjustmentLedgerEntryAsync(Guid adjustmentId, Guid? currentUserId)
    {
        var adjustment = await _context.UnitLedgerAdjustments
            .FirstOrDefaultAsync(a => a.AdjustmentId == adjustmentId);

        if (adjustment == null) return;

        var currentBalance = await GetCurrentBalanceAsync(adjustment.UnitId);
        var newBalance = adjustment.AdjustmentType == "Debit" 
            ? currentBalance - adjustment.Amount 
            : currentBalance + adjustment.Amount;

        var ledgerEntry = new UnitLedger
        {
            LedgerId = Guid.NewGuid(),
            UnitId = adjustment.UnitId,
            SocietyId = adjustment.SocietyId,
            TransactionType = "Adjustment",
            EntryType = adjustment.AdjustmentType,
            Amount = adjustment.Amount,
            RunningBalance = newBalance,
            Description = $"Adjustment - {adjustment.Reason}",
            Mode = "Manual",
            AdjustmentId = adjustmentId,
            ReferenceNumber = $"ADJ-{adjustmentId.ToString("N")[..8]}",
            Notes = adjustment.Description,
            TransactionDate = adjustment.AdjustmentDate,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = currentUserId
        };

        _context.UnitLedgers.Add(ledgerEntry);
        await UpdateBalanceRecordAsync(adjustment.UnitId, ledgerEntry);
        await _context.SaveChangesAsync();
    }

    private async Task<decimal> RecalculateBalanceAsync(Guid unitId)
    {
        var entries = await _context.UnitLedgers
            .Where(l => l.UnitId == unitId && !l.IsReversed)
            .OrderBy(l => l.TransactionDate)
            .ThenBy(l => l.CreatedAt)
            .ToListAsync();

        decimal balance = 0;
        foreach (var entry in entries)
        {
            balance = entry.EntryType == "Credit" ? balance + entry.Amount : balance - entry.Amount;
        }

        return balance;
    }

    private async Task<List<MonthlyLedgerSummaryDto>> GetMonthlySummariesAsync(Guid unitId, int months)
    {
        var summaries = new List<MonthlyLedgerSummaryDto>();
        var currentDate = DateTime.UtcNow;

        for (int i = 0; i < months; i++)
        {
            var monthStart = new DateTime(currentDate.Year, currentDate.Month, 1).AddMonths(-i);
            var monthEnd = monthStart.AddMonths(1).AddDays(-1);

            var monthlyEntries = await _context.UnitLedgers
                .Where(l => l.UnitId == unitId && 
                           l.TransactionDate >= monthStart && 
                           l.TransactionDate <= monthEnd &&
                           !l.IsReversed)
                .ToListAsync();

            var openingBalance = await GetBalanceAtDateAsync(unitId, monthStart.AddDays(-1));
            var totalDebits = monthlyEntries.Where(e => e.EntryType == "Debit").Sum(e => e.Amount);
            var totalCredits = monthlyEntries.Where(e => e.EntryType == "Credit").Sum(e => e.Amount);
            var closingBalance = openingBalance + totalCredits - totalDebits;

            summaries.Add(new MonthlyLedgerSummaryDto
            {
                Year = monthStart.Year,
                Month = monthStart.Month,
                MonthName = monthStart.ToString("MMM yyyy"),
                OpeningBalance = openingBalance,
                ClosingBalance = closingBalance,
                TotalDebits = totalDebits,
                TotalCredits = totalCredits,
                TransactionCount = monthlyEntries.Count
            });
        }

        return summaries.OrderBy(s => s.Year).ThenBy(s => s.Month).ToList();
    }

    private async Task<AdjustmentDto> MapToAdjustmentDtoAsync(UnitLedgerAdjustment adjustment)
    {
        var unit = await _context.Units.FirstOrDefaultAsync(u => u.UnitId == adjustment.UnitId);
        var createdByUser = await _context.Users.FirstOrDefaultAsync(u => u.UserId == adjustment.CreatedBy);

        return new AdjustmentDto
        {
            AdjustmentId = adjustment.AdjustmentId,
            UnitId = adjustment.UnitId,
            UnitNumber = unit?.UnitNumber ?? "Unknown",
            AdjustmentType = adjustment.AdjustmentType,
            Amount = adjustment.Amount,
            Reason = adjustment.Reason,
            Description = adjustment.Description,
            ApprovalRequired = adjustment.ApprovalRequired,
            ApprovedBy = adjustment.ApprovedBy,
            ApprovedAt = adjustment.ApprovedAt,
            AdjustmentDate = adjustment.AdjustmentDate,
            CreatedAt = adjustment.CreatedAt,
            Status = adjustment.Status,
            CreatedByName = createdByUser?.FullName ?? "Unknown",
            TimeAgo = GetTimeAgoString(adjustment.CreatedAt)
        };
    }

    public async Task<bool> UnitHasLedgerEntriesAsync(Guid unitId)
    {
        return await _context.UnitLedgers.AnyAsync(l => l.UnitId == unitId);
    }

    public async Task<decimal> GetUnitCurrentBalanceAsync(Guid unitId)
    {
        return await GetCurrentBalanceAsync(unitId);
    }
}