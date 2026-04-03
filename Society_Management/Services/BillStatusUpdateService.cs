using Microsoft.EntityFrameworkCore;
using Society_Management.Data;
using Society_Management.Models.DTOs.Billing;
using Society_Management.Models.Entities;

namespace Society_Management.Services;

public interface IBillStatusUpdateService
{
    Task<BillStatusUpdateResponseDto> UpdateBillStatusAsync(BillStatusUpdateRequestDto request);
    Task<BillStatusUpdateResponseDto> UpdateBillStatusForPaymentAsync(Guid billId, decimal paymentAmount);
    Task<BillStatusUpdateResponseDto> ProcessAutomaticStatusUpdatesAsync();
    Task<BillStatusUpdateResponseDto> BulkUpdateBillStatusAsync(BulkBillStatusUpdateDto bulkUpdate, Guid userId);
    Task<BillStatusValidationDto> ValidateBillStatusAsync(Guid billId);
    Task<BillStatusSummaryDto> GetBillStatusSummaryAsync(Guid? societyId = null, DateTime? fromDate = null, DateTime? toDate = null);
    Task<List<BillStatusHistoryDto>> GetBillStatusHistoryAsync(Guid billId);
    Task<BillStatusReportDto> GenerateStatusReportAsync(Guid? societyId = null);
    Task<BillStatusPaymentSummaryDto> GetBillPaymentSummaryAsync(Guid billId);
}

public class BillStatusUpdateService : IBillStatusUpdateService
{
    private readonly SocietyManagementDbContext _context;
    private readonly ILogger<BillStatusUpdateService> _logger;
    private readonly BillStatusConfigurationDto _config;

    public BillStatusUpdateService(
        SocietyManagementDbContext context,
        ILogger<BillStatusUpdateService> logger)
    {
        _context = context;
        _logger = logger;
        _config = GetDefaultConfiguration();
    }

    public async Task<BillStatusUpdateResponseDto> UpdateBillStatusAsync(BillStatusUpdateRequestDto request)
    {
        try
        {
            var query = _context.Bills
                .Include(b => b.Payments)
                .Include(b => b.Unit)
                .AsQueryable();

            // Apply filters
            if (request.BillIds != null && request.BillIds.Any())
            {
                query = query.Where(b => request.BillIds.Contains(b.BillId));
            }

            if (request.SocietyId.HasValue)
            {
                query = query.Where(b => b.SocietyId == request.SocietyId.Value);
            }

            if (request.FromDate.HasValue)
            {
                query = query.Where(b => b.GeneratedAt >= request.FromDate.Value);
            }

            if (request.ToDate.HasValue)
            {
                query = query.Where(b => b.GeneratedAt <= request.ToDate.Value);
            }

            if (!string.IsNullOrEmpty(request.CurrentStatus))
            {
                query = query.Where(b => b.Status == request.CurrentStatus);
            }

            var bills = await query.ToListAsync();
            var results = new List<BillStatusUpdateResultDto>();
            var updatedCount = 0;

            foreach (var bill in bills)
            {
                var result = await UpdateSingleBillStatus(bill, request.ForceUpdate, "System Update", null);
                results.Add(result);
                if (result.WasUpdated) updatedCount++;
            }

            var summary = await CalculateStatusSummary(bills);

            _logger.LogInformation("Bill status update completed: Processed {Total}, Updated {Updated}",
                results.Count, updatedCount);

            return new BillStatusUpdateResponseDto
            {
                IsSuccess = true,
                TotalProcessed = results.Count,
                BillsUpdated = updatedCount,
                BillsSkipped = results.Count - updatedCount,
                Results = results,
                Summary = summary
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating bill statuses");
            return new BillStatusUpdateResponseDto
            {
                IsSuccess = false,
                ErrorMessage = ex.Message
            };
        }
    }

    public async Task<BillStatusUpdateResponseDto> UpdateBillStatusForPaymentAsync(Guid billId, decimal paymentAmount)
    {
        try
        {
            var bill = await _context.Bills
                .Include(b => b.Payments)
                .Include(b => b.Unit)
                .FirstOrDefaultAsync(b => b.BillId == billId);

            if (bill == null)
            {
                return new BillStatusUpdateResponseDto
                {
                    IsSuccess = false,
                    ErrorMessage = "Bill not found"
                };
            }

            var result = await UpdateSingleBillStatus(bill, true, "Payment Received", null, "PaymentReceived");
            
            return new BillStatusUpdateResponseDto
            {
                IsSuccess = true,
                TotalProcessed = 1,
                BillsUpdated = result.WasUpdated ? 1 : 0,
                BillsSkipped = result.WasUpdated ? 0 : 1,
                Results = new List<BillStatusUpdateResultDto> { result }
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating bill status for payment: {BillId}", billId);
            return new BillStatusUpdateResponseDto
            {
                IsSuccess = false,
                ErrorMessage = ex.Message
            };
        }
    }

    public async Task<BillStatusUpdateResponseDto> ProcessAutomaticStatusUpdatesAsync()
    {
        try
        {
            var today = DateTime.UtcNow.Date;
            
            // Get all bills that might need status updates
            var bills = await _context.Bills
                .Include(b => b.Payments)
                .Include(b => b.Unit)
                .Where(b => b.Status == "Pending" || b.Status == "Overdue")
                .ToListAsync();

            var results = new List<BillStatusUpdateResultDto>();
            var updatedCount = 0;

            foreach (var bill in bills)
            {
                var result = await UpdateSingleBillStatus(bill, false, "Automatic Update", null, "ScheduledUpdate");
                results.Add(result);
                if (result.WasUpdated) updatedCount++;
            }

            _logger.LogInformation("Automatic bill status update completed: Processed {Total}, Updated {Updated}",
                results.Count, updatedCount);

            return new BillStatusUpdateResponseDto
            {
                IsSuccess = true,
                TotalProcessed = results.Count,
                BillsUpdated = updatedCount,
                BillsSkipped = results.Count - updatedCount,
                Results = results
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in automatic bill status updates");
            return new BillStatusUpdateResponseDto
            {
                IsSuccess = false,
                ErrorMessage = ex.Message
            };
        }
    }

    public async Task<BillStatusUpdateResponseDto> BulkUpdateBillStatusAsync(BulkBillStatusUpdateDto bulkUpdate, Guid userId)
    {
        try
        {
            var results = new List<BillStatusUpdateResultDto>();
            var updatedCount = 0;

            foreach (var statusChange in bulkUpdate.StatusChanges)
            {
                var bill = await _context.Bills
                    .Include(b => b.Payments)
                    .Include(b => b.Unit)
                    .FirstOrDefaultAsync(b => b.BillId == statusChange.BillId);

                if (bill == null)
                {
                    results.Add(new BillStatusUpdateResultDto
                    {
                        BillId = statusChange.BillId,
                        BillNumber = "N/A",
                        UnitNumber = "N/A",
                        PreviousStatus = "Unknown",
                        NewStatus = statusChange.NewStatus,
                        WasUpdated = false,
                        UpdateReason = "Bill not found"
                    });
                    continue;
                }

                // Validate status change if requested
                if (bulkUpdate.ValidateBeforeUpdate)
                {
                    var validation = await ValidateBillStatusAsync(bill.BillId);
                    if (!validation.IsValid && !statusChange.ForceUpdate)
                    {
                        results.Add(new BillStatusUpdateResultDto
                        {
                            BillId = bill.BillId,
                            BillNumber = bill.BillNumber ?? "N/A",
                            UnitNumber = bill.Unit?.UnitNumber ?? "N/A",
                            PreviousStatus = bill.Status,
                            NewStatus = statusChange.NewStatus,
                            WasUpdated = false,
                            UpdateReason = string.Join("; ", validation.ValidationErrors)
                        });
                        continue;
                    }
                }

                var result = await UpdateBillStatusManually(bill, statusChange.NewStatus, 
                    statusChange.Reason ?? bulkUpdate.Reason ?? "Manual bulk update", userId);
                results.Add(result);
                if (result.WasUpdated) updatedCount++;
            }

            return new BillStatusUpdateResponseDto
            {
                IsSuccess = true,
                TotalProcessed = results.Count,
                BillsUpdated = updatedCount,
                BillsSkipped = results.Count - updatedCount,
                Results = results
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in bulk bill status update");
            return new BillStatusUpdateResponseDto
            {
                IsSuccess = false,
                ErrorMessage = ex.Message
            };
        }
    }

    public async Task<BillStatusValidationDto> ValidateBillStatusAsync(Guid billId)
    {
        try
        {
            var bill = await _context.Bills
                .Include(b => b.Payments)
                .FirstOrDefaultAsync(b => b.BillId == billId);

            if (bill == null)
            {
                return new BillStatusValidationDto
                {
                    BillId = billId,
                    IsValid = false,
                    ValidationErrors = new List<string> { "Bill not found" }
                };
            }

            var validation = new BillStatusValidationDto
            {
                BillId = billId,
                CurrentStatus = bill.Status,
                TotalAmount = bill.TotalAmount,
                DueDate = bill.DueDate
            };

            // Calculate payment totals
            var totalPaid = bill.Payments.Where(p => GetPaymentStatus(p.Status) == "Completed")
                                       .Sum(p => p.Amount ?? 0);
            validation.TotalPaid = totalPaid;

            // Determine recommended status
            var recommendedStatus = DetermineCorrectStatus(bill, totalPaid);
            validation.RecommendedStatus = recommendedStatus;

            // Check if current status is correct
            if (bill.Status != recommendedStatus)
            {
                validation.Warnings.Add($"Current status '{bill.Status}' should be '{recommendedStatus}'");
            }

            // Additional validations
            var today = DateTime.UtcNow.Date;
            validation.IsOverdue = bill.DueDate.Date < today;

            if (bill.Status == "Paid" && totalPaid < bill.TotalAmount - _config.PartialPaymentThreshold)
            {
                validation.ValidationErrors.Add("Bill marked as paid but payment amount is insufficient");
            }

            if (bill.Status == "Pending" && totalPaid >= bill.TotalAmount)
            {
                validation.ValidationErrors.Add("Bill has sufficient payments but status is still pending");
            }

            validation.IsValid = validation.ValidationErrors.Count == 0;
            return validation;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating bill status: {BillId}", billId);
            return new BillStatusValidationDto
            {
                BillId = billId,
                IsValid = false,
                ValidationErrors = new List<string> { "Validation error occurred" }
            };
        }
    }

    public async Task<BillStatusSummaryDto> GetBillStatusSummaryAsync(Guid? societyId = null, DateTime? fromDate = null, DateTime? toDate = null)
    {
        try
        {
            var query = _context.Bills
                .Include(b => b.Payments)
                .AsQueryable();

            if (societyId.HasValue)
            {
                query = query.Where(b => b.SocietyId == societyId.Value);
            }

            if (fromDate.HasValue)
            {
                query = query.Where(b => b.GeneratedAt >= fromDate.Value);
            }

            if (toDate.HasValue)
            {
                query = query.Where(b => b.GeneratedAt <= toDate.Value);
            }

            var bills = await query.ToListAsync();

            var summary = new BillStatusSummaryDto
            {
                TotalBills = bills.Count,
                PaidBills = bills.Count(b => b.Status == "Paid"),
                PendingBills = bills.Count(b => b.Status == "Pending"),
                OverdueBills = bills.Count(b => b.Status == "Overdue"),
                CancelledBills = bills.Count(b => b.Status == "Cancelled"),
                TotalAmount = bills.Sum(b => b.TotalAmount),
                LastStatusUpdate = DateTime.UtcNow
            };

            // Calculate paid and pending amounts
            var paidBills = bills.Where(b => b.Status == "Paid");
            var pendingBills = bills.Where(b => b.Status == "Pending");
            var overdueBills = bills.Where(b => b.Status == "Overdue");

            summary.TotalPaid = paidBills.Sum(b => b.TotalAmount);
            summary.TotalPending = pendingBills.Sum(b => b.TotalAmount);
            summary.TotalOverdue = overdueBills.Sum(b => b.TotalAmount);

            return summary;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting bill status summary");
            return new BillStatusSummaryDto();
        }
    }

    public async Task<List<BillStatusHistoryDto>> GetBillStatusHistoryAsync(Guid billId)
    {
        try
        {
            var history = await _context.BillStatusHistories
                .Include(h => h.UpdatedByUser)
                .Where(h => h.BillId == billId)
                .OrderByDescending(h => h.UpdatedAt)
                .Select(h => new BillStatusHistoryDto
                {
                    HistoryId = h.HistoryId,
                    BillId = h.BillId,
                    BillNumber = h.Bill.BillNumber ?? "N/A",
                    PreviousStatus = h.PreviousStatus,
                    NewStatus = h.NewStatus,
                    UpdateMethod = h.UpdateMethod,
                    UpdateReason = h.UpdateReason ?? string.Empty,
                    TotalAmount = h.TotalAmount,
                    TotalPaid = h.TotalPaid,
                    UpdatedAt = h.UpdatedAt,
                    UpdatedBy = h.UpdatedBy,
                    UpdatedByName = h.UpdatedByName
                })
                .ToListAsync();

            return history;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting bill status history: {BillId}", billId);
            return new List<BillStatusHistoryDto>();
        }
    }

    public async Task<BillStatusReportDto> GenerateStatusReportAsync(Guid? societyId = null)
    {
        try
        {
            var society = societyId.HasValue ? await _context.Societies.FindAsync(societyId.Value) : null;
            var summary = await GetBillStatusSummaryAsync(societyId);

            // Get monthly trends for the last 12 months
            var monthlyTrends = await GetMonthlyTrends(societyId);

            // Get status by unit type
            var statusByUnitType = await GetStatusByUnitType(societyId);

            // Get recent status changes
            var recentChanges = await GetRecentStatusChanges(societyId);

            return new BillStatusReportDto
            {
                SocietyId = societyId,
                SocietyName = society?.Name,
                ReportDate = DateTime.UtcNow,
                Summary = summary,
                MonthlyTrends = monthlyTrends,
                StatusByUnitType = statusByUnitType,
                RecentStatusChanges = recentChanges
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating status report");
            throw;
        }
    }

    public async Task<BillStatusPaymentSummaryDto> GetBillPaymentSummaryAsync(Guid billId)
    {
        try
        {
            var bill = await _context.Bills
                .Include(b => b.Payments)
                .FirstOrDefaultAsync(b => b.BillId == billId);

            if (bill == null)
            {
                throw new ArgumentException("Bill not found");
            }

            var payments = bill.Payments.Select(p => new PaymentDetailDto
            {
                PaymentId = p.PaymentId,
                Amount = p.Amount ?? 0,
                PaymentDate = p.CreatedAt,
                PaymentMethod = p.TxnId ?? "Unknown",
                Status = GetPaymentStatus(p.Status),
                TransactionReference = p.TxnId
            }).ToList();

            var totalPaid = payments.Where(p => p.Status == "Completed").Sum(p => p.Amount);

            return new BillStatusPaymentSummaryDto
            {
                BillId = billId,
                BillNumber = bill.BillNumber ?? "N/A",
                TotalAmount = bill.TotalAmount,
                Payments = payments,
                TotalPaid = totalPaid,
                RemainingAmount = bill.TotalAmount - totalPaid,
                IsFullyPaid = totalPaid >= bill.TotalAmount,
                LastPaymentDate = payments.OrderByDescending(p => p.PaymentDate).FirstOrDefault()?.PaymentDate
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting bill payment summary: {BillId}", billId);
            throw;
        }
    }

    private async Task<BillStatusUpdateResultDto> UpdateSingleBillStatus(Bill bill, bool forceUpdate, string updateReason, Guid? userId, string? triggerEvent = null)
    {
        var previousStatus = bill.Status;
        var totalPaid = bill.Payments.Where(p => GetPaymentStatus(p.Status) == "Completed")
                                   .Sum(p => p.Amount ?? 0);

        var correctStatus = DetermineCorrectStatus(bill, totalPaid);
        var today = DateTime.UtcNow.Date;
        var daysOverdue = Math.Max(0, (today - bill.DueDate.Date).Days);

        var result = new BillStatusUpdateResultDto
        {
            BillId = bill.BillId,
            BillNumber = bill.BillNumber ?? "N/A",
            UnitNumber = bill.Unit?.UnitNumber ?? "N/A",
            PreviousStatus = previousStatus,
            NewStatus = correctStatus,
            TotalAmount = bill.TotalAmount,
            TotalPaid = totalPaid,
            RemainingAmount = bill.TotalAmount - totalPaid,
            DueDate = bill.DueDate,
            DaysOverdue = daysOverdue,
            UpdateReason = updateReason,
            UpdatedAt = DateTime.UtcNow
        };

        // Update status if needed
        if (previousStatus != correctStatus || forceUpdate)
        {
            bill.Status = correctStatus;
            bill.UpdatedAt = DateTime.UtcNow;

            // Record status history
            await RecordStatusHistory(bill.BillId, previousStatus, correctStatus, "Automatic", updateReason, bill.TotalAmount, totalPaid, daysOverdue, userId, triggerEvent);

            result.WasUpdated = true;
            result.UpdateReason = $"Status updated from {previousStatus} to {correctStatus}: {updateReason}";

            _logger.LogInformation("Bill status updated: {BillId} from {Previous} to {New}", 
                bill.BillId, previousStatus, correctStatus);
        }
        else
        {
            result.WasUpdated = false;
            result.UpdateReason = $"Status already correct ({correctStatus})";
        }

        return result;
    }

    private async Task<BillStatusUpdateResultDto> UpdateBillStatusManually(Bill bill, string newStatus, string reason, Guid userId)
    {
        var previousStatus = bill.Status;
        var totalPaid = bill.Payments.Where(p => GetPaymentStatus(p.Status) == "Completed")
                                   .Sum(p => p.Amount ?? 0);
        var today = DateTime.UtcNow.Date;
        var daysOverdue = Math.Max(0, (today - bill.DueDate.Date).Days);

        var result = new BillStatusUpdateResultDto
        {
            BillId = bill.BillId,
            BillNumber = bill.BillNumber ?? "N/A",
            UnitNumber = bill.Unit?.UnitNumber ?? "N/A",
            PreviousStatus = previousStatus,
            NewStatus = newStatus,
            TotalAmount = bill.TotalAmount,
            TotalPaid = totalPaid,
            RemainingAmount = bill.TotalAmount - totalPaid,
            DueDate = bill.DueDate,
            DaysOverdue = daysOverdue,
            UpdateReason = reason,
            UpdatedAt = DateTime.UtcNow
        };

        if (previousStatus != newStatus)
        {
            bill.Status = newStatus;
            bill.UpdatedAt = DateTime.UtcNow;

            // Record status history
            await RecordStatusHistory(bill.BillId, previousStatus, newStatus, "Manual", reason, bill.TotalAmount, totalPaid, daysOverdue, userId, "ManualUpdate");

            result.WasUpdated = true;
            
            _logger.LogInformation("Bill status manually updated: {BillId} from {Previous} to {New} by user {UserId}", 
                bill.BillId, previousStatus, newStatus, userId);
        }
        else
        {
            result.WasUpdated = false;
            result.UpdateReason = "No status change needed";
        }

        return result;
    }

    private string DetermineCorrectStatus(Bill bill, decimal totalPaid)
    {
        var today = DateTime.UtcNow.Date;
        
        // If bill is cancelled, don't change it
        if (bill.Status == "Cancelled") return "Cancelled";

        // Check if fully paid
        if (totalPaid >= bill.TotalAmount - _config.PartialPaymentThreshold)
        {
            return "Paid";
        }

        // Check if overdue (considering grace period)
        var dueDateWithGrace = bill.DueDate.AddDays(_config.GracePeriodDays);
        if (today > dueDateWithGrace.Date)
        {
            return "Overdue";
        }

        // Default to pending
        return "Pending";
    }

    private async Task RecordStatusHistory(Guid billId, string previousStatus, string newStatus, string updateMethod, string reason, decimal totalAmount, decimal totalPaid, int daysOverdue, Guid? userId, string? triggerEvent)
    {
        try
        {
            string? updatedByName = null;
            if (userId.HasValue)
            {
                var user = await _context.Users.FindAsync(userId.Value);
                updatedByName = user?.FullName;
            }

            var history = new BillStatusHistory
            {
                HistoryId = Guid.NewGuid(),
                BillId = billId,
                PreviousStatus = previousStatus,
                NewStatus = newStatus,
                UpdateMethod = updateMethod,
                UpdateReason = reason,
                TotalAmount = totalAmount,
                TotalPaid = totalPaid,
                RemainingAmount = totalAmount - totalPaid,
                DaysOverdue = daysOverdue,
                UpdatedAt = DateTime.UtcNow,
                UpdatedBy = userId,
                UpdatedByName = updatedByName,
                TriggerEvent = triggerEvent,
                IsSystemGenerated = updateMethod == "Automatic"
            };

            _context.BillStatusHistories.Add(history);
            await _context.SaveChangesAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error recording status history for bill {BillId}", billId);
        }
    }

    private static string GetPaymentStatus(byte status)
    {
        return status switch
        {
            0 => "Pending",
            1 => "Completed",
            2 => "Failed",
            3 => "Cancelled",
            _ => "Unknown"
        };
    }

    private async Task<BillStatusSummaryDto> CalculateStatusSummary(List<Bill> bills)
    {
        var summary = new BillStatusSummaryDto
        {
            TotalBills = bills.Count,
            PaidBills = bills.Count(b => b.Status == "Paid"),
            PendingBills = bills.Count(b => b.Status == "Pending"),
            OverdueBills = bills.Count(b => b.Status == "Overdue"),
            CancelledBills = bills.Count(b => b.Status == "Cancelled"),
            TotalAmount = bills.Sum(b => b.TotalAmount),
            LastStatusUpdate = DateTime.UtcNow
        };

        summary.TotalPaid = bills.Where(b => b.Status == "Paid").Sum(b => b.TotalAmount);
        summary.TotalPending = bills.Where(b => b.Status == "Pending").Sum(b => b.TotalAmount);
        summary.TotalOverdue = bills.Where(b => b.Status == "Overdue").Sum(b => b.TotalAmount);

        return summary;
    }

    private async Task<List<BillStatusTrendDto>> GetMonthlyTrends(Guid? societyId)
    {
        // Implementation for monthly trends - simplified for brevity
        var trends = new List<BillStatusTrendDto>();
        
        for (int i = 11; i >= 0; i--)
        {
            var month = DateTime.UtcNow.AddMonths(-i);
            var monthStart = new DateTime(month.Year, month.Month, 1);
            var monthEnd = monthStart.AddMonths(1).AddDays(-1);

            var query = _context.Bills.AsQueryable();
            if (societyId.HasValue)
                query = query.Where(b => b.SocietyId == societyId.Value);

            var monthlyBills = await query
                .Where(b => b.GeneratedAt >= monthStart && b.GeneratedAt <= monthEnd)
                .ToListAsync();

            var trend = new BillStatusTrendDto
            {
                Year = month.Year,
                Month = month.Month,
                MonthName = month.ToString("MMMM yyyy"),
                TotalBills = monthlyBills.Count,
                PaidBills = monthlyBills.Count(b => b.Status == "Paid"),
                PendingBills = monthlyBills.Count(b => b.Status == "Pending"),
                OverdueBills = monthlyBills.Count(b => b.Status == "Overdue")
            };

            trend.PaymentRate = trend.TotalBills > 0 ? (decimal)trend.PaidBills / trend.TotalBills * 100 : 0;
            trends.Add(trend);
        }

        return trends;
    }

    private async Task<List<BillStatusByUnitTypeDto>> GetStatusByUnitType(Guid? societyId)
    {
        var query = _context.Bills
            .Include(b => b.Unit)
            .AsQueryable();

        if (societyId.HasValue)
            query = query.Where(b => b.SocietyId == societyId.Value);

        var statusByUnitType = await query
            .Where(b => !string.IsNullOrEmpty(b.Unit.UnitType))
            .GroupBy(b => b.Unit.UnitType)
            .Select(g => new BillStatusByUnitTypeDto
            {
                UnitType = g.Key!,
                TotalBills = g.Count(),
                PaidBills = g.Count(b => b.Status == "Paid"),
                PendingBills = g.Count(b => b.Status == "Pending"),
                OverdueBills = g.Count(b => b.Status == "Overdue")
            })
            .ToListAsync();

        // Calculate payment rate
        foreach (var item in statusByUnitType)
        {
            item.PaymentRate = item.TotalBills > 0 ? (decimal)item.PaidBills / item.TotalBills * 100 : 0;
        }

        return statusByUnitType;
    }

    private async Task<List<BillStatusUpdateResultDto>> GetRecentStatusChanges(Guid? societyId)
    {
        var query = _context.BillStatusHistories
            .Include(h => h.Bill)
            .Include(h => h.Bill.Unit)
            .AsQueryable();

        if (societyId.HasValue)
            query = query.Where(h => h.Bill.SocietyId == societyId.Value);

        var recentChanges = await query
            .OrderByDescending(h => h.UpdatedAt)
            .Take(10)
            .Select(h => new BillStatusUpdateResultDto
            {
                BillId = h.BillId,
                BillNumber = h.Bill.BillNumber ?? "N/A",
                UnitNumber = h.Bill.Unit != null ? h.Bill.Unit.UnitNumber : "N/A",
                PreviousStatus = h.PreviousStatus,
                NewStatus = h.NewStatus,
                TotalAmount = h.TotalAmount,
                TotalPaid = h.TotalPaid,
                RemainingAmount = h.RemainingAmount,
                DueDate = h.Bill.DueDate,
                DaysOverdue = h.DaysOverdue,
                WasUpdated = true,
                UpdateReason = h.UpdateReason ?? "No reason specified",
                UpdatedAt = h.UpdatedAt
            })
            .ToListAsync();

        return recentChanges;
    }

    private static BillStatusConfigurationDto GetDefaultConfiguration()
    {
        return new BillStatusConfigurationDto
        {
            GracePeriodDays = 0,
            AutoUpdateOnPayment = true,
            AutoUpdateOnDueDate = true,
            PartialPaymentThreshold = 0.01m,
            AllowManualOverride = true,
            ValidStatuses = new List<string> { "Pending", "Paid", "Overdue", "Cancelled" }
        };
    }
}