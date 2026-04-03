using Microsoft.EntityFrameworkCore;
using Society_Management.Data;
using Society_Management.Models.DTOs.Billing;
using Society_Management.Models.Entities;

namespace Society_Management.Services;

public interface ILateFeeCalculationService
{
    Task<LateFeeCalculationResponseDto> CalculateLateFeeAsync(LateFeeCalculationRequestDto request);
    Task<LateFeeCalculationResponseDto> CalculateLateFeeForBillAsync(Guid billId, bool forceRecalculation = false);
    Task<LateFeeCalculationResponseDto> CalculateLateFeeForSocietyAsync(Guid societyId, DateTime? calculationDate = null);
    Task<LateFeeCalculationResponseDto> ProcessDailyLateFeeCalculationAsync();
    Task<LateFeeCalculationResponseDto> ApplyManualLateFeeAdjustmentAsync(ManualLateFeeAdjustmentDto adjustment, Guid userId);
    Task<LateFeeStatsDto> GetLateFeeStatisticsAsync(Guid? societyId = null, DateTime? fromDate = null, DateTime? toDate = null);
    Task<List<LateFeeHistoryDto>> GetLateFeeHistoryAsync(Guid billId);
    Task<List<LateFeeScheduleDto>> GetLateFeeScheduleAsync(Guid? societyId = null);
}

public class LateFeeCalculationService : ILateFeeCalculationService
{
    private readonly SocietyManagementDbContext _context;
    private readonly ILogger<LateFeeCalculationService> _logger;
    private readonly IBillNotificationService _notificationService;

    public LateFeeCalculationService(
        SocietyManagementDbContext context,
        ILogger<LateFeeCalculationService> logger,
        IBillNotificationService notificationService)
    {
        _context = context;
        _logger = logger;
        _notificationService = notificationService;
    }

    public async Task<LateFeeCalculationResponseDto> CalculateLateFeeAsync(LateFeeCalculationRequestDto request)
    {
        try
        {
            if (request.BillId.HasValue)
            {
                return await CalculateLateFeeForBillAsync(request.BillId.Value, request.ForceRecalculation);
            }
            
            if (request.SocietyId.HasValue)
            {
                return await CalculateLateFeeForSocietyAsync(request.SocietyId.Value, request.CalculationDate);
            }

            return await ProcessDailyLateFeeCalculationAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calculating late fees for request");
            return new LateFeeCalculationResponseDto
            {
                IsSuccess = false,
                ErrorMessage = ex.Message
            };
        }
    }

    public async Task<LateFeeCalculationResponseDto> CalculateLateFeeForBillAsync(Guid billId, bool forceRecalculation = false)
    {
        try
        {
            var bill = await _context.Bills
                .Include(b => b.Unit)
                    .ThenInclude(u => u.PrimaryOwner)
                .Include(b => b.MaintenanceSetting)
                .Include(b => b.Society)
                .FirstOrDefaultAsync(b => b.BillId == billId);

            if (bill == null)
            {
                return new LateFeeCalculationResponseDto
                {
                    IsSuccess = false,
                    ErrorMessage = "Bill not found"
                };
            }

            var result = await CalculateLateFeeForSingleBill(bill, forceRecalculation);
            
            return new LateFeeCalculationResponseDto
            {
                IsSuccess = true,
                Result = result,
                Results = new List<LateFeeCalculationResultDto> { result },
                TotalProcessed = 1,
                BillsUpdated = result.WasUpdated ? 1 : 0,
                BillsSkipped = result.WasUpdated ? 0 : 1,
                TotalLateFees = result.CalculatedLateFee
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calculating late fee for bill {BillId}", billId);
            return new LateFeeCalculationResponseDto
            {
                IsSuccess = false,
                ErrorMessage = ex.Message
            };
        }
    }

    public async Task<LateFeeCalculationResponseDto> CalculateLateFeeForSocietyAsync(Guid societyId, DateTime? calculationDate = null)
    {
        try
        {
            var effectiveDate = calculationDate ?? DateTime.UtcNow;
            
            var bills = await GetOverdueBillsForSociety(societyId, effectiveDate);
            var results = new List<LateFeeCalculationResultDto>();
            var billsUpdated = 0;
            var totalLateFees = 0m;

            foreach (var bill in bills)
            {
                var result = await CalculateLateFeeForSingleBill(bill, false, effectiveDate);
                results.Add(result);
                
                if (result.WasUpdated)
                {
                    billsUpdated++;
                }
                
                totalLateFees += result.CalculatedLateFee;
            }

            return new LateFeeCalculationResponseDto
            {
                IsSuccess = true,
                Results = results,
                TotalProcessed = results.Count,
                BillsUpdated = billsUpdated,
                BillsSkipped = results.Count - billsUpdated,
                TotalLateFees = totalLateFees
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calculating late fees for society {SocietyId}", societyId);
            return new LateFeeCalculationResponseDto
            {
                IsSuccess = false,
                ErrorMessage = ex.Message
            };
        }
    }

    public async Task<LateFeeCalculationResponseDto> ProcessDailyLateFeeCalculationAsync()
    {
        try
        {
            var calculationDate = DateTime.UtcNow;
            _logger.LogInformation("Starting daily late fee calculation for {Date}", calculationDate.Date);

            // Get all societies with enabled late fee settings
            var societiesWithLateFees = await _context.MaintenanceSettings
                .Include(ms => ms.Society)
                .Where(ms => ms.EnableLateFee && ms.IsActive)
                .Select(ms => ms.SocietyId)
                .Distinct()
                .ToListAsync();

            var allResults = new List<LateFeeCalculationResultDto>();
            var totalBillsUpdated = 0;
            var totalLateFees = 0m;

            foreach (var societyId in societiesWithLateFees)
            {
                var societyResult = await CalculateLateFeeForSocietyAsync(societyId, calculationDate);
                
                if (societyResult.IsSuccess)
                {
                    allResults.AddRange(societyResult.Results);
                    totalBillsUpdated += societyResult.BillsUpdated;
                    totalLateFees += societyResult.TotalLateFees;
                }
            }

            // Send notifications for bills with new late fees
            var billsWithNewLateFees = allResults
                .Where(r => r.WasUpdated && r.CalculatedLateFee > 0)
                .Select(r => r.BillId)
                .ToList();

            if (billsWithNewLateFees.Any())
            {
                await _notificationService.SendOverdueNotificationsAsync();
            }

            _logger.LogInformation("Daily late fee calculation completed. Processed {Total}, Updated {Updated}, Total Fees: {Fees}",
                allResults.Count, totalBillsUpdated, totalLateFees);

            return new LateFeeCalculationResponseDto
            {
                IsSuccess = true,
                Results = allResults,
                TotalProcessed = allResults.Count,
                BillsUpdated = totalBillsUpdated,
                BillsSkipped = allResults.Count - totalBillsUpdated,
                TotalLateFees = totalLateFees
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during daily late fee calculation");
            return new LateFeeCalculationResponseDto
            {
                IsSuccess = false,
                ErrorMessage = ex.Message
            };
        }
    }

    public async Task<LateFeeCalculationResponseDto> ApplyManualLateFeeAdjustmentAsync(ManualLateFeeAdjustmentDto adjustment, Guid userId)
    {
        try
        {
            var bill = await _context.Bills
                .Include(b => b.Unit)
                .Include(b => b.MaintenanceSetting)
                .FirstOrDefaultAsync(b => b.BillId == adjustment.BillId);

            if (bill == null)
            {
                return new LateFeeCalculationResponseDto
                {
                    IsSuccess = false,
                    ErrorMessage = "Bill not found"
                };
            }

            var previousLateFee = bill.LateFeeAmount ?? 0;
            var newLateFee = adjustment.ReplaceExistingLateFee ? adjustment.LateFeeAmount : previousLateFee + adjustment.LateFeeAmount;
            
            // Update bill
            bill.LateFeeAmount = newLateFee;
            bill.TotalAmount = bill.Amount + bill.LateFeeAmount.GetValueOrDefault();
            bill.UpdatedAt = DateTime.UtcNow;

            // Record history
            await RecordLateFeeHistory(bill.BillId, previousLateFee, newLateFee, newLateFee, 
                "Manual Adjustment", adjustment.Reason ?? "Manual late fee adjustment", true, userId);

            await _context.SaveChangesAsync();

            var result = new LateFeeCalculationResultDto
            {
                BillId = bill.BillId,
                BillNumber = bill.BillNumber ?? "N/A",
                UnitNumber = bill.Unit?.UnitNumber ?? "N/A",
                OriginalAmount = bill.Amount,
                PreviousLateFee = previousLateFee,
                CalculatedLateFee = newLateFee,
                NewTotalAmount = bill.TotalAmount,
                CalculationDate = DateTime.UtcNow,
                LateFeeType = "Manual Adjustment",
                CalculationNotes = adjustment.Reason ?? "Manual adjustment applied",
                WasUpdated = true
            };

            _logger.LogInformation("Applied manual late fee adjustment: Bill {BillId}, Amount {Amount}", 
                adjustment.BillId, adjustment.LateFeeAmount);

            return new LateFeeCalculationResponseDto
            {
                IsSuccess = true,
                Result = result,
                Results = new List<LateFeeCalculationResultDto> { result },
                TotalProcessed = 1,
                BillsUpdated = 1,
                BillsSkipped = 0,
                TotalLateFees = newLateFee
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error applying manual late fee adjustment for bill {BillId}", adjustment.BillId);
            return new LateFeeCalculationResponseDto
            {
                IsSuccess = false,
                ErrorMessage = ex.Message
            };
        }
    }

    public async Task<LateFeeStatsDto> GetLateFeeStatisticsAsync(Guid? societyId = null, DateTime? fromDate = null, DateTime? toDate = null)
    {
        try
        {
            var effectiveFromDate = fromDate ?? DateTime.UtcNow.AddDays(-30);
            var effectiveToDate = toDate ?? DateTime.UtcNow;

            var query = _context.Bills.AsQueryable();
            
            if (societyId.HasValue)
            {
                query = query.Where(b => b.SocietyId == societyId.Value);
            }

            var today = DateTime.UtcNow.Date;
            
            // Get overdue bills
            var overdueBills = await query
                .Where(b => b.Status == "Pending" && b.DueDate < today)
                .ToListAsync();

            var billsWithLateFees = overdueBills.Where(b => b.LateFeeAmount.HasValue && b.LateFeeAmount > 0).ToList();
            var totalLateFeeAmount = billsWithLateFees.Sum(b => b.LateFeeAmount.GetValueOrDefault());

            // Get bills processed today
            var billsProcessedToday = await query
                .Where(b => b.UpdatedAt.HasValue && b.UpdatedAt.Value.Date == today && b.LateFeeAmount.HasValue && b.LateFeeAmount > 0)
                .CountAsync();

            var lateFeeCollectedToday = await query
                .Where(b => b.UpdatedAt.HasValue && b.UpdatedAt.Value.Date == today && b.LateFeeAmount.HasValue && b.LateFeeAmount > 0)
                .SumAsync(b => b.LateFeeAmount.GetValueOrDefault());

            // Group by days overdue
            var lateFeesByDays = overdueBills
                .Where(b => b.LateFeeAmount.HasValue && b.LateFeeAmount > 0)
                .GroupBy(b => (today - b.DueDate).Days switch
                {
                    <= 7 => "1-7 days",
                    <= 30 => "8-30 days",
                    <= 60 => "31-60 days",
                    <= 90 => "61-90 days",
                    _ => "90+ days"
                })
                .ToDictionary(g => g.Key, g => g.Count());

            // Get top overdue bills
            var topOverdueBills = await query
                .Include(b => b.Unit)
                    .ThenInclude(u => u.PrimaryOwner)
                .Where(b => b.Status == "Pending" && b.DueDate < today)
                .OrderByDescending(b => b.LateFeeAmount ?? 0)
                .Take(10)
                .Select(b => new LateFeeBillSummaryDto
                {
                    BillId = b.BillId,
                    BillNumber = b.BillNumber ?? "N/A",
                    UnitNumber = b.Unit != null ? b.Unit.UnitNumber : "N/A",
                    OwnerName = b.Unit != null && b.Unit.PrimaryOwner != null ? b.Unit.PrimaryOwner.FullName ?? "N/A" : "N/A",
                    OriginalAmount = b.Amount,
                    LateFeeAmount = b.LateFeeAmount ?? 0,
                    TotalAmount = b.TotalAmount,
                    DaysOverdue = (today - b.DueDate).Days,
                    DueDate = b.DueDate
                })
                .ToListAsync();

            return new LateFeeStatsDto
            {
                TotalOverdueBills = overdueBills.Count,
                BillsWithLateFees = billsWithLateFees.Count,
                TotalLateFeeAmount = totalLateFeeAmount,
                AverageLateFeeAmount = billsWithLateFees.Any() ? totalLateFeeAmount / billsWithLateFees.Count : 0,
                BillsProcessedToday = billsProcessedToday,
                LateFeeCollectedToday = lateFeeCollectedToday,
                LateFeesByDaysOverdue = lateFeesByDays,
                TopOverdueBills = topOverdueBills,
                LastProcessedAt = DateTime.UtcNow
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting late fee statistics");
            throw;
        }
    }

    public async Task<List<LateFeeHistoryDto>> GetLateFeeHistoryAsync(Guid billId)
    {
        try
        {
            var history = await _context.LateFeeHistories
                .Include(h => h.ProcessedByUser)
                .Where(h => h.BillId == billId)
                .OrderByDescending(h => h.CreatedAt)
                .Select(h => new LateFeeHistoryDto
                {
                    HistoryId = h.HistoryId,
                    BillId = h.BillId,
                    PreviousLateFee = h.PreviousLateFee,
                    CalculatedLateFee = h.CalculatedLateFee,
                    LateFeeApplied = h.LateFeeApplied,
                    DaysOverdue = h.DaysOverdue,
                    CalculationDate = h.CalculationDate,
                    CalculationMethod = h.CalculationMethod,
                    Notes = h.Notes ?? string.Empty,
                    IsManualAdjustment = h.IsManualAdjustment,
                    ProcessedBy = h.ProcessedByName
                })
                .ToListAsync();

            return history;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting late fee history for bill {BillId}", billId);
            return new List<LateFeeHistoryDto>();
        }
    }

    public async Task<List<LateFeeScheduleDto>> GetLateFeeScheduleAsync(Guid? societyId = null)
    {
        try
        {
            var query = _context.MaintenanceSettings
                .Include(ms => ms.Society)
                .AsQueryable();

            if (societyId.HasValue)
            {
                query = query.Where(ms => ms.SocietyId == societyId.Value);
            }

            var settings = await query
                .Where(ms => ms.EnableLateFee && ms.IsActive)
                .ToListAsync();

            var schedules = new List<LateFeeScheduleDto>();

            foreach (var setting in settings)
            {
                var overdueBillsCount = await _context.Bills
                            .Where(b => b.MaintenanceSettingId == setting.SettingId && 
                                       b.Status == "Pending" && 
                                       b.DueDate < DateTime.UtcNow.Date)
                            .CountAsync();

                        var estimatedLateFees = await EstimateLateFeeForSetting(setting);

                        schedules.Add(new LateFeeScheduleDto
                        {
                            SettingId = setting.SettingId,
                    SettingName = setting.Name,
                    SocietyId = setting.SocietyId,
                    SocietyName = setting.Society?.Name ?? "N/A",
                    EnableLateFee = setting.EnableLateFee,
                    LateFeeType = setting.LateFeeType ?? "None",
                    LateFeeAmount = setting.LateFeeAmount,
                    LateFeePercentage = setting.LateFeePercentage,
                    MaxLateFee = setting.MaxLateFee,
                    GracePeriodDays = setting.GracePeriodDays,
                    OverdueBillsCount = overdueBillsCount,
                    EstimatedLateFees = estimatedLateFees
                });
            }

            return schedules;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting late fee schedules");
            throw;
        }
    }

    private async Task<LateFeeCalculationResultDto> CalculateLateFeeForSingleBill(Bill bill, bool forceRecalculation, DateTime? calculationDate = null)
    {
        var effectiveDate = calculationDate ?? DateTime.UtcNow;
        var daysOverdue = (effectiveDate.Date - bill.DueDate.Date).Days;
        var previousLateFee = bill.LateFeeAmount ?? 0;

        var result = new LateFeeCalculationResultDto
        {
            BillId = bill.BillId,
            BillNumber = bill.BillNumber ?? "N/A",
            UnitNumber = bill.Unit?.UnitNumber ?? "N/A",
            OriginalAmount = bill.Amount,
            PreviousLateFee = previousLateFee,
            DaysOverdue = Math.Max(0, daysOverdue),
            DueDate = bill.DueDate,
            CalculationDate = effectiveDate,
            WasUpdated = false
        };

        // Skip if not overdue
        if (daysOverdue <= 0)
        {
            result.CalculatedLateFee = previousLateFee;
            result.NewTotalAmount = bill.TotalAmount;
            result.CalculationNotes = "Bill is not overdue";
            return result;
        }

        // Skip if no maintenance setting or late fees disabled
        if (bill.MaintenanceSetting == null || !bill.MaintenanceSetting.EnableLateFee)
        {
            result.CalculatedLateFee = previousLateFee;
            result.NewTotalAmount = bill.TotalAmount;
            result.CalculationNotes = "Late fees not enabled for this maintenance setting";
            return result;
        }

        // Check grace period
        var gracePeriodDays = bill.MaintenanceSetting.GracePeriodDays;
        if (daysOverdue <= gracePeriodDays)
        {
            result.CalculatedLateFee = previousLateFee;
            result.NewTotalAmount = bill.TotalAmount;
            result.CalculationNotes = $"Within grace period of {gracePeriodDays} days";
            return result;
        }

        // Skip if already processed today and not forced
        if (!forceRecalculation && bill.UpdatedAt.HasValue && bill.UpdatedAt.Value.Date == effectiveDate.Date)
        {
            result.CalculatedLateFee = previousLateFee;
            result.NewTotalAmount = bill.TotalAmount;
            result.CalculationNotes = "Already processed today";
            return result;
        }

        // Calculate late fee
        var calculatedLateFee = CalculateLateFeeAmount(bill.Amount, bill.MaintenanceSetting, daysOverdue - gracePeriodDays);

        result.CalculatedLateFee = calculatedLateFee;
        result.LateFeeType = bill.MaintenanceSetting.LateFeeType ?? "None";
        result.LateFeeRate = bill.MaintenanceSetting.LateFeeType == "Percentage" ? 
            bill.MaintenanceSetting.LateFeePercentage : bill.MaintenanceSetting.LateFeeAmount;
        result.MaxLateFee = bill.MaintenanceSetting.MaxLateFee;

        // Update bill if late fee changed
        if (calculatedLateFee != previousLateFee)
        {
            bill.LateFeeAmount = calculatedLateFee;
            bill.TotalAmount = bill.Amount + bill.LateFeeAmount.GetValueOrDefault();
            bill.UpdatedAt = effectiveDate;

            await RecordLateFeeHistory(bill.BillId, previousLateFee, calculatedLateFee, calculatedLateFee,
                "Automatic Calculation", $"Late fee calculated for {daysOverdue - gracePeriodDays} overdue days", false);

            result.WasUpdated = true;
            result.CalculationNotes = $"Late fee calculated and applied for {daysOverdue - gracePeriodDays} overdue days";
        }
        else
        {
            result.CalculationNotes = "Late fee already up to date";
        }

        result.NewTotalAmount = bill.TotalAmount;
        return result;
    }

    private decimal CalculateLateFeeAmount(decimal baseAmount, MaintenanceSetting setting, int overdueDays)
    {
        if (overdueDays <= 0) return 0;

        decimal lateFee = 0;

        switch (setting.LateFeeType?.ToLower())
        {
            case "fixed":
                lateFee = setting.LateFeeAmount ?? 0;
                break;
            
            case "percentage":
                lateFee = baseAmount * (setting.LateFeePercentage ?? 0) / 100;
                break;
            
            case "daily_fixed":
                lateFee = (setting.LateFeeAmount ?? 0) * overdueDays;
                break;
            
            case "daily_percentage":
                lateFee = baseAmount * (setting.LateFeePercentage ?? 0) / 100 * overdueDays;
                break;
            
            default:
                lateFee = 0;
                break;
        }

        // Apply maximum late fee limit
        if (setting.MaxLateFee.HasValue && lateFee > setting.MaxLateFee.Value)
        {
            lateFee = setting.MaxLateFee.Value;
        }

        return lateFee;
    }

    private async Task<List<Bill>> GetOverdueBillsForSociety(Guid societyId, DateTime effectiveDate)
    {
        return await _context.Bills
            .Include(b => b.Unit)
                .ThenInclude(u => u.PrimaryOwner)
            .Include(b => b.MaintenanceSetting)
            .Include(b => b.Society)
            .Where(b => b.SocietyId == societyId &&
                       b.Status == "Pending" &&
                       b.DueDate < effectiveDate.Date)
            .ToListAsync();
    }

    private async Task<decimal> EstimateLateFeeForSetting(MaintenanceSetting setting)
    {
        var overdueBills = await _context.Bills
            .Where(b => b.MaintenanceSettingId == setting.SettingId &&
                       b.Status == "Pending" &&
                       b.DueDate < DateTime.UtcNow.Date)
            .ToListAsync();

        decimal totalEstimatedFees = 0;

        foreach (var bill in overdueBills)
        {
            var daysOverdue = Math.Max(0, (DateTime.UtcNow.Date - bill.DueDate.Date).Days);
            var gracePeriodDays = setting.GracePeriodDays;
            var effectiveOverdueDays = Math.Max(0, daysOverdue - gracePeriodDays);

            if (effectiveOverdueDays > 0)
            {
                totalEstimatedFees += CalculateLateFeeAmount(bill.Amount, setting, effectiveOverdueDays);
            }
        }

        return totalEstimatedFees;
    }

    private async Task RecordLateFeeHistory(Guid billId, decimal previousLateFee, decimal calculatedLateFee, 
        decimal appliedLateFee, string method, string notes, bool isManual, Guid? userId = null)
    {
        try
        {
            var bill = await _context.Bills
                .Include(b => b.Unit)
                .FirstOrDefaultAsync(b => b.BillId == billId);

            if (bill == null) return;

            var daysOverdue = Math.Max(0, (DateTime.UtcNow.Date - bill.DueDate.Date).Days);

            string? processedByName = null;
            if (userId.HasValue)
            {
                var user = await _context.Users.FindAsync(userId.Value);
                processedByName = user?.FullName;
            }

            var history = new LateFeeHistory
            {
                HistoryId = Guid.NewGuid(),
                BillId = billId,
                PreviousLateFee = previousLateFee,
                CalculatedLateFee = calculatedLateFee,
                LateFeeApplied = appliedLateFee,
                DaysOverdue = daysOverdue,
                CalculationDate = DateTime.UtcNow,
                CalculationMethod = method,
                Notes = notes,
                IsManualAdjustment = isManual,
                ProcessedBy = userId,
                ProcessedByName = processedByName,
                CreatedAt = DateTime.UtcNow
            };

            _context.LateFeeHistories.Add(history);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Late fee history recorded: Bill {BillId}, Previous {Previous}, Calculated {Calculated}, Applied {Applied}, Method {Method}",
                billId, previousLateFee, calculatedLateFee, appliedLateFee, method);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error recording late fee history for bill {BillId}", billId);
        }
    }
}