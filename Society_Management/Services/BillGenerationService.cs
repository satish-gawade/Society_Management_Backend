using Microsoft.EntityFrameworkCore;
using Society_Management.Data;
using Society_Management.Models.Entities;
using Society_Management.Models.DTOs.Billing;
using System.Text.Json;

namespace Society_Management.Services;

public interface IBillGenerationService
{
    // Bill generation operations
    Task<BillGenerationResultDto> GenerateBillsForMaintenanceSettingAsync(Guid maintenanceSettingId);
    Task<BillGenerationResultDto> GenerateBillsForSocietyAsync(Guid societyId, DateTime? forDate = null);
    Task<BillGenerationResultDto> GenerateScheduledBillsAsync(DateTime? forDate = null);
    
    // Bill calculation and creation
    Task<BillDto> CreateBillAsync(Guid maintenanceSettingId, Guid unitId, DateTime dueDate);
    Task<List<BillDto>> CreateBillsForUnitsAsync(Guid maintenanceSettingId, List<Guid> unitIds, DateTime dueDate);
    
    // Validation and checks
    Task<bool> ShouldGenerateBillsAsync(Guid maintenanceSettingId, DateTime checkDate);
    Task<List<Guid>> GetEligibleUnitsForBillingAsync(Guid maintenanceSettingId);
    Task<bool> BillExistsForPeriodAsync(Guid maintenanceSettingId, Guid unitId, DateTime periodStart, DateTime periodEnd);
    
    // Utility methods
    Task<BillGenerationStatsDto> GetBillGenerationStatsAsync(Guid? societyId = null);
    Task<List<BillGenerationScheduleDto>> GetUpcomingBillGenerationScheduleAsync(Guid? societyId = null, int days = 30);
    
    // Event handling
    Task EnqueueBillGenerationEventAsync(BillGenerationEventDto eventDto);
    Task ProcessBillGenerationEventsAsync();
}

public class BillGenerationService : IBillGenerationService
{
    private readonly SocietyManagementDbContext _context;
    private readonly ILogger<BillGenerationService> _logger;
    private readonly IMaintenanceService _maintenanceService;
    private readonly IBillNotificationService _notificationService;
    private readonly IServiceProvider _serviceProvider;

    public BillGenerationService(
        SocietyManagementDbContext context, 
        ILogger<BillGenerationService> logger,
        IMaintenanceService maintenanceService,
        IBillNotificationService notificationService,
        IServiceProvider serviceProvider)
    {
        _context = context;
        _logger = logger;
        _maintenanceService = maintenanceService;
        _notificationService = notificationService;
        _serviceProvider = serviceProvider;
    }

    public async Task<BillGenerationResultDto> GenerateBillsForMaintenanceSettingAsync(Guid maintenanceSettingId)
    {
        try
        {
            var setting = await _context.MaintenanceSettings
                .Include(m => m.Society)
                .FirstOrDefaultAsync(m => m.SettingId == maintenanceSettingId);

            if (setting == null)
            {
                return new BillGenerationResultDto
                {
                    Success = false,
                    Message = "Maintenance setting not found"
                };
            }

            if (!setting.IsActive || !setting.AutoGenerateBills)
            {
                return new BillGenerationResultDto
                {
                    Success = false,
                    Message = "Auto bill generation is disabled for this setting"
                };
            }

            var checkDate = DateTime.UtcNow.Date;
            if (!await ShouldGenerateBillsAsync(maintenanceSettingId, checkDate))
            {
                return new BillGenerationResultDto
                {
                    Success = false,
                    Message = "Bills are not scheduled for generation today"
                };
            }

            var eligibleUnits = await GetEligibleUnitsForBillingAsync(maintenanceSettingId);
            
            if (!eligibleUnits.Any())
            {
                return new BillGenerationResultDto
                {
                    Success = true,
                    Message = "No eligible units found for billing",
                    GeneratedCount = 0
                };
            }

            // Calculate due date based on frequency and due day
            var dueDate = CalculateDueDate(checkDate, setting.ChargeFrequency, setting.DueDay);
            
            // Check if bills already exist for this period
            var (periodStart, periodEnd) = GetBillingPeriod(checkDate, setting.ChargeFrequency);
            var existingBillUnits = await _context.Bills
                .Where(b => b.MaintenanceSettingId == maintenanceSettingId &&
                           b.GeneratedAt >= periodStart &&
                           b.GeneratedAt <= periodEnd)
                .Select(b => b.UnitId)
                .ToListAsync();

            var unitsToProcess = eligibleUnits.Except(existingBillUnits).ToList();
            
            if (!unitsToProcess.Any())
            {
                return new BillGenerationResultDto
                {
                    Success = true,
                    Message = "Bills already generated for this period",
                    GeneratedCount = 0,
                    SkippedCount = eligibleUnits.Count
                };
            }

            var generatedBills = await CreateBillsForUnitsAsync(maintenanceSettingId, unitsToProcess, dueDate);

            // Enqueue events for notifications
            var eventDto = new BillGenerationEventDto
            {
                EventId = Guid.NewGuid(),
                MaintenanceSettingId = maintenanceSettingId,
                SocietyId = setting.SocietyId,
                GeneratedCount = generatedBills.Count,
                TotalAmount = generatedBills.Sum(b => b.TotalAmount),
                GenerationDate = DateTime.UtcNow,
                BillIds = generatedBills.Select(b => b.BillId).ToList(),
                EventType = "BillsGenerated"
            };

            await EnqueueBillGenerationEventAsync(eventDto);

            _logger.LogInformation("Generated {Count} bills for maintenance setting {SettingId} ({SettingName})",
                generatedBills.Count, maintenanceSettingId, setting.Name);

            return new BillGenerationResultDto
            {
                Success = true,
                Message = $"Successfully generated {generatedBills.Count} bills",
                GeneratedCount = generatedBills.Count,
                SkippedCount = existingBillUnits.Count,
                TotalAmount = generatedBills.Sum(b => b.TotalAmount),
                Bills = generatedBills
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating bills for maintenance setting: {SettingId}", maintenanceSettingId);
            return new BillGenerationResultDto
            {
                Success = false,
                Message = "An error occurred while generating bills"
            };
        }
    }

    public async Task<BillGenerationResultDto> GenerateBillsForSocietyAsync(Guid societyId, DateTime? forDate = null)
    {
        try
        {
            var checkDate = forDate?.Date ?? DateTime.UtcNow.Date;
            
            var eligibleSettings = await _context.MaintenanceSettings
                .Where(m => m.SocietyId == societyId && 
                           m.IsActive && 
                           m.AutoGenerateBills)
                .ToListAsync();

            var results = new List<BillGenerationResultDto>();
            var totalGenerated = 0;
            var totalSkipped = 0;
            var totalAmount = 0m;

            foreach (var setting in eligibleSettings)
            {
                if (await ShouldGenerateBillsAsync(setting.SettingId, checkDate))
                {
                    var result = await GenerateBillsForMaintenanceSettingAsync(setting.SettingId);
                    results.Add(result);
                    
                    if (result.Success)
                    {
                        totalGenerated += result.GeneratedCount;
                        totalSkipped += result.SkippedCount;
                        totalAmount += result.TotalAmount;
                    }
                }
            }

            return new BillGenerationResultDto
            {
                Success = true,
                Message = $"Processed {eligibleSettings.Count} maintenance settings",
                GeneratedCount = totalGenerated,
                SkippedCount = totalSkipped,
                TotalAmount = totalAmount,
                Details = results.Where(r => r.GeneratedCount > 0).ToList()
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating bills for society: {SocietyId}", societyId);
            return new BillGenerationResultDto
            {
                Success = false,
                Message = "An error occurred while generating bills for society"
            };
        }
    }

    public async Task<BillGenerationResultDto> GenerateScheduledBillsAsync(DateTime? forDate = null)
    {
        try
        {
            var checkDate = forDate?.Date ?? DateTime.UtcNow.Date;
            
            var societies = await _context.Societies
                .Where(s => s.IsActive)
                .Select(s => s.SocietyId)
                .ToListAsync();

            var allResults = new List<BillGenerationResultDto>();
            var totalGenerated = 0;
            var totalSkipped = 0;
            var totalAmount = 0m;

            foreach (var societyId in societies)
            {
                var result = await GenerateBillsForSocietyAsync(societyId, checkDate);
                if (result.Success && (result.GeneratedCount > 0 || result.SkippedCount > 0))
                {
                    allResults.Add(result);
                    totalGenerated += result.GeneratedCount;
                    totalSkipped += result.SkippedCount;
                    totalAmount += result.TotalAmount;
                }
            }

            _logger.LogInformation("Scheduled bill generation completed. Generated: {GeneratedCount}, Skipped: {SkippedCount}, Total Amount: {TotalAmount}",
                totalGenerated, totalSkipped, totalAmount);

            return new BillGenerationResultDto
            {
                Success = true,
                Message = $"Scheduled bill generation completed for {societies.Count} societies",
                GeneratedCount = totalGenerated,
                SkippedCount = totalSkipped,
                TotalAmount = totalAmount,
                Details = allResults
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in scheduled bill generation");
            return new BillGenerationResultDto
            {
                Success = false,
                Message = "An error occurred during scheduled bill generation"
            };
        }
    }

    public async Task<BillDto> CreateBillAsync(Guid maintenanceSettingId, Guid unitId, DateTime dueDate)
    {
        var setting = await _context.MaintenanceSettings
            .Include(m => m.Society)
            .FirstOrDefaultAsync(m => m.SettingId == maintenanceSettingId);

        var unit = await _context.Units
            .Include(u => u.Building)
            .Include(u => u.PrimaryOwner)
            .FirstOrDefaultAsync(u => u.UnitId == unitId);

        if (setting == null || unit == null)
        {
            throw new ArgumentException("Invalid maintenance setting or unit");
        }

        // Calculate maintenance amount
        var calculationDto = new Models.DTOs.Maintenance.MaintenanceCalculationDto
        {
            SettingId = maintenanceSettingId,
            UnitArea = unit.CarpetArea ?? unit.BuiltUpArea ?? 1000, // Default if no area specified
            UnitType = unit.UnitType ?? "Standard",
            CalculationDate = DateTime.UtcNow
        };

        var calculation = await _maintenanceService.CalculateMaintenanceAsync(maintenanceSettingId, calculationDto);

        var billNumber = await GenerateBillNumberAsync(setting.SocietyId);

        var bill = new Bill
        {
            BillId = Guid.NewGuid(),
            SocietyId = setting.SocietyId,
            UnitId = unitId,
            MaintenanceSettingId = maintenanceSettingId,
            Amount = calculation.CalculatedAmount,
            LateFeeAmount = 0, // Late fee will be calculated later if needed
            TotalAmount = calculation.CalculatedAmount,
            DueDate = dueDate,
            LateFeeApplicableDate = dueDate.AddDays(setting.GracePeriodDays),
            Status = "Pending",
            BillType = "Maintenance",
            Description = $"{setting.Name} - {setting.ChargeFrequency} bill for {unit.UnitNumber}",
            BillNumber = billNumber,
            GeneratedAt = DateTime.UtcNow,
            CreatedAt = DateTime.UtcNow
        };

        _context.Bills.Add(bill);
        await _context.SaveChangesAsync();

        // Generate PDF automatically for the new bill
        try
        {
            using var scope = _serviceProvider.CreateScope();
            var billPdfService = scope.ServiceProvider.GetService<IBillPdfService>();
            if (billPdfService != null)
            {
                _ = Task.Run(async () =>
                {
                    try
                    {
                        await billPdfService.GenerateBillPdfAsync(bill.BillId);
                        _logger.LogInformation("Auto-generated PDF for bill {BillId}", bill.BillId);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogWarning(ex, "Failed to auto-generate PDF for bill {BillId}", bill.BillId);
                    }
                });
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not initiate PDF generation for bill {BillId}", bill.BillId);
        }

        return MapToBillDto(bill, setting, unit);
    }

    public async Task<List<BillDto>> CreateBillsForUnitsAsync(Guid maintenanceSettingId, List<Guid> unitIds, DateTime dueDate)
    {
        var bills = new List<BillDto>();
        
        foreach (var unitId in unitIds)
        {
            try
            {
                var bill = await CreateBillAsync(maintenanceSettingId, unitId, dueDate);
                bills.Add(bill);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to create bill for unit {UnitId} with maintenance setting {SettingId}", 
                    unitId, maintenanceSettingId);
            }
        }

        return bills;
    }

    public async Task<bool> ShouldGenerateBillsAsync(Guid maintenanceSettingId, DateTime checkDate)
    {
        var setting = await _context.MaintenanceSettings
            .FirstOrDefaultAsync(m => m.SettingId == maintenanceSettingId);

        if (setting == null || !setting.IsActive || !setting.AutoGenerateBills)
        {
            return false;
        }

        var billGenerationDay = setting.BillGenerationDay;
        
        return setting.ChargeFrequency switch
        {
            "Monthly" => checkDate.Day == billGenerationDay,
            "Quarterly" => checkDate.Day == billGenerationDay && (checkDate.Month - 1) % 3 == 0,
            "Yearly" => checkDate.Day == billGenerationDay && checkDate.Month == 1,
            _ => false
        };
    }

    public async Task<List<Guid>> GetEligibleUnitsForBillingAsync(Guid maintenanceSettingId)
    {
        var setting = await _context.MaintenanceSettings
            .FirstOrDefaultAsync(m => m.SettingId == maintenanceSettingId);

        if (setting == null)
        {
            return new List<Guid>();
        }

        var query = _context.Units
            .Where(u => u.Building.SocietyId == setting.SocietyId && u.IsActive);

        query = setting.ApplicableToUnits switch
        {
            "Occupied" => query.Where(u => u.OccupancyStatus == "Occupied"),
            "Owner" => query.Where(u => u.PrimaryOwnerId != null),
            _ => query // "All" units
        };

        return await query.Select(u => u.UnitId).ToListAsync();
    }

    public async Task<bool> BillExistsForPeriodAsync(Guid maintenanceSettingId, Guid unitId, DateTime periodStart, DateTime periodEnd)
    {
        return await _context.Bills.AnyAsync(b => 
            b.MaintenanceSettingId == maintenanceSettingId &&
            b.UnitId == unitId &&
            b.GeneratedAt >= periodStart &&
            b.GeneratedAt <= periodEnd);
    }

    public async Task<BillGenerationStatsDto> GetBillGenerationStatsAsync(Guid? societyId = null)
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

            var totalBills = await query.CountAsync();
            var billsThisMonth = await query.CountAsync(b => b.GeneratedAt >= monthStart);
            var pendingBills = await query.CountAsync(b => b.Status == "Pending");
            var overdueBills = await query.CountAsync(b => b.Status == "Pending" && b.DueDate < today);
            
            var totalAmount = await query.SumAsync(b => b.TotalAmount);
            var pendingAmount = await query.Where(b => b.Status == "Pending").SumAsync(b => b.TotalAmount);
            var overdueAmount = await query.Where(b => b.Status == "Pending" && b.DueDate < today).SumAsync(b => b.TotalAmount);

            var autoGenerationSettings = await _context.MaintenanceSettings
                .Where(m => (societyId == null || m.SocietyId == societyId.Value) && 
                           m.IsActive && m.AutoGenerateBills)
                .CountAsync();

            var recentBills = await query
                .OrderByDescending(b => b.GeneratedAt)
                .Take(10)
                .Select(b => new BillSummaryDto
                {
                    BillId = b.BillId,
                    BillNumber = b.BillNumber ?? "N/A",
                    UnitNumber = b.Unit.UnitNumber,
                    Amount = b.TotalAmount,
                    Status = b.Status,
                    DueDate = b.DueDate,
                    GeneratedAt = b.GeneratedAt
                })
                .ToListAsync();

            return new BillGenerationStatsDto
            {
                TotalBills = totalBills,
                BillsThisMonth = billsThisMonth,
                PendingBills = pendingBills,
                OverdueBills = overdueBills,
                TotalAmount = totalAmount,
                PendingAmount = pendingAmount,
                OverdueAmount = overdueAmount,
                AutoGenerationSettings = autoGenerationSettings,
                RecentBills = recentBills,
                LastUpdated = DateTime.UtcNow
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting bill generation statistics");
            return new BillGenerationStatsDto();
        }
    }

    public async Task<List<BillGenerationScheduleDto>> GetUpcomingBillGenerationScheduleAsync(Guid? societyId = null, int days = 30)
    {
        try
        {
            var query = _context.MaintenanceSettings
                .Include(m => m.Society)
                .Where(m => m.IsActive && m.AutoGenerateBills);

            if (societyId.HasValue)
            {
                query = query.Where(m => m.SocietyId == societyId.Value);
            }

            var settings = await query.ToListAsync();
            var schedule = new List<BillGenerationScheduleDto>();
            var today = DateTime.UtcNow.Date;

            foreach (var setting in settings)
            {
                var nextGenerationDate = GetNextBillGenerationDate(setting, today);
                
                if (nextGenerationDate <= today.AddDays(days))
                {
                    var eligibleUnits = await GetEligibleUnitsForBillingAsync(setting.SettingId);
                    
                    schedule.Add(new BillGenerationScheduleDto
                    {
                        MaintenanceSettingId = setting.SettingId,
                        SettingName = setting.Name,
                        SocietyId = setting.SocietyId,
                        SocietyName = setting.Society?.Name ?? "Unknown",
                        ScheduledDate = nextGenerationDate,
                        ChargeFrequency = setting.ChargeFrequency,
                        EstimatedBillCount = eligibleUnits.Count,
                        EstimatedAmount = eligibleUnits.Count * setting.BaseAmount,
                        DaysUntilGeneration = (nextGenerationDate - today).Days
                    });
                }
            }

            return schedule.OrderBy(s => s.ScheduledDate).ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting upcoming bill generation schedule");
            return new List<BillGenerationScheduleDto>();
        }
    }

    public async Task EnqueueBillGenerationEventAsync(BillGenerationEventDto eventDto)
    {
        try
        {
            // Store event in database for processing
            var eventRecord = new BillGenerationEvent
            {
                EventId = eventDto.EventId,
                EventType = eventDto.EventType,
                SocietyId = eventDto.SocietyId,
                MaintenanceSettingId = eventDto.MaintenanceSettingId,
                EventData = JsonSerializer.Serialize(eventDto),
                CreatedAt = DateTime.UtcNow,
                ProcessedAt = null,
                IsProcessed = false
            };

            _context.BillGenerationEvents.Add(eventRecord);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Enqueued bill generation event: {EventType} for society: {SocietyId}",
                eventDto.EventType, eventDto.SocietyId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error enqueuing bill generation event");
        }
    }

    public async Task ProcessBillGenerationEventsAsync()
    {
        try
        {
            var pendingEvents = await _context.BillGenerationEvents
                .Where(e => !e.IsProcessed)
                .OrderBy(e => e.CreatedAt)
                .Take(50) // Process in batches
                .ToListAsync();

            foreach (var eventRecord in pendingEvents)
            {
                try
                {
                    var eventDto = JsonSerializer.Deserialize<BillGenerationEventDto>(eventRecord.EventData);
                    
                    if (eventDto != null)
                    {
                        await _notificationService.ProcessBillGenerationEventAsync(eventDto);
                    }

                    eventRecord.IsProcessed = true;
                    eventRecord.ProcessedAt = DateTime.UtcNow;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing bill generation event: {EventId}", eventRecord.EventId);
                }
            }

            if (pendingEvents.Any())
            {
                await _context.SaveChangesAsync();
                _logger.LogInformation("Processed {Count} bill generation events", pendingEvents.Count);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing bill generation events");
        }
    }

    // Private helper methods
    private DateTime CalculateDueDate(DateTime fromDate, string frequency, int dueDay)
    {
        return frequency switch
        {
            "Monthly" => GetNextMonthlyDue(fromDate, dueDay),
            "Quarterly" => GetNextQuarterlyDue(fromDate, dueDay),
            "Yearly" => GetNextYearlyDue(fromDate, dueDay),
            _ => fromDate.AddDays(30) // Default fallback
        };
    }

    private DateTime GetNextMonthlyDue(DateTime currentDate, int dueDay)
    {
        var nextMonth = currentDate.AddMonths(1);
        return new DateTime(nextMonth.Year, nextMonth.Month, Math.Min(dueDay, DateTime.DaysInMonth(nextMonth.Year, nextMonth.Month)));
    }

    private DateTime GetNextQuarterlyDue(DateTime currentDate, int dueDay)
    {
        var nextQuarter = currentDate.AddMonths(3);
        var quarterStartMonth = ((nextQuarter.Month - 1) / 3) * 3 + 1;
        return new DateTime(nextQuarter.Year, quarterStartMonth, Math.Min(dueDay, DateTime.DaysInMonth(nextQuarter.Year, quarterStartMonth)));
    }

    private DateTime GetNextYearlyDue(DateTime currentDate, int dueDay)
    {
        var nextYear = currentDate.AddYears(1);
        return new DateTime(nextYear.Year, 1, Math.Min(dueDay, DateTime.DaysInMonth(nextYear.Year, 1)));
    }

    private (DateTime start, DateTime end) GetBillingPeriod(DateTime checkDate, string frequency)
    {
        return frequency switch
        {
            "Monthly" => (new DateTime(checkDate.Year, checkDate.Month, 1), 
                         new DateTime(checkDate.Year, checkDate.Month, DateTime.DaysInMonth(checkDate.Year, checkDate.Month))),
            "Quarterly" => GetQuarterlyPeriod(checkDate),
            "Yearly" => (new DateTime(checkDate.Year, 1, 1), new DateTime(checkDate.Year, 12, 31)),
            _ => (checkDate.Date, checkDate.Date)
        };
    }

    private (DateTime start, DateTime end) GetQuarterlyPeriod(DateTime checkDate)
    {
        var quarter = (checkDate.Month - 1) / 3;
        var quarterStart = new DateTime(checkDate.Year, quarter * 3 + 1, 1);
        var quarterEnd = quarterStart.AddMonths(3).AddDays(-1);
        return (quarterStart, quarterEnd);
    }

    private DateTime GetNextBillGenerationDate(MaintenanceSetting setting, DateTime fromDate)
    {
        var billGenerationDay = setting.BillGenerationDay;

        return setting.ChargeFrequency switch
        {
            "Monthly" => GetNextMonthlyGenerationDate(fromDate, billGenerationDay),
            "Quarterly" => GetNextQuarterlyGenerationDate(fromDate, billGenerationDay),
            "Yearly" => new DateTime(fromDate.Year + 1, 1, Math.Min(billGenerationDay, 31)),
            _ => fromDate.AddDays(30)
        };
    }

    private DateTime GetNextMonthlyGenerationDate(DateTime fromDate, int billGenerationDay)
    {
        var nextMonth = fromDate.Month == 12 ? fromDate.AddYears(1).AddMonths(-11) : fromDate.AddMonths(1);
        return new DateTime(nextMonth.Year, nextMonth.Month, Math.Min(billGenerationDay, DateTime.DaysInMonth(nextMonth.Year, nextMonth.Month)));
    }

    private DateTime GetNextQuarterlyGenerationDate(DateTime fromDate, int billGenerationDay)
    {
        var currentQuarter = (fromDate.Month - 1) / 3;
        var nextQuarter = currentQuarter + 1;
        if (nextQuarter > 3)
        {
            nextQuarter = 0;
            fromDate = fromDate.AddYears(1);
        }
        var nextQuarterStartMonth = nextQuarter * 3 + 1;
        return new DateTime(fromDate.Year, nextQuarterStartMonth, Math.Min(billGenerationDay, DateTime.DaysInMonth(fromDate.Year, nextQuarterStartMonth)));
    }

    private async Task<string> GenerateBillNumberAsync(Guid societyId)
    {
        var prefix = "BILL";
        var year = DateTime.UtcNow.Year;
        var month = DateTime.UtcNow.Month;
        
        var count = await _context.Bills
            .CountAsync(b => b.SocietyId == societyId && 
                            b.CreatedAt.Year == year && 
                            b.CreatedAt.Month == month);
        
        return $"{prefix}{year}{month:D2}{(count + 1):D4}";
    }

    private static BillDto MapToBillDto(Bill bill, MaintenanceSetting setting, Unit unit)
    {
        return new BillDto
        {
            BillId = bill.BillId,
            SocietyId = bill.SocietyId,
            UnitId = bill.UnitId,
            MaintenanceSettingId = bill.MaintenanceSettingId,
            Amount = bill.Amount,
            LateFeeAmount = bill.LateFeeAmount,
            TotalAmount = bill.TotalAmount,
            DueDate = bill.DueDate,
            LateFeeApplicableDate = bill.LateFeeApplicableDate,
            Status = bill.Status,
            BillType = bill.BillType,
            Description = bill.Description ?? string.Empty,
            BillNumber = bill.BillNumber ?? string.Empty,
            GeneratedAt = bill.GeneratedAt,
            PaidAt = bill.PaidAt,
            CreatedAt = bill.CreatedAt,
            UpdatedAt = bill.UpdatedAt,
            MaintenanceSettingName = setting.Name,
            UnitNumber = unit.UnitNumber,
            OwnerName = unit.PrimaryOwner?.FullName ?? "N/A"
        };
    }
}