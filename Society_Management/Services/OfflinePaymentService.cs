using Microsoft.EntityFrameworkCore;
using Society_Management.Data;
using Society_Management.Models.Entities;
using Society_Management.Models.DTOs.Payment;

namespace Society_Management.Services;

/// <summary>
/// Service interface for managing offline payments
/// </summary>
public interface IOfflinePaymentService
{
    Task<OfflinePaymentResponseDto> RecordPaymentAsync(RecordOfflinePaymentDto paymentDto, Guid societyId, Guid currentUserId);
    Task<OfflinePaymentResponseDto> GetPaymentAsync(Guid paymentId, Guid? societyScope = null);
    Task<OfflinePaymentResponseDto> UpdatePaymentAsync(UpdateOfflinePaymentDto updateDto, Guid currentUserId, Guid? societyScope = null);
    Task<OfflinePaymentResponseDto> VoidPaymentAsync(VoidOfflinePaymentDto voidDto, Guid currentUserId, Guid? societyScope = null);
    Task<OfflinePaymentResponseDto> SearchPaymentsAsync(OfflinePaymentSearchDto searchDto, Guid? societyScope = null);
    Task<BulkOfflinePaymentResponseDto> RecordBulkPaymentsAsync(BulkOfflinePaymentDto bulkDto, Guid societyId, Guid currentUserId);
    Task<OfflinePaymentResponseDto> UpdateChequeClearanceAsync(ChequeClearanceDto clearanceDto, Guid currentUserId, Guid? societyScope = null);
    Task<ReconciliationResultDto> ReconcileLedgerAsync(LedgerReconciliationDto reconciliationDto, Guid societyId, Guid currentUserId);
    Task<OfflinePaymentStatsDto> GetPaymentStatisticsAsync(Guid societyId, DateTime? fromDate = null, DateTime? toDate = null);
    Task<List<OfflinePaymentSummaryDto>> GetPendingChequesAsync(Guid societyId);
    Task<OfflinePaymentResponseDto> PostPaymentToLedgerAsync(Guid paymentId, Guid currentUserId);
    Task<OfflinePaymentResponseDto> GetBillPaymentsAsync(Guid billId, Guid? societyScope = null);
    Task<OfflinePaymentResponseDto> GetUnitPaymentsAsync(Guid unitId, OfflinePaymentSearchDto searchDto, Guid? societyScope = null);
}

/// <summary>
/// Service for managing offline payments (cash, cheque, bank transfer)
/// </summary>
public class OfflinePaymentService : IOfflinePaymentService
{
    private readonly SocietyManagementDbContext _context;
    private readonly IUnitLedgerService _unitLedgerService;
    private readonly IReceiptGenerationService _receiptService;
    private readonly ILogger<OfflinePaymentService> _logger;

    public OfflinePaymentService(
        SocietyManagementDbContext context,
        IUnitLedgerService unitLedgerService,
        IReceiptGenerationService receiptService,
        ILogger<OfflinePaymentService> logger)
    {
        _context = context;
        _unitLedgerService = unitLedgerService;
        _receiptService = receiptService;
        _logger = logger;
    }

    public async Task<OfflinePaymentResponseDto> RecordPaymentAsync(RecordOfflinePaymentDto paymentDto, Guid societyId, Guid currentUserId)
    {
        try
        {
            // Validate bill exists and belongs to society
            var bill = await _context.Bills
                .Include(b => b.Unit)
                .FirstOrDefaultAsync(b => b.BillId == paymentDto.BillId && b.SocietyId == societyId);

            if (bill == null)
            {
                return new OfflinePaymentResponseDto
                {
                    Success = false,
                    Message = "Bill not found or does not belong to this society"
                };
            }

            // Check if bill is already fully paid
            var existingPayments = await _context.OfflinePayments
                .Where(p => p.BillId == paymentDto.BillId && !p.IsVoided && p.Status != "Bounced")
                .SumAsync(p => p.Amount);

            var totalPaid = existingPayments;
            var billOutstanding = bill.TotalAmount - totalPaid;

            if (paymentDto.Amount > billOutstanding)
            {
                return new OfflinePaymentResponseDto
                {
                    Success = false,
                    Message = $"Payment amount ({paymentDto.Amount:C}) exceeds outstanding bill amount ({billOutstanding:C})"
                };
            }

            // Validate payment method
            var validMethods = new[] { "Cash", "Cheque", "BankTransfer", "NEFT", "RTGS", "IMPS", "UPI" };
            if (!validMethods.Contains(paymentDto.PaymentMethod, StringComparer.OrdinalIgnoreCase))
            {
                return new OfflinePaymentResponseDto
                {
                    Success = false,
                    Message = $"Invalid payment method. Valid methods: {string.Join(", ", validMethods)}"
                };
            }

            // Create offline payment record
            var payment = new OfflinePayment
            {
                OfflinePaymentId = Guid.NewGuid(),
                BillId = paymentDto.BillId,
                UnitId = bill.UnitId,
                SocietyId = societyId,
                Amount = paymentDto.Amount,
                PaymentDate = paymentDto.PaymentDate,
                PaymentMethod = paymentDto.PaymentMethod,
                Status = paymentDto.PaymentMethod.Equals("Cheque", StringComparison.OrdinalIgnoreCase) ? "Pending" : "Completed",
                ReferenceNumber = paymentDto.ReferenceNumber?.Trim(),
                Notes = paymentDto.Notes?.Trim(),
                ChequeNumber = paymentDto.ChequeNumber?.Trim(),
                ChequeDate = paymentDto.ChequeDate,
                ChequeBankName = paymentDto.ChequeBankName?.Trim(),
                ChequeBranch = paymentDto.ChequeBranch?.Trim(),
                ChequeStatus = paymentDto.PaymentMethod.Equals("Cheque", StringComparison.OrdinalIgnoreCase) ? "Pending" : null,
                BankName = paymentDto.BankName?.Trim(),
                AccountNumber = paymentDto.AccountNumber?.Trim(),
                TransactionId = paymentDto.TransactionId?.Trim(),
                IfscCode = paymentDto.IfscCode?.Trim(),
                UpiId = paymentDto.UpiId?.Trim(),
                UpiTransactionId = paymentDto.UpiTransactionId?.Trim(),
                PayerName = paymentDto.PayerName?.Trim(),
                PayerPhone = paymentDto.PayerPhone?.Trim(),
                ManualReceiptNumber = paymentDto.ManualReceiptNumber?.Trim(),
                CreatedBy = currentUserId,
                CreatedAt = DateTime.UtcNow
            };

            _context.OfflinePayments.Add(payment);

            // Create cheque tracking if payment is by cheque
            if (paymentDto.PaymentMethod.Equals("Cheque", StringComparison.OrdinalIgnoreCase))
            {
                var chequeTracking = new ChequeTracking
                {
                    ChequeTrackingId = Guid.NewGuid(),
                    OfflinePaymentId = payment.OfflinePaymentId,
                    SocietyId = societyId,
                    ChequeNumber = paymentDto.ChequeNumber ?? "",
                    ChequeDate = paymentDto.ChequeDate ?? DateTime.Today,
                    Amount = paymentDto.Amount,
                    BankName = paymentDto.ChequeBankName ?? "",
                    Branch = paymentDto.ChequeBranch,
                    Status = "Deposited",
                    DepositedAt = DateTime.UtcNow,
                    CreatedBy = currentUserId,
                    CreatedAt = DateTime.UtcNow
                };

                _context.ChequeTrackings.Add(chequeTracking);
            }

            // Post to ledger if requested and payment is not a cheque (or cheque is cleared)
            Guid? ledgerEntryId = null;
            if (paymentDto.PostToLedger && !paymentDto.PaymentMethod.Equals("Cheque", StringComparison.OrdinalIgnoreCase))
            {
                ledgerEntryId = await PostToLedgerInternalAsync(payment, bill, currentUserId);
                if (ledgerEntryId.HasValue)
                {
                    payment.IsPostedToLedger = true;
                    payment.LedgerEntryId = ledgerEntryId;
                    payment.LedgerPostedAt = DateTime.UtcNow;
                }
            }

            await _context.SaveChangesAsync();

            // Update bill status if fully paid
            await UpdateBillStatusAsync(bill.BillId);

            // Update daily collection summary
            await UpdateDailyCollectionSummaryAsync(societyId, paymentDto.PaymentDate.Date, paymentDto.Amount, paymentDto.PaymentMethod);

            // Generate receipt if requested
            Guid? receiptId = null;
            string? receiptNumber = null;
            if (paymentDto.GenerateReceipt)
            {
                var receiptResult = await GenerateReceiptAsync(payment.OfflinePaymentId, currentUserId);
                if (receiptResult.HasValue)
                {
                    receiptId = receiptResult.Value.Item1;
                    receiptNumber = receiptResult.Value.Item2;
                    payment.ReceiptId = receiptId;
                    await _context.SaveChangesAsync();
                }
            }

            var paymentDtoResult = await GetPaymentDtoAsync(payment.OfflinePaymentId);

            _logger.LogInformation("Offline payment recorded: {PaymentId} for bill: {BillId} by user: {UserId}",
                payment.OfflinePaymentId, paymentDto.BillId, currentUserId);

            return new OfflinePaymentResponseDto
            {
                Success = true,
                Message = $"Payment of {paymentDto.Amount:C} recorded successfully",
                Payment = paymentDtoResult,
                ReceiptId = receiptId,
                ReceiptNumber = receiptNumber,
                LedgerEntryId = ledgerEntryId
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error recording offline payment for bill: {BillId}", paymentDto.BillId);
            return new OfflinePaymentResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while recording payment"
            };
        }
    }

    public async Task<OfflinePaymentResponseDto> GetPaymentAsync(Guid paymentId, Guid? societyScope = null)
    {
        try
        {
            var query = _context.OfflinePayments.Where(p => p.OfflinePaymentId == paymentId);

            if (societyScope.HasValue)
            {
                query = query.Where(p => p.SocietyId == societyScope.Value);
            }

            var payment = await query.FirstOrDefaultAsync();

            if (payment == null)
            {
                return new OfflinePaymentResponseDto
                {
                    Success = false,
                    Message = "Payment not found"
                };
            }

            var paymentDto = await GetPaymentDtoAsync(paymentId);

            return new OfflinePaymentResponseDto
            {
                Success = true,
                Message = "Payment retrieved successfully",
                Payment = paymentDto
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving offline payment: {PaymentId}", paymentId);
            return new OfflinePaymentResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while retrieving payment"
            };
        }
    }

    public async Task<OfflinePaymentResponseDto> UpdatePaymentAsync(UpdateOfflinePaymentDto updateDto, Guid currentUserId, Guid? societyScope = null)
    {
        try
        {
            var query = _context.OfflinePayments.Where(p => p.OfflinePaymentId == updateDto.PaymentId);

            if (societyScope.HasValue)
            {
                query = query.Where(p => p.SocietyId == societyScope.Value);
            }

            var payment = await query.FirstOrDefaultAsync();

            if (payment == null)
            {
                return new OfflinePaymentResponseDto
                {
                    Success = false,
                    Message = "Payment not found"
                };
            }

            // Cannot update voided payments
            if (payment.IsVoided)
            {
                return new OfflinePaymentResponseDto
                {
                    Success = false,
                    Message = "Cannot update voided payments"
                };
            }

            // Cannot update if ledger is already posted
            if (payment.IsPostedToLedger)
            {
                return new OfflinePaymentResponseDto
                {
                    Success = false,
                    Message = "Cannot update payment that has been posted to ledger. Void and re-enter if needed."
                };
            }

            // Update payment details
            payment.Amount = updateDto.Amount;
            payment.PaymentDate = updateDto.PaymentDate;
            payment.PaymentMethod = updateDto.PaymentMethod;
            payment.ReferenceNumber = updateDto.ReferenceNumber?.Trim();
            payment.Notes = updateDto.Notes?.Trim();
            payment.ChequeNumber = updateDto.ChequeNumber?.Trim();
            payment.ChequeDate = updateDto.ChequeDate;
            payment.ChequeBankName = updateDto.ChequeBankName?.Trim();
            payment.ChequeBranch = updateDto.ChequeBranch?.Trim();
            payment.BankName = updateDto.BankName?.Trim();
            payment.AccountNumber = updateDto.AccountNumber?.Trim();
            payment.TransactionId = updateDto.TransactionId?.Trim();
            payment.IfscCode = updateDto.IfscCode?.Trim();
            payment.UpiId = updateDto.UpiId?.Trim();
            payment.UpiTransactionId = updateDto.UpiTransactionId?.Trim();
            payment.PayerName = updateDto.PayerName?.Trim();
            payment.PayerPhone = updateDto.PayerPhone?.Trim();
            payment.UpdatedAt = DateTime.UtcNow;
            payment.UpdatedBy = currentUserId;

            await _context.SaveChangesAsync();

            var paymentDto = await GetPaymentDtoAsync(payment.OfflinePaymentId);

            _logger.LogInformation("Offline payment updated: {PaymentId} by user: {UserId}",
                payment.OfflinePaymentId, currentUserId);

            return new OfflinePaymentResponseDto
            {
                Success = true,
                Message = "Payment updated successfully",
                Payment = paymentDto
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating offline payment: {PaymentId}", updateDto.PaymentId);
            return new OfflinePaymentResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while updating payment"
            };
        }
    }

    public async Task<OfflinePaymentResponseDto> VoidPaymentAsync(VoidOfflinePaymentDto voidDto, Guid currentUserId, Guid? societyScope = null)
    {
        try
        {
            var query = _context.OfflinePayments
                .Include(p => p.Bill)
                .Where(p => p.OfflinePaymentId == voidDto.PaymentId);

            if (societyScope.HasValue)
            {
                query = query.Where(p => p.SocietyId == societyScope.Value);
            }

            var payment = await query.FirstOrDefaultAsync();

            if (payment == null)
            {
                return new OfflinePaymentResponseDto
                {
                    Success = false,
                    Message = "Payment not found"
                };
            }

            if (payment.IsVoided)
            {
                return new OfflinePaymentResponseDto
                {
                    Success = false,
                    Message = "Payment is already voided"
                };
            }

            // Void the payment
            payment.IsVoided = true;
            payment.VoidedAt = DateTime.UtcNow;
            payment.VoidedBy = currentUserId;
            payment.VoidReason = voidDto.Reason.Trim();
            payment.Status = "Voided";

            // Reverse from ledger if requested and payment was posted
            if (voidDto.ReverseFromLedger && payment.IsPostedToLedger && payment.LedgerEntryId.HasValue)
            {
                var reversalId = await ReverseLedgerEntryAsync(payment, currentUserId, voidDto.Reason);
                if (reversalId.HasValue)
                {
                    payment.IsLedgerReversed = true;
                    payment.ReversalLedgerEntryId = reversalId;
                }
            }

            await _context.SaveChangesAsync();

            // Update bill status
            await UpdateBillStatusAsync(payment.BillId);

            // Update daily collection summary (subtract)
            await UpdateDailyCollectionSummaryAsync(payment.SocietyId, payment.PaymentDate.Date, -payment.Amount, payment.PaymentMethod);

            var paymentDto = await GetPaymentDtoAsync(payment.OfflinePaymentId);

            _logger.LogInformation("Offline payment voided: {PaymentId} by user: {UserId}, Reason: {Reason}",
                payment.OfflinePaymentId, currentUserId, voidDto.Reason);

            return new OfflinePaymentResponseDto
            {
                Success = true,
                Message = "Payment voided successfully",
                Payment = paymentDto
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error voiding offline payment: {PaymentId}", voidDto.PaymentId);
            return new OfflinePaymentResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while voiding payment"
            };
        }
    }

    public async Task<OfflinePaymentResponseDto> SearchPaymentsAsync(OfflinePaymentSearchDto searchDto, Guid? societyScope = null)
    {
        try
        {
            var query = _context.OfflinePayments
                .Include(p => p.Bill)
                .Include(p => p.Unit)
                .Include(p => p.CreatedByUser)
                .AsQueryable();

            if (societyScope.HasValue)
            {
                query = query.Where(p => p.SocietyId == societyScope.Value);
            }

            // Apply filters
            if (!string.IsNullOrWhiteSpace(searchDto.SearchTerm))
            {
                var searchTerm = searchDto.SearchTerm.ToLower();
                query = query.Where(p =>
                    (p.ReferenceNumber != null && p.ReferenceNumber.ToLower().Contains(searchTerm)) ||
                    (p.ChequeNumber != null && p.ChequeNumber.ToLower().Contains(searchTerm)) ||
                    (p.PayerName != null && p.PayerName.ToLower().Contains(searchTerm)) ||
                    (p.Bill.BillNumber != null && p.Bill.BillNumber.ToLower().Contains(searchTerm)));
            }

            if (searchDto.UnitId.HasValue)
            {
                query = query.Where(p => p.UnitId == searchDto.UnitId.Value);
            }

            if (searchDto.BillId.HasValue)
            {
                query = query.Where(p => p.BillId == searchDto.BillId.Value);
            }

            if (!string.IsNullOrWhiteSpace(searchDto.PaymentMethod))
            {
                query = query.Where(p => p.PaymentMethod == searchDto.PaymentMethod);
            }

            if (!string.IsNullOrWhiteSpace(searchDto.Status))
            {
                query = query.Where(p => p.Status == searchDto.Status);
            }

            if (searchDto.PaymentFromDate.HasValue)
            {
                query = query.Where(p => p.PaymentDate >= searchDto.PaymentFromDate.Value);
            }

            if (searchDto.PaymentToDate.HasValue)
            {
                query = query.Where(p => p.PaymentDate <= searchDto.PaymentToDate.Value);
            }

            if (searchDto.MinAmount.HasValue)
            {
                query = query.Where(p => p.Amount >= searchDto.MinAmount.Value);
            }

            if (searchDto.MaxAmount.HasValue)
            {
                query = query.Where(p => p.Amount <= searchDto.MaxAmount.Value);
            }

            if (searchDto.IsChequeCleared.HasValue)
            {
                if (searchDto.IsChequeCleared.Value)
                {
                    query = query.Where(p => p.ChequeStatus == "Cleared");
                }
                else
                {
                    query = query.Where(p => p.ChequeStatus != null && p.ChequeStatus != "Cleared");
                }
            }

            if (searchDto.IsPostedToLedger.HasValue)
            {
                query = query.Where(p => p.IsPostedToLedger == searchDto.IsPostedToLedger.Value);
            }

            if (searchDto.HasReceipt.HasValue)
            {
                if (searchDto.HasReceipt.Value)
                {
                    query = query.Where(p => p.ReceiptId != null);
                }
                else
                {
                    query = query.Where(p => p.ReceiptId == null);
                }
            }

            if (searchDto.RecordedBy.HasValue)
            {
                query = query.Where(p => p.CreatedBy == searchDto.RecordedBy.Value);
            }

            // Exclude voided by default unless searching for specific status
            if (string.IsNullOrWhiteSpace(searchDto.Status) || searchDto.Status != "Voided")
            {
                query = query.Where(p => !p.IsVoided);
            }

            // Apply sorting
            query = searchDto.SortBy?.ToLower() switch
            {
                "amount" => searchDto.SortDescending
                    ? query.OrderByDescending(p => p.Amount)
                    : query.OrderBy(p => p.Amount),
                "paymentmethod" => searchDto.SortDescending
                    ? query.OrderByDescending(p => p.PaymentMethod)
                    : query.OrderBy(p => p.PaymentMethod),
                "status" => searchDto.SortDescending
                    ? query.OrderByDescending(p => p.Status)
                    : query.OrderBy(p => p.Status),
                "createdat" => searchDto.SortDescending
                    ? query.OrderByDescending(p => p.CreatedAt)
                    : query.OrderBy(p => p.CreatedAt),
                _ => searchDto.SortDescending
                    ? query.OrderByDescending(p => p.PaymentDate)
                    : query.OrderBy(p => p.PaymentDate)
            };

            var totalCount = await query.CountAsync();
            var totalPages = (int)Math.Ceiling(totalCount / (double)searchDto.PageSize);

            var payments = await query
                .Skip((searchDto.PageNumber - 1) * searchDto.PageSize)
                .Take(searchDto.PageSize)
                .ToListAsync();

            var paymentDtos = new List<OfflinePaymentDto>();
            foreach (var payment in payments)
            {
                var dto = await GetPaymentDtoAsync(payment.OfflinePaymentId);
                if (dto != null)
                {
                    paymentDtos.Add(dto);
                }
            }

            return new OfflinePaymentResponseDto
            {
                Success = true,
                Message = "Payments retrieved successfully",
                Payments = paymentDtos,
                TotalCount = totalCount,
                PageNumber = searchDto.PageNumber,
                PageSize = searchDto.PageSize,
                TotalPages = totalPages,
                HasNextPage = searchDto.PageNumber < totalPages,
                HasPreviousPage = searchDto.PageNumber > 1
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error searching offline payments");
            return new OfflinePaymentResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while searching payments"
            };
        }
    }

    public async Task<OfflinePaymentResponseDto> UpdateChequeClearanceAsync(ChequeClearanceDto clearanceDto, Guid currentUserId, Guid? societyScope = null)
    {
        try
        {
            var query = _context.OfflinePayments
                .Include(p => p.Bill)
                .Where(p => p.OfflinePaymentId == clearanceDto.PaymentId && p.PaymentMethod == "Cheque");

            if (societyScope.HasValue)
            {
                query = query.Where(p => p.SocietyId == societyScope.Value);
            }

            var payment = await query.FirstOrDefaultAsync();

            if (payment == null)
            {
                return new OfflinePaymentResponseDto
                {
                    Success = false,
                    Message = "Cheque payment not found"
                };
            }

            if (payment.IsVoided)
            {
                return new OfflinePaymentResponseDto
                {
                    Success = false,
                    Message = "Cannot update voided payment"
                };
            }

            if (clearanceDto.Action.Equals("Cleared", StringComparison.OrdinalIgnoreCase))
            {
                payment.ChequeStatus = "Cleared";
                payment.ChequeClearedAt = clearanceDto.ClearanceDate ?? DateTime.UtcNow;
                payment.Status = "Completed";
                payment.Notes = string.IsNullOrEmpty(payment.Notes)
                    ? clearanceDto.Notes
                    : $"{payment.Notes}\n{clearanceDto.Notes}";

                // Post to ledger now that cheque is cleared
                if (!payment.IsPostedToLedger)
                {
                    var ledgerEntryId = await PostToLedgerInternalAsync(payment, payment.Bill, currentUserId);
                    if (ledgerEntryId.HasValue)
                    {
                        payment.IsPostedToLedger = true;
                        payment.LedgerEntryId = ledgerEntryId;
                        payment.LedgerPostedAt = DateTime.UtcNow;
                    }
                }

                // Update cheque tracking
                var chequeTracking = await _context.ChequeTrackings
                    .FirstOrDefaultAsync(c => c.OfflinePaymentId == payment.OfflinePaymentId);

                if (chequeTracking != null)
                {
                    chequeTracking.Status = "Cleared";
                    chequeTracking.ClearedAt = clearanceDto.ClearanceDate ?? DateTime.UtcNow;
                    chequeTracking.Notes = clearanceDto.Notes;
                    chequeTracking.UpdatedAt = DateTime.UtcNow;
                    chequeTracking.UpdatedBy = currentUserId;
                }
            }
            else if (clearanceDto.Action.Equals("Bounced", StringComparison.OrdinalIgnoreCase))
            {
                payment.ChequeStatus = "Bounced";
                payment.Status = "Bounced";
                payment.BounceReason = clearanceDto.BounceReason;
                payment.BounceCharges = clearanceDto.BounceCharges;
                payment.Notes = string.IsNullOrEmpty(payment.Notes)
                    ? $"Bounced: {clearanceDto.BounceReason}"
                    : $"{payment.Notes}\nBounced: {clearanceDto.BounceReason}";

                // Update cheque tracking
                var chequeTracking = await _context.ChequeTrackings
                    .FirstOrDefaultAsync(c => c.OfflinePaymentId == payment.OfflinePaymentId);

                if (chequeTracking != null)
                {
                    chequeTracking.Status = "Bounced";
                    chequeTracking.BouncedAt = DateTime.UtcNow;
                    chequeTracking.BounceReason = clearanceDto.BounceReason;
                    chequeTracking.BounceCharges = clearanceDto.BounceCharges;
                    chequeTracking.BounceCount += 1;
                    chequeTracking.Notes = clearanceDto.Notes;
                    chequeTracking.UpdatedAt = DateTime.UtcNow;
                    chequeTracking.UpdatedBy = currentUserId;
                }

                // Update daily collection summary (remove bounced cheque)
                await UpdateDailyCollectionSummaryAsync(payment.SocietyId, payment.PaymentDate.Date, -payment.Amount, payment.PaymentMethod);
            }

            payment.UpdatedAt = DateTime.UtcNow;
            payment.UpdatedBy = currentUserId;

            await _context.SaveChangesAsync();

            // Update bill status
            await UpdateBillStatusAsync(payment.BillId);

            var paymentDto = await GetPaymentDtoAsync(payment.OfflinePaymentId);

            _logger.LogInformation("Cheque clearance updated: {PaymentId}, Action: {Action} by user: {UserId}",
                payment.OfflinePaymentId, clearanceDto.Action, currentUserId);

            return new OfflinePaymentResponseDto
            {
                Success = true,
                Message = $"Cheque {clearanceDto.Action.ToLower()} successfully",
                Payment = paymentDto
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating cheque clearance: {PaymentId}", clearanceDto.PaymentId);
            return new OfflinePaymentResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while updating cheque clearance"
            };
        }
    }

    public async Task<ReconciliationResultDto> ReconcileLedgerAsync(LedgerReconciliationDto reconciliationDto, Guid societyId, Guid currentUserId)
    {
        try
        {
            var result = new ReconciliationResultDto
            {
                FromDate = reconciliationDto.FromDate,
                ToDate = reconciliationDto.ToDate,
                UnitId = reconciliationDto.UnitId
            };

            // Get all offline payments in the date range
            var paymentsQuery = _context.OfflinePayments
                .Where(p => p.SocietyId == societyId &&
                           p.PaymentDate >= reconciliationDto.FromDate &&
                           p.PaymentDate <= reconciliationDto.ToDate &&
                           !p.IsVoided &&
                           p.Status != "Bounced");

            if (reconciliationDto.UnitId.HasValue)
            {
                paymentsQuery = paymentsQuery.Where(p => p.UnitId == reconciliationDto.UnitId.Value);

                var unit = await _context.Units.FindAsync(reconciliationDto.UnitId.Value);
                result.UnitNumber = unit?.UnitNumber;
            }

            var payments = await paymentsQuery.ToListAsync();

            // Get all ledger entries (credits) in the date range
            var ledgerQuery = _context.UnitLedgers
                .Where(l => l.SocietyId == societyId &&
                           l.TransactionDate >= reconciliationDto.FromDate &&
                           l.TransactionDate <= reconciliationDto.ToDate &&
                           l.EntryType == "Credit" &&
                           l.TransactionType == "Payment" &&
                           !l.IsReversed);

            if (reconciliationDto.UnitId.HasValue)
            {
                ledgerQuery = ledgerQuery.Where(l => l.UnitId == reconciliationDto.UnitId.Value);
            }

            var ledgerEntries = await ledgerQuery.ToListAsync();

            result.TotalPayments = payments.Count;
            result.TotalPaymentAmount = payments.Sum(p => p.Amount);
            result.TotalLedgerAmount = ledgerEntries.Sum(l => l.Amount);
            result.PaymentsPostedToLedger = payments.Count(p => p.IsPostedToLedger);
            result.PaymentsNotInLedger = payments.Count(p => !p.IsPostedToLedger);
            result.Variance = result.TotalPaymentAmount - result.TotalLedgerAmount;
            result.IsReconciled = Math.Abs(result.Variance) < 0.01m;

            // Find discrepancies
            var discrepancies = new List<ReconciliationDiscrepancyDto>();

            // Payments not posted to ledger
            foreach (var payment in payments.Where(p => !p.IsPostedToLedger))
            {
                result.UnpostedPayments.Add(new UnpostedPaymentDto
                {
                    PaymentId = payment.OfflinePaymentId,
                    Amount = payment.Amount,
                    PaymentDate = payment.PaymentDate,
                    PaymentMethod = payment.PaymentMethod,
                    ReferenceNumber = payment.ReferenceNumber,
                    Reason = payment.PaymentMethod == "Cheque" && payment.ChequeStatus != "Cleared"
                        ? "Cheque not cleared"
                        : "Not posted to ledger"
                });

                discrepancies.Add(new ReconciliationDiscrepancyDto
                {
                    DiscrepancyType = "PaymentNotInLedger",
                    PaymentId = payment.OfflinePaymentId,
                    PaymentAmount = payment.Amount,
                    PaymentDate = payment.PaymentDate,
                    Description = $"Payment of {payment.Amount:C} not posted to ledger",
                    SuggestedAction = "Post payment to ledger"
                });
            }

            // Auto-reconcile if requested
            if (reconciliationDto.AutoReconcile && reconciliationDto.IncludeUnpostedPayments)
            {
                var autoReconciled = 0;
                foreach (var payment in payments.Where(p => !p.IsPostedToLedger &&
                    (p.PaymentMethod != "Cheque" || p.ChequeStatus == "Cleared")))
                {
                    var bill = await _context.Bills.FindAsync(payment.BillId);
                    if (bill != null)
                    {
                        var ledgerEntryId = await PostToLedgerInternalAsync(payment, bill, currentUserId);
                        if (ledgerEntryId.HasValue)
                        {
                            payment.IsPostedToLedger = true;
                            payment.LedgerEntryId = ledgerEntryId;
                            payment.LedgerPostedAt = DateTime.UtcNow;
                            autoReconciled++;
                        }
                    }
                }

                if (autoReconciled > 0)
                {
                    await _context.SaveChangesAsync();
                    result.AutoReconciled = autoReconciled;
                }
            }

            result.Discrepancies = discrepancies;
            result.LedgerEntriesWithoutPayment = 0; // Could be enhanced to check for orphan entries
            result.Success = true;
            result.Message = result.IsReconciled
                ? "Ledger reconciliation completed successfully"
                : $"Reconciliation completed with variance of {result.Variance:C}";

            _logger.LogInformation("Ledger reconciliation performed for society: {SocietyId}, Variance: {Variance}",
                societyId, result.Variance);

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error reconciling ledger for society: {SocietyId}", societyId);
            return new ReconciliationResultDto
            {
                Success = false,
                Message = "An unexpected error occurred during reconciliation"
            };
        }
    }

    public async Task<OfflinePaymentStatsDto> GetPaymentStatisticsAsync(Guid societyId, DateTime? fromDate = null, DateTime? toDate = null)
    {
        try
        {
            var query = _context.OfflinePayments
                .Where(p => p.SocietyId == societyId);

            if (fromDate.HasValue)
            {
                query = query.Where(p => p.PaymentDate >= fromDate.Value);
            }

            if (toDate.HasValue)
            {
                query = query.Where(p => p.PaymentDate <= toDate.Value);
            }

            var payments = await query.ToListAsync();

            var stats = new OfflinePaymentStatsDto
            {
                TotalPayments = payments.Count(p => !p.IsVoided),
                TotalAmount = payments.Where(p => !p.IsVoided && p.Status != "Bounced").Sum(p => p.Amount),
                CashPayments = payments.Count(p => p.PaymentMethod == "Cash" && !p.IsVoided),
                CashAmount = payments.Where(p => p.PaymentMethod == "Cash" && !p.IsVoided).Sum(p => p.Amount),
                ChequePayments = payments.Count(p => p.PaymentMethod == "Cheque" && !p.IsVoided),
                ChequeAmount = payments.Where(p => p.PaymentMethod == "Cheque" && !p.IsVoided && p.ChequeStatus != "Bounced").Sum(p => p.Amount),
                ChequesCleared = payments.Count(p => p.PaymentMethod == "Cheque" && p.ChequeStatus == "Cleared"),
                ChequesPending = payments.Count(p => p.PaymentMethod == "Cheque" && p.ChequeStatus == "Pending"),
                ChequesBounced = payments.Count(p => p.PaymentMethod == "Cheque" && p.ChequeStatus == "Bounced"),
                BankTransfers = payments.Count(p => new[] { "BankTransfer", "NEFT", "RTGS", "IMPS" }.Contains(p.PaymentMethod) && !p.IsVoided),
                BankTransferAmount = payments.Where(p => new[] { "BankTransfer", "NEFT", "RTGS", "IMPS" }.Contains(p.PaymentMethod) && !p.IsVoided).Sum(p => p.Amount),
                UpiPayments = payments.Count(p => p.PaymentMethod == "UPI" && !p.IsVoided),
                UpiAmount = payments.Where(p => p.PaymentMethod == "UPI" && !p.IsVoided).Sum(p => p.Amount),
                PaymentsPostedToLedger = payments.Count(p => p.IsPostedToLedger && !p.IsVoided),
                PaymentsNotPosted = payments.Count(p => !p.IsPostedToLedger && !p.IsVoided),
                VoidedPayments = payments.Count(p => p.IsVoided),
                VoidedAmount = payments.Where(p => p.IsVoided).Sum(p => p.Amount)
            };

            // Method breakdown
            var methodGroups = payments
                .Where(p => !p.IsVoided && p.Status != "Bounced")
                .GroupBy(p => p.PaymentMethod)
                .Select(g => new PaymentMethodBreakdownDto
                {
                    PaymentMethod = g.Key,
                    Count = g.Count(),
                    TotalAmount = g.Sum(p => p.Amount),
                    Percentage = stats.TotalAmount > 0 ? (g.Sum(p => p.Amount) / stats.TotalAmount) * 100 : 0
                })
                .ToList();

            stats.MethodBreakdown = methodGroups;

            // Daily collections (last 30 days or specified range)
            var dailyStart = fromDate ?? DateTime.Today.AddDays(-30);
            var dailyEnd = toDate ?? DateTime.Today;

            var dailyCollections = payments
                .Where(p => !p.IsVoided && p.Status != "Bounced" && p.PaymentDate >= dailyStart && p.PaymentDate <= dailyEnd)
                .GroupBy(p => p.PaymentDate.Date)
                .Select(g => new DailyCollectionDto
                {
                    Date = g.Key,
                    PaymentCount = g.Count(),
                    TotalAmount = g.Sum(p => p.Amount),
                    CashAmount = g.Where(p => p.PaymentMethod == "Cash").Sum(p => p.Amount),
                    ChequeAmount = g.Where(p => p.PaymentMethod == "Cheque").Sum(p => p.Amount),
                    OnlineAmount = g.Where(p => new[] { "BankTransfer", "NEFT", "RTGS", "IMPS", "UPI" }.Contains(p.PaymentMethod)).Sum(p => p.Amount)
                })
                .OrderByDescending(d => d.Date)
                .ToList();

            stats.DailyCollections = dailyCollections;

            return stats;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting payment statistics for society: {SocietyId}", societyId);
            return new OfflinePaymentStatsDto();
        }
    }

    public async Task<List<OfflinePaymentSummaryDto>> GetPendingChequesAsync(Guid societyId)
    {
        try
        {
            var pendingCheques = await _context.OfflinePayments
                .Include(p => p.Bill)
                .Include(p => p.Unit)
                .Where(p => p.SocietyId == societyId &&
                           p.PaymentMethod == "Cheque" &&
                           p.ChequeStatus == "Pending" &&
                           !p.IsVoided)
                .OrderBy(p => p.ChequeDate)
                .ToListAsync();

            var summaries = pendingCheques.Select(p => new OfflinePaymentSummaryDto
            {
                PaymentId = p.OfflinePaymentId,
                BillNumber = p.Bill?.BillNumber,
                UnitNumber = p.Unit?.UnitNumber,
                Amount = p.Amount,
                PaymentDate = p.PaymentDate,
                PaymentMethod = p.PaymentMethod,
                ReferenceNumber = p.ChequeNumber,
                Status = p.Status,
                IsPostedToLedger = p.IsPostedToLedger,
                HasReceipt = p.ReceiptId.HasValue,
                ChequeStatus = p.ChequeStatus
            }).ToList();

            return summaries;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting pending cheques for society: {SocietyId}", societyId);
            return new List<OfflinePaymentSummaryDto>();
        }
    }

    public async Task<OfflinePaymentResponseDto> PostPaymentToLedgerAsync(Guid paymentId, Guid currentUserId)
    {
        try
        {
            var payment = await _context.OfflinePayments
                .Include(p => p.Bill)
                .FirstOrDefaultAsync(p => p.OfflinePaymentId == paymentId);

            if (payment == null)
            {
                return new OfflinePaymentResponseDto
                {
                    Success = false,
                    Message = "Payment not found"
                };
            }

            if (payment.IsVoided)
            {
                return new OfflinePaymentResponseDto
                {
                    Success = false,
                    Message = "Cannot post voided payment to ledger"
                };
            }

            if (payment.IsPostedToLedger)
            {
                return new OfflinePaymentResponseDto
                {
                    Success = false,
                    Message = "Payment already posted to ledger"
                };
            }

            if (payment.PaymentMethod == "Cheque" && payment.ChequeStatus != "Cleared")
            {
                return new OfflinePaymentResponseDto
                {
                    Success = false,
                    Message = "Cannot post cheque payment to ledger until cheque is cleared"
                };
            }

            var ledgerEntryId = await PostToLedgerInternalAsync(payment, payment.Bill, currentUserId);

            if (!ledgerEntryId.HasValue)
            {
                return new OfflinePaymentResponseDto
                {
                    Success = false,
                    Message = "Failed to post payment to ledger"
                };
            }

            payment.IsPostedToLedger = true;
            payment.LedgerEntryId = ledgerEntryId;
            payment.LedgerPostedAt = DateTime.UtcNow;
            payment.UpdatedAt = DateTime.UtcNow;
            payment.UpdatedBy = currentUserId;

            await _context.SaveChangesAsync();

            var paymentDto = await GetPaymentDtoAsync(payment.OfflinePaymentId);

            _logger.LogInformation("Payment posted to ledger: {PaymentId} by user: {UserId}",
                payment.OfflinePaymentId, currentUserId);

            return new OfflinePaymentResponseDto
            {
                Success = true,
                Message = "Payment posted to ledger successfully",
                Payment = paymentDto,
                LedgerEntryId = ledgerEntryId
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error posting payment to ledger: {PaymentId}", paymentId);
            return new OfflinePaymentResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while posting to ledger"
            };
        }
    }

    public async Task<BulkOfflinePaymentResponseDto> RecordBulkPaymentsAsync(BulkOfflinePaymentDto bulkDto, Guid societyId, Guid currentUserId)
    {
        var response = new BulkOfflinePaymentResponseDto
        {
            TotalRequested = bulkDto.Payments.Count
        };

        var batchId = Guid.NewGuid().ToString("N")[..8];
        decimal totalAmount = 0;

        foreach (var paymentDto in bulkDto.Payments)
        {
            paymentDto.GenerateReceipt = bulkDto.GenerateReceipts;
            paymentDto.PostToLedger = bulkDto.PostToLedger;

            var result = await RecordPaymentAsync(paymentDto, societyId, currentUserId);

            var bulkResult = new BulkPaymentResultDto
            {
                BillId = paymentDto.BillId,
                Amount = paymentDto.Amount,
                Success = result.Success
            };

            if (result.Success && result.Payment != null)
            {
                bulkResult.PaymentId = result.Payment.PaymentId;
                bulkResult.BillNumber = result.Payment.BillNumber;
                bulkResult.ReceiptId = result.ReceiptId;
                bulkResult.ReceiptNumber = result.ReceiptNumber;
                response.ProcessedSuccessfully++;
                totalAmount += paymentDto.Amount;

                // Update batch ID
                var payment = await _context.OfflinePayments.FindAsync(result.Payment.PaymentId);
                if (payment != null)
                {
                    payment.BatchId = batchId;
                }
            }
            else
            {
                bulkResult.ErrorMessage = result.Message;
                response.Failed++;
                response.Errors.Add($"Bill {paymentDto.BillId}: {result.Message}");
            }

            response.Results.Add(bulkResult);
        }

        await _context.SaveChangesAsync();

        response.TotalAmountProcessed = totalAmount;
        response.Success = response.ProcessedSuccessfully > 0;
        response.Message = $"Processed {response.ProcessedSuccessfully} of {response.TotalRequested} payments. Total: {totalAmount:C}";

        _logger.LogInformation("Bulk payment processing completed: {BatchId}, Success: {Success}, Failed: {Failed}",
            batchId, response.ProcessedSuccessfully, response.Failed);

        return response;
    }

    public async Task<OfflinePaymentResponseDto> GetBillPaymentsAsync(Guid billId, Guid? societyScope = null)
    {
        try
        {
            var query = _context.OfflinePayments
                .Where(p => p.BillId == billId && !p.IsVoided);

            if (societyScope.HasValue)
            {
                query = query.Where(p => p.SocietyId == societyScope.Value);
            }

            var payments = await query.OrderByDescending(p => p.PaymentDate).ToListAsync();

            var paymentDtos = new List<OfflinePaymentDto>();
            foreach (var payment in payments)
            {
                var dto = await GetPaymentDtoAsync(payment.OfflinePaymentId);
                if (dto != null)
                {
                    paymentDtos.Add(dto);
                }
            }

            return new OfflinePaymentResponseDto
            {
                Success = true,
                Message = "Bill payments retrieved successfully",
                Payments = paymentDtos,
                TotalCount = paymentDtos.Count
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting payments for bill: {BillId}", billId);
            return new OfflinePaymentResponseDto
            {
                Success = false,
                Message = "An unexpected error occurred while retrieving bill payments"
            };
        }
    }

    public async Task<OfflinePaymentResponseDto> GetUnitPaymentsAsync(Guid unitId, OfflinePaymentSearchDto searchDto, Guid? societyScope = null)
    {
        searchDto.UnitId = unitId;
        return await SearchPaymentsAsync(searchDto, societyScope);
    }

    #region Private Helper Methods

    private async Task<OfflinePaymentDto?> GetPaymentDtoAsync(Guid paymentId)
    {
        var payment = await _context.OfflinePayments
            .Include(p => p.Bill)
            .Include(p => p.Unit).ThenInclude(u => u.Owner)
            .Include(p => p.Society)
            .Include(p => p.Receipt)
            .Include(p => p.CreatedByUser)
            .Include(p => p.UpdatedByUser)
            .Include(p => p.VoidedByUser)
            .FirstOrDefaultAsync(p => p.OfflinePaymentId == paymentId);

        if (payment == null) return null;

        // Calculate total paid on bill
        var totalPaidOnBill = await _context.OfflinePayments
            .Where(p => p.BillId == payment.BillId && !p.IsVoided && p.Status != "Bounced")
            .SumAsync(p => p.Amount);

        return new OfflinePaymentDto
        {
            PaymentId = payment.OfflinePaymentId,
            BillId = payment.BillId,
            BillNumber = payment.Bill?.BillNumber,
            UnitId = payment.UnitId,
            UnitNumber = payment.Unit?.UnitNumber,
            UnitOwnerName = payment.Unit?.Owner?.FullName,
            SocietyId = payment.SocietyId,
            SocietyName = payment.Society?.Name,
            Amount = payment.Amount,
            PaymentDate = payment.PaymentDate,
            PaymentMethod = payment.PaymentMethod,
            ReferenceNumber = payment.ReferenceNumber,
            Status = payment.Status,
            Notes = payment.Notes,
            ChequeNumber = payment.ChequeNumber,
            ChequeDate = payment.ChequeDate,
            ChequeBankName = payment.ChequeBankName,
            ChequeBranch = payment.ChequeBranch,
            ChequeStatus = payment.ChequeStatus,
            ChequeClearedAt = payment.ChequeClearedAt,
            BounceReason = payment.BounceReason,
            BounceCharges = payment.BounceCharges,
            BankName = payment.BankName,
            AccountNumber = payment.AccountNumber,
            TransactionId = payment.TransactionId,
            IfscCode = payment.IfscCode,
            UpiId = payment.UpiId,
            UpiTransactionId = payment.UpiTransactionId,
            PayerName = payment.PayerName,
            PayerPhone = payment.PayerPhone,
            ReceiptId = payment.ReceiptId,
            ReceiptNumber = payment.Receipt?.ReceiptNumber,
            ReceiptUrl = payment.Receipt?.PdfUrl,
            IsPostedToLedger = payment.IsPostedToLedger,
            LedgerEntryId = payment.LedgerEntryId,
            LedgerPostedAt = payment.LedgerPostedAt,
            IsVoided = payment.IsVoided,
            VoidedAt = payment.VoidedAt,
            VoidedBy = payment.VoidedBy,
            VoidedByName = payment.VoidedByUser?.FullName,
            VoidReason = payment.VoidReason,
            CreatedAt = payment.CreatedAt,
            CreatedBy = payment.CreatedBy,
            CreatedByName = payment.CreatedByUser?.FullName,
            UpdatedAt = payment.UpdatedAt,
            UpdatedBy = payment.UpdatedBy,
            UpdatedByName = payment.UpdatedByUser?.FullName,
            BillAmount = payment.Bill?.Amount ?? 0,
            BillTotalAmount = payment.Bill?.TotalAmount ?? 0,
            BillStatus = payment.Bill?.Status,
            TotalPaidOnBill = totalPaidOnBill,
            OutstandingOnBill = (payment.Bill?.TotalAmount ?? 0) - totalPaidOnBill
        };
    }

    private async Task<Guid?> PostToLedgerInternalAsync(OfflinePayment payment, Bill bill, Guid currentUserId)
    {
        try
        {
            var ledgerEntry = new UnitLedger
            {
                LedgerId = Guid.NewGuid(),
                UnitId = payment.UnitId,
                SocietyId = payment.SocietyId,
                TransactionType = "Payment",
                EntryType = "Credit",
                Amount = payment.Amount,
                Description = $"Offline Payment ({payment.PaymentMethod}) - Bill: {bill.BillNumber ?? bill.BillId.ToString()}",
                Mode = "Manual",
                BillId = payment.BillId,
                ReferenceNumber = payment.ReferenceNumber ?? payment.ChequeNumber,
                Notes = payment.Notes,
                TransactionDate = payment.PaymentDate,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = currentUserId,
                CreatedByName = "Admin"
            };

            // Calculate running balance
            var lastEntry = await _context.UnitLedgers
                .Where(l => l.UnitId == payment.UnitId && !l.IsReversed)
                .OrderByDescending(l => l.CreatedAt)
                .FirstOrDefaultAsync();

            var runningBalance = lastEntry?.RunningBalance ?? 0;
            ledgerEntry.RunningBalance = runningBalance - payment.Amount; // Credit reduces balance

            _context.UnitLedgers.Add(ledgerEntry);
            await _context.SaveChangesAsync();

            return ledgerEntry.LedgerId;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error posting offline payment to ledger: {PaymentId}", payment.OfflinePaymentId);
            return null;
        }
    }

    private async Task<Guid?> ReverseLedgerEntryAsync(OfflinePayment payment, Guid currentUserId, string reason)
    {
        try
        {
            if (!payment.LedgerEntryId.HasValue) return null;

            var originalEntry = await _context.UnitLedgers.FindAsync(payment.LedgerEntryId.Value);
            if (originalEntry == null) return null;

            var reversalEntry = new UnitLedger
            {
                LedgerId = Guid.NewGuid(),
                UnitId = payment.UnitId,
                SocietyId = payment.SocietyId,
                TransactionType = "PaymentReversal",
                EntryType = "Debit",
                Amount = payment.Amount,
                Description = $"Reversal - {reason}",
                Mode = "Manual",
                BillId = payment.BillId,
                ReferenceNumber = $"REV-{payment.ReferenceNumber ?? payment.OfflinePaymentId.ToString()[..8]}",
                Notes = $"Reversal of payment {payment.OfflinePaymentId}. Reason: {reason}",
                TransactionDate = DateTime.UtcNow,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = currentUserId,
                CreatedByName = "Admin"
            };

            // Calculate running balance
            var lastEntry = await _context.UnitLedgers
                .Where(l => l.UnitId == payment.UnitId && !l.IsReversed)
                .OrderByDescending(l => l.CreatedAt)
                .FirstOrDefaultAsync();

            var runningBalance = lastEntry?.RunningBalance ?? 0;
            reversalEntry.RunningBalance = runningBalance + payment.Amount; // Debit increases balance

            // Mark original entry as reversed
            originalEntry.IsReversed = true;
            originalEntry.ReversalLedgerId = reversalEntry.LedgerId;
            originalEntry.ReversalReason = reason;

            _context.UnitLedgers.Add(reversalEntry);
            await _context.SaveChangesAsync();

            return reversalEntry.LedgerId;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error reversing ledger entry for payment: {PaymentId}", payment.OfflinePaymentId);
            return null;
        }
    }

    private async Task UpdateBillStatusAsync(Guid billId)
    {
        try
        {
            var bill = await _context.Bills.FindAsync(billId);
            if (bill == null) return;

            var totalPaid = await _context.OfflinePayments
                .Where(p => p.BillId == billId && !p.IsVoided && p.Status != "Bounced")
                .SumAsync(p => p.Amount);

            if (totalPaid >= bill.TotalAmount)
            {
                bill.Status = "Paid";
            }
            else if (totalPaid > 0)
            {
                bill.Status = "PartiallyPaid";
            }
            else
            {
                bill.Status = "Pending";
            }

            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating bill status: {BillId}", billId);
        }
    }

    private async Task UpdateDailyCollectionSummaryAsync(Guid societyId, DateTime date, decimal amount, string paymentMethod)
    {
        try
        {
            var summary = await _context.DailyCollectionSummaries
                .FirstOrDefaultAsync(s => s.SocietyId == societyId && s.CollectionDate == date);

            if (summary == null)
            {
                summary = new DailyCollectionSummary
                {
                    SummaryId = Guid.NewGuid(),
                    SocietyId = societyId,
                    CollectionDate = date,
                    CreatedAt = DateTime.UtcNow
                };
                _context.DailyCollectionSummaries.Add(summary);
            }

            // Update counts and amounts based on payment method
            switch (paymentMethod.ToLower())
            {
                case "cash":
                    summary.CashCount += amount > 0 ? 1 : -1;
                    summary.CashAmount += amount;
                    break;
                case "cheque":
                    summary.ChequeCount += amount > 0 ? 1 : -1;
                    summary.ChequeAmount += amount;
                    break;
                case "banktransfer":
                case "neft":
                case "rtgs":
                case "imps":
                    summary.BankTransferCount += amount > 0 ? 1 : -1;
                    summary.BankTransferAmount += amount;
                    break;
                case "upi":
                    summary.UpiCount += amount > 0 ? 1 : -1;
                    summary.UpiAmount += amount;
                    break;
            }

            summary.TotalCount = summary.CashCount + summary.ChequeCount + summary.BankTransferCount + summary.UpiCount + summary.OnlinePaymentCount;
            summary.TotalAmount = summary.CashAmount + summary.ChequeAmount + summary.BankTransferAmount + summary.UpiAmount + summary.OnlinePaymentAmount;
            summary.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating daily collection summary for society: {SocietyId}", societyId);
        }
    }

    private async Task<(Guid?, string?)?> GenerateReceiptAsync(Guid paymentId, Guid currentUserId)
    {
        // This would integrate with existing ReceiptGenerationService
        // For now, returning null - can be implemented based on existing receipt service
        return null;
    }

    #endregion
}