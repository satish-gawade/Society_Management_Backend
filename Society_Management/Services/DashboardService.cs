using Microsoft.EntityFrameworkCore;
using Society_Management.Data;
using Society_Management.Models.DTOs.Dashboard;
using Society_Management.Models.Entities;
using System.Text;

namespace Society_Management.Services;

/// <summary>
/// Interface for admin dashboard KPI service
/// </summary>
public interface IDashboardService
{
    // Main Dashboard
    Task<DashboardResponseDto> GetDashboardAsync(Guid societyId, DashboardQueryDto query);

    // Individual KPIs
    Task<CollectionKpiResponseDto> GetCollectionKpisAsync(Guid societyId, DashboardQueryDto query);
    Task<OutstandingKpiResponseDto> GetOutstandingKpisAsync(Guid societyId, DashboardQueryDto query);
    Task<ComplaintKpiResponseDto> GetComplaintKpisAsync(Guid societyId, DashboardQueryDto query);
    Task<VisitorKpiResponseDto> GetVisitorKpisAsync(Guid societyId, DashboardQueryDto query);
    Task<AmenityKpiResponseDto> GetAmenityKpisAsync(Guid societyId, DashboardQueryDto query);
    Task<PropertyKpiDto> GetPropertyKpisAsync(Guid societyId);

    // Detailed Reports
    Task<DefaultersListResponseDto> GetDefaultersAsync(Guid societyId, OutstandingDetailsQueryDto query);
    Task<HealthScoreResponseDto> GetHealthScoreAsync(Guid societyId);

    // Mini Cards
    Task<List<MiniKpiCardDto>> GetMiniKpiCardsAsync(Guid societyId);

    // Export
    Task<DashboardExportResponseDto> ExportDashboardAsync(Guid societyId, DashboardExportRequestDto request);
}

/// <summary>
/// Admin dashboard KPI service implementation
/// </summary>
public class DashboardService : IDashboardService
{
    private readonly SocietyManagementDbContext _context;
    private readonly IBlobStorageService _blobStorageService;
    private readonly ILogger<DashboardService> _logger;

    public DashboardService(
        SocietyManagementDbContext context,
        IBlobStorageService blobStorageService,
        ILogger<DashboardService> logger)
    {
        _context = context;
        _blobStorageService = blobStorageService;
        _logger = logger;
    }

    #region Main Dashboard

    public async Task<DashboardResponseDto> GetDashboardAsync(Guid societyId, DashboardQueryDto query)
    {
        try
        {
            var society = await _context.Societies.FindAsync(societyId);
            if (society == null)
            {
                return new DashboardResponseDto
                {
                    Success = false,
                    Message = "Society not found"
                };
            }

            var (fromDate, toDate) = GetDateRange(query);

            var dashboard = new AdminDashboardDto
            {
                SocietyId = societyId,
                SocietyName = society.Name,
                GeneratedAt = DateTime.UtcNow,
                Period = GetPeriodLabel(query.Period, fromDate, toDate),
                PeriodStart = fromDate,
                PeriodEnd = toDate
            };

            // Load KPIs based on query
            if (query.IncludeCollectionKpis)
            {
                dashboard.Collection = await CalculateCollectionKpisAsync(societyId, fromDate, toDate, query.BuildingId);
            }

            if (query.IncludeOutstandingKpis)
            {
                dashboard.Outstanding = await CalculateOutstandingKpisAsync(societyId, query.BuildingId, query.TopDefaultersLimit);
            }

            if (query.IncludeComplaintKpis)
            {
                dashboard.Complaints = await CalculateComplaintKpisAsync(societyId, fromDate, toDate, query.BuildingId);
            }

            if (query.IncludeVisitorKpis)
            {
                dashboard.Visitors = await CalculateVisitorKpisAsync(societyId, fromDate, toDate);
            }

            if (query.IncludeAmenityKpis)
            {
                dashboard.Amenities = await CalculateAmenityKpisAsync(societyId, fromDate, toDate);
            }

            if (query.IncludePropertyKpis)
            {
                dashboard.Property = await GetPropertyKpisAsync(societyId);
            }

            // Quick Stats
            dashboard.QuickStats = await CalculateQuickStatsAsync(societyId);

            if (query.IncludeTrends)
            {
                dashboard.Trends = await CalculateTrendsAsync(societyId);
            }

            if (query.IncludeRecentActivity)
            {
                dashboard.RecentActivity = await GetRecentActivityAsync(societyId, query.RecentActivityLimit);
            }

            if (query.IncludeAlerts)
            {
                dashboard.Alerts = await GenerateAlertsAsync(societyId);
            }

            return new DashboardResponseDto
            {
                Success = true,
                Message = "Dashboard loaded successfully",
                Dashboard = dashboard
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading dashboard for society {SocietyId}", societyId);
            return new DashboardResponseDto
            {
                Success = false,
                Message = "An error occurred while loading the dashboard"
            };
        }
    }

    #endregion

    #region Individual KPIs

    public async Task<CollectionKpiResponseDto> GetCollectionKpisAsync(Guid societyId, DashboardQueryDto query)
    {
        try
        {
            var (fromDate, toDate) = GetDateRange(query);
            var collection = await CalculateCollectionKpisAsync(societyId, fromDate, toDate, query.BuildingId);

            return new CollectionKpiResponseDto
            {
                Success = true,
                Message = "Collection KPIs loaded successfully",
                Collection = collection
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading collection KPIs for society {SocietyId}", societyId);
            return new CollectionKpiResponseDto
            {
                Success = false,
                Message = "An error occurred while loading collection KPIs"
            };
        }
    }

    public async Task<OutstandingKpiResponseDto> GetOutstandingKpisAsync(Guid societyId, DashboardQueryDto query)
    {
        try
        {
            var outstanding = await CalculateOutstandingKpisAsync(societyId, query.BuildingId, query.TopDefaultersLimit);

            return new OutstandingKpiResponseDto
            {
                Success = true,
                Message = "Outstanding KPIs loaded successfully",
                Outstanding = outstanding
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading outstanding KPIs for society {SocietyId}", societyId);
            return new OutstandingKpiResponseDto
            {
                Success = false,
                Message = "An error occurred while loading outstanding KPIs"
            };
        }
    }

    public async Task<ComplaintKpiResponseDto> GetComplaintKpisAsync(Guid societyId, DashboardQueryDto query)
    {
        try
        {
            var (fromDate, toDate) = GetDateRange(query);
            var complaints = await CalculateComplaintKpisAsync(societyId, fromDate, toDate, query.BuildingId);

            return new ComplaintKpiResponseDto
            {
                Success = true,
                Message = "Complaint KPIs loaded successfully",
                Complaints = complaints
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading complaint KPIs for society {SocietyId}", societyId);
            return new ComplaintKpiResponseDto
            {
                Success = false,
                Message = "An error occurred while loading complaint KPIs"
            };
        }
    }

    public async Task<VisitorKpiResponseDto> GetVisitorKpisAsync(Guid societyId, DashboardQueryDto query)
    {
        try
        {
            var (fromDate, toDate) = GetDateRange(query);
            var visitors = await CalculateVisitorKpisAsync(societyId, fromDate, toDate);

            return new VisitorKpiResponseDto
            {
                Success = true,
                Message = "Visitor KPIs loaded successfully",
                Visitors = visitors
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading visitor KPIs for society {SocietyId}", societyId);
            return new VisitorKpiResponseDto
            {
                Success = false,
                Message = "An error occurred while loading visitor KPIs"
            };
        }
    }

    public async Task<AmenityKpiResponseDto> GetAmenityKpisAsync(Guid societyId, DashboardQueryDto query)
    {
        try
        {
            var (fromDate, toDate) = GetDateRange(query);
            var amenities = await CalculateAmenityKpisAsync(societyId, fromDate, toDate);

            return new AmenityKpiResponseDto
            {
                Success = true,
                Message = "Amenity KPIs loaded successfully",
                Amenities = amenities
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error loading amenity KPIs for society {SocietyId}", societyId);
            return new AmenityKpiResponseDto
            {
                Success = false,
                Message = "An error occurred while loading amenity KPIs"
            };
        }
    }

    public async Task<PropertyKpiDto> GetPropertyKpisAsync(Guid societyId)
    {
        var units = await _context.Units
            .Include(u => u.Building)
            .Where(u => u.SocietyId == societyId && u.IsActive)
            .ToListAsync();

        var buildings = await _context.Buildings
            .Where(b => b.SocietyId == societyId && b.IsActive)
            .ToListAsync();

        var wings = await _context.Wings
            .Include(w => w.Building)
            .Where(w => w.Building != null && w.Building.SocietyId == societyId && w.IsActive)
            .ToListAsync();

        var members = await _context.UnitMembers
            .Include(m => m.Unit)
            .Where(m => m.Unit.SocietyId == societyId && m.IsActive)
            .ToListAsync();

        var occupiedUnits = units.Count(u => u.OccupancyStatus == "Occupied");

        return new PropertyKpiDto
        {
            TotalUnits = units.Count,
            OccupiedUnits = occupiedUnits,
            VacantUnits = units.Count - occupiedUnits,
            OccupancyRate = units.Count > 0 ? Math.Round((decimal)occupiedUnits / units.Count * 100, 1) : 0,
            UnitsByType = units.GroupBy(u => u.UnitType ?? "Standard")
                .ToDictionary(g => g.Key, g => g.Count()),
            UnitsByStatus = units.GroupBy(u => u.OccupancyStatus ?? "Active")
                .ToDictionary(g => g.Key, g => g.Count()),
            TotalBuildings = buildings.Count,
            TotalWings = wings.Count,
            TotalFloors = buildings.Sum(b => b.TotalFloors),
            TotalResidents = members.Count,
            TotalOwners = members.Count(m => m.RelationshipType == "Owner" || m.RelationshipType == "Self"),
            TotalTenants = members.Count(m => m.RelationshipType == "Tenant"),
            TotalFamilyMembers = members.Count(m => m.RelationshipType != "Owner" && m.RelationshipType != "Self" && m.RelationshipType != "Tenant")
        };
    }

    #endregion

    #region Detailed Reports

    public async Task<DefaultersListResponseDto> GetDefaultersAsync(Guid societyId, OutstandingDetailsQueryDto query)
    {
        try
        {
            var today = DateTime.Today;

            var billsQuery = _context.Bills
                .Include(b => b.Unit)
                    .ThenInclude(u => u.Building)
                .Include(b => b.Unit)
                    .ThenInclude(u => u.Wing)
                .Include(b => b.Unit)
                    .ThenInclude(u => u.PrimaryOwner)
                .Where(b => b.SocietyId == societyId &&
                           (b.Status == "Pending" || b.Status == "Overdue"))
                .AsQueryable();

            if (query.BuildingId.HasValue)
            {
                billsQuery = billsQuery.Where(b => b.Unit.BuildingId == query.BuildingId.Value);
            }

            if (query.MinAmount.HasValue)
            {
                billsQuery = billsQuery.Where(b => b.TotalAmount >= query.MinAmount.Value);
            }

            var pendingBills = await billsQuery.ToListAsync();

            var defaulters = pendingBills
                .GroupBy(b => b.UnitId)
                .Select(g =>
                {
                    var unit = g.First().Unit;
                    var oldestBill = g.OrderBy(b => b.DueDate).First();
                    var overdueDays = (today - oldestBill.DueDate).Days;

                    return new DefaulterDto
                    {
                        UnitId = unit.UnitId,
                        UnitNumber = unit.UnitNumber,
                        BuildingName = unit.Building?.Name ?? string.Empty,
                        WingName = unit.Wing?.Name,
                        OwnerName = unit.PrimaryOwner?.FullName ?? "Unknown",
                        Mobile = unit.PrimaryOwner?.Mobile,
                        TotalOutstanding = g.Sum(b => b.TotalAmount),
                        OverdueDays = Math.Max(0, overdueDays),
                        PendingBillCount = g.Count()
                    };
                })
                .ToList();

            // Apply age filters
            if (query.MinAgeDays.HasValue)
            {
                defaulters = defaulters.Where(d => d.OverdueDays >= query.MinAgeDays.Value).ToList();
            }

            if (query.MaxAgeDays.HasValue)
            {
                defaulters = defaulters.Where(d => d.OverdueDays <= query.MaxAgeDays.Value).ToList();
            }

            // Get last payment info
            foreach (var defaulter in defaulters)
            {
                var lastPayment = await _context.Payments
                    .Include(p => p.Bill)
                    .Where(p => p.Bill.UnitId == defaulter.UnitId &&
                               (p.PaymentStatus == "Success" || p.PaymentStatus == "Completed"))
                    .OrderByDescending(p => p.CreatedAt)
                    .FirstOrDefaultAsync();

                if (lastPayment != null)
                {
                    defaulter.LastPaymentDate = lastPayment.CreatedAt;
                    defaulter.LastPaymentAmount = lastPayment.Amount;
                }
            }

            var totalCount = defaulters.Count;
            var totalOutstanding = defaulters.Sum(d => d.TotalOutstanding);

            // Apply sorting
            defaulters = query.SortBy?.ToLower() switch
            {
                "unit" => query.SortDescending
                    ? defaulters.OrderByDescending(d => d.UnitNumber).ToList()
                    : defaulters.OrderBy(d => d.UnitNumber).ToList(),
                "days" => query.SortDescending
                    ? defaulters.OrderByDescending(d => d.OverdueDays).ToList()
                    : defaulters.OrderBy(d => d.OverdueDays).ToList(),
                _ => query.SortDescending
                    ? defaulters.OrderByDescending(d => d.TotalOutstanding).ToList()
                    : defaulters.OrderBy(d => d.TotalOutstanding).ToList()
            };

            // Apply pagination
            var paged = defaulters
                .Skip((query.Page - 1) * query.PageSize)
                .Take(query.PageSize)
                .ToList();

            return new DefaultersListResponseDto
            {
                Success = true,
                Message = $"Found {totalCount} units with outstanding dues",
                Defaulters = paged,
                TotalCount = totalCount,
                TotalOutstanding = totalOutstanding,
                Page = query.Page,
                PageSize = query.PageSize,
                TotalPages = (int)Math.Ceiling((double)totalCount / query.PageSize)
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting defaulters for society {SocietyId}", societyId);
            return new DefaultersListResponseDto
            {
                Success = false,
                Message = "An error occurred while loading defaulters list"
            };
        }
    }

    public async Task<HealthScoreResponseDto> GetHealthScoreAsync(Guid societyId)
    {
        try
        {
            var breakdown = new HealthScoreBreakdownDto();
            var recommendations = new List<string>();

            // Collection Score (30% weight)
            var collectionKpis = await CalculateCollectionKpisAsync(societyId, DateTime.Today.AddMonths(-3), DateTime.Today, null);
            breakdown.CollectionScore = CalculateCollectionScore(collectionKpis);
            if (breakdown.CollectionScore < 70)
            {
                recommendations.Add("Collection rate is below target. Consider sending payment reminders.");
            }

            // Occupancy Score (20% weight)
            var propertyKpis = await GetPropertyKpisAsync(societyId);
            breakdown.OccupancyScore = (int)propertyKpis.OccupancyRate;
            if (breakdown.OccupancyScore < 80)
            {
                recommendations.Add("Occupancy rate is low. Review property marketing strategies.");
            }

            // Complaint Score (20% weight) - higher resolution = better score
            var complaintKpis = await CalculateComplaintKpisAsync(societyId, DateTime.Today.AddMonths(-1), DateTime.Today, null);
            breakdown.ComplaintScore = CalculateComplaintScore(complaintKpis);
            if (breakdown.ComplaintScore < 70)
            {
                recommendations.Add("Complaint resolution rate needs improvement. Review SLA compliance.");
            }

            // Maintenance Score (15% weight) - based on vendor work orders
            breakdown.MaintenanceScore = await CalculateMaintenanceScoreAsync(societyId);
            if (breakdown.MaintenanceScore < 70)
            {
                recommendations.Add("Maintenance backlog is high. Prioritize pending work orders.");
            }

            // Compliance Score (15% weight) - based on document/contract expiry
            breakdown.ComplianceScore = await CalculateComplianceScoreAsync(societyId);
            if (breakdown.ComplianceScore < 70)
            {
                recommendations.Add("Some documents or contracts are expiring soon. Review compliance status.");
            }

            // Calculate weighted score
            var totalScore =
                (breakdown.CollectionScore * breakdown.CollectionWeight / 100) +
                (breakdown.OccupancyScore * breakdown.OccupancyWeight / 100) +
                (breakdown.ComplaintScore * breakdown.ComplaintWeight / 100) +
                (breakdown.MaintenanceScore * breakdown.MaintenanceWeight / 100) +
                (breakdown.ComplianceScore * breakdown.ComplianceWeight / 100);

            var rating = totalScore switch
            {
                >= 85 => "Excellent",
                >= 70 => "Good",
                >= 55 => "Fair",
                _ => "Poor"
            };

            return new HealthScoreResponseDto
            {
                Success = true,
                Message = "Health score calculated successfully",
                Score = (int)totalScore,
                Rating = rating,
                Breakdown = breakdown,
                Recommendations = recommendations
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calculating health score for society {SocietyId}", societyId);
            return new HealthScoreResponseDto
            {
                Success = false,
                Message = "An error occurred while calculating health score"
            };
        }
    }

    public async Task<List<MiniKpiCardDto>> GetMiniKpiCardsAsync(Guid societyId)
    {
        var cards = new List<MiniKpiCardDto>();
        var today = DateTime.Today;
        var thisMonth = new DateTime(today.Year, today.Month, 1);
        var lastMonth = thisMonth.AddMonths(-1);

        // Collection this month
        var collectionThisMonth = await _context.Payments
            .Include(p => p.Bill)
            .Where(p => p.Bill.SocietyId == societyId &&
                       (p.PaymentStatus == "Success" || p.PaymentStatus == "Completed") &&
                       p.CreatedAt >= thisMonth)
            .SumAsync(p => p.Amount ?? 0);

        var collectionLastMonth = await _context.Payments
            .Include(p => p.Bill)
            .Where(p => p.Bill.SocietyId == societyId &&
                       (p.PaymentStatus == "Success" || p.PaymentStatus == "Completed") &&
                       p.CreatedAt >= lastMonth &&
                       p.CreatedAt < thisMonth)
            .SumAsync(p => p.Amount ?? 0);

        var collectionChange = collectionLastMonth > 0
            ? ((collectionThisMonth - collectionLastMonth) / collectionLastMonth) * 100
            : 0;

        cards.Add(new MiniKpiCardDto
        {
            Title = "Collection This Month",
            Value = $"₹{collectionThisMonth:N0}",
            Subtitle = "Total payments received",
            ChangeValue = collectionChange,
            ChangeText = $"{Math.Abs(collectionChange):N1}% vs last month",
            ChangeDirection = collectionChange >= 0 ? "Up" : "Down",
            Icon = "currency_rupee",
            Color = "#22c55e"
        });

        // Outstanding
        var outstanding = await _context.Bills
            .Where(b => b.SocietyId == societyId &&
                       (b.Status == "Pending" || b.Status == "Overdue"))
            .SumAsync(b => b.TotalAmount);

        cards.Add(new MiniKpiCardDto
        {
            Title = "Total Outstanding",
            Value = $"₹{outstanding:N0}",
            Subtitle = "Pending dues",
            Icon = "account_balance_wallet",
            Color = "#ef4444"
        });

        // Open Complaints
        var openComplaints = await _context.Set<Complaint>()
            .CountAsync(c => c.SocietyId == societyId &&
                            (c.Status == "Open" || c.Status == "InProgress"));

        cards.Add(new MiniKpiCardDto
        {
            Title = "Open Complaints",
            Value = openComplaints.ToString(),
            Subtitle = "Pending resolution",
            Icon = "support_agent",
            Color = "#f59e0b"
        });

        // Visitors Today
        var visitorsToday = await _context.Set<Visitor>()
            .CountAsync(v => v.SocietyId == societyId &&
                            v.EntryTime.Date == today);

        cards.Add(new MiniKpiCardDto
        {
            Title = "Visitors Today",
            Value = visitorsToday.ToString(),
            Subtitle = "Check-ins",
            Icon = "person",
            Color = "#3b82f6"
        });

        return cards;
    }

    #endregion

    #region Export

    public async Task<DashboardExportResponseDto> ExportDashboardAsync(Guid societyId, DashboardExportRequestDto request)
    {
        try
        {
            var query = new DashboardQueryDto
            {
                FromDate = request.FromDate,
                ToDate = request.ToDate
            };

            var dashboardResponse = await GetDashboardAsync(societyId, query);
            if (!dashboardResponse.Success || dashboardResponse.Dashboard == null)
            {
                return new DashboardExportResponseDto
                {
                    Success = false,
                    Message = "Failed to load dashboard data for export"
                };
            }

            var dashboard = dashboardResponse.Dashboard;
            var timestamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss");
            var fileName = $"dashboard_report_{timestamp}.{request.Format}";

            byte[] content;
            string contentType;

            switch (request.Format.ToLower())
            {
                case "csv":
                    content = GenerateCsvExport(dashboard, request);
                    contentType = "text/csv";
                    break;
                case "xlsx":
                case "pdf":
                default:
                    content = GenerateCsvExport(dashboard, request);
                    contentType = "text/csv";
                    fileName = $"dashboard_report_{timestamp}.csv";
                    break;
            }

            using var stream = new MemoryStream(content);
            var uploadResult = await _blobStorageService.UploadFileAsync(
                "dashboard-exports", fileName, stream, contentType);

            if (!uploadResult.Success)
            {
                return new DashboardExportResponseDto
                {
                    Success = false,
                    Message = "Failed to save export file"
                };
            }

            return new DashboardExportResponseDto
            {
                Success = true,
                Message = "Dashboard exported successfully",
                FileName = fileName,
                FileUrl = uploadResult.FileUrl,
                ContentType = contentType,
                FileSizeBytes = content.Length,
                GeneratedAt = DateTime.UtcNow,
                ExpiresAt = DateTime.UtcNow.AddHours(24)
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error exporting dashboard for society {SocietyId}", societyId);
            return new DashboardExportResponseDto
            {
                Success = false,
                Message = "An error occurred while exporting the dashboard"
            };
        }
    }

    #endregion

    #region Private Calculation Methods

    private async Task<CollectionKpiDto> CalculateCollectionKpisAsync(
        Guid societyId, DateTime fromDate, DateTime toDate, Guid? buildingId)
    {
        var today = DateTime.Today;
        var thisMonth = new DateTime(today.Year, today.Month, 1);
        var thisYear = new DateTime(today.Year, 1, 1);
        var lastMonth = thisMonth.AddMonths(-1);

        var paymentsQuery = _context.Payments
            .Include(p => p.Bill)
                .ThenInclude(b => b.Unit)
            .Where(p => p.Bill.SocietyId == societyId &&
                       (p.PaymentStatus == "Success" || p.PaymentStatus == "Completed"))
            .AsQueryable();

        if (buildingId.HasValue)
        {
            paymentsQuery = paymentsQuery.Where(p => p.Bill.Unit.BuildingId == buildingId.Value);
        }

        var allPayments = await paymentsQuery.ToListAsync();

        var paymentsThisMonth = allPayments.Where(p => p.CreatedAt >= thisMonth).ToList();
        var paymentsThisYear = allPayments.Where(p => p.CreatedAt >= thisYear).ToList();
        var paymentsToday = allPayments.Where(p => p.CreatedAt.Date == today).ToList();
        var paymentsLastMonth = allPayments.Where(p => p.CreatedAt >= lastMonth && p.CreatedAt < thisMonth).ToList();
        var paymentsInRange = allPayments.Where(p => p.CreatedAt >= fromDate && p.CreatedAt <= toDate).ToList();

        var totalThisMonth = paymentsThisMonth.Sum(p => p.Amount ?? 0);
        var totalLastMonth = paymentsLastMonth.Sum(p => p.Amount ?? 0);

        // Calculate collection rate
        var billsThisMonth = await _context.Bills
            .Where(b => b.SocietyId == societyId && b.GeneratedAt >= thisMonth)
            .SumAsync(b => (decimal?)b.TotalAmount) ?? 0;

        var billsQuery = _context.Bills.Where(b => b.SocietyId == societyId);
        if (buildingId.HasValue)
        {
            billsQuery = billsQuery.Where(b => b.Unit.BuildingId == buildingId.Value);
        }

        var totalBills = await billsQuery.SumAsync(b => (decimal?)b.TotalAmount) ?? 0;
        var totalCollected = allPayments.Sum(p => p.Amount ?? 0);

        var collectionByMethod = paymentsInRange
            .GroupBy(p => p.PaymentMethod ?? "Unknown")
            .ToDictionary(g => g.Key, g => g.Sum(p => p.Amount ?? 0));

        var countByMethod = paymentsInRange
            .GroupBy(p => p.PaymentMethod ?? "Unknown")
            .ToDictionary(g => g.Key, g => g.Count());

        // Monthly trend (last 12 months)
        var monthlyTrend = new List<MonthlyCollectionDto>();
        for (int i = 11; i >= 0; i--)
        {
            var monthStart = new DateTime(today.Year, today.Month, 1).AddMonths(-i);
            var monthEnd = monthStart.AddMonths(1);

            var monthPayments = allPayments
                .Where(p => p.CreatedAt >= monthStart && p.CreatedAt < monthEnd)
                .ToList();

            var monthBills = await _context.Bills
                .Where(b => b.SocietyId == societyId && b.GeneratedAt >= monthStart && b.GeneratedAt < monthEnd)
                .SumAsync(b => (decimal?)b.TotalAmount) ?? 0;

            var monthCollected = monthPayments.Sum(p => p.Amount ?? 0);

            monthlyTrend.Add(new MonthlyCollectionDto
            {
                Year = monthStart.Year,
                Month = monthStart.Month,
                MonthName = monthStart.ToString("MMM yyyy"),
                AmountCollected = monthCollected,
                PaymentCount = monthPayments.Count,
                CollectionRate = monthBills > 0 ? Math.Round(monthCollected / monthBills * 100, 1) : 0
            });
        }

        return new CollectionKpiDto
        {
            TotalCollected = totalCollected,
            TotalCollectedThisMonth = totalThisMonth,
            TotalCollectedThisYear = paymentsThisYear.Sum(p => p.Amount ?? 0),
            TotalCollectedToday = paymentsToday.Sum(p => p.Amount ?? 0),
            PaymentsThisMonth = paymentsThisMonth.Count,
            PaymentsThisYear = paymentsThisYear.Count,
            PaymentsToday = paymentsToday.Count,
            CollectionRateThisMonth = billsThisMonth > 0 ? Math.Round(totalThisMonth / billsThisMonth * 100, 1) : 0,
            CollectionRateOverall = totalBills > 0 ? Math.Round(totalCollected / totalBills * 100, 1) : 0,
            CollectionByMethod = collectionByMethod,
            CountByMethod = countByMethod,
            AveragePaymentAmount = paymentsInRange.Count > 0 ? paymentsInRange.Average(p => p.Amount ?? 0) : 0,
            LateFeeCollectedThisMonth = 0, // Would need late fee tracking
            LateFeeCollectedThisYear = 0,
            ChangeFromLastMonth = totalThisMonth - totalLastMonth,
            ChangePercentage = totalLastMonth > 0 ? Math.Round((totalThisMonth - totalLastMonth) / totalLastMonth * 100, 1) : 0,
            ChangeDirection = totalThisMonth >= totalLastMonth ? "Up" : "Down",
            MonthlyTrend = monthlyTrend
        };
    }

    private async Task<OutstandingKpiDto> CalculateOutstandingKpisAsync(
        Guid societyId, Guid? buildingId, int topDefaultersLimit)
    {
        var today = DateTime.Today;
        var lastMonth = today.AddMonths(-1);

        var billsQuery = _context.Bills
            .Include(b => b.Unit)
                .ThenInclude(u => u.Building)
            .Include(b => b.Unit)
                .ThenInclude(u => u.Wing)
            .Include(b => b.Unit)
                .ThenInclude(u => u.PrimaryOwner)
            .Where(b => b.SocietyId == societyId &&
                       (b.Status == "Pending" || b.Status == "Overdue"))
            .AsQueryable();

        if (buildingId.HasValue)
        {
            billsQuery = billsQuery.Where(b => b.Unit.BuildingId == buildingId.Value);
        }

        var pendingBills = await billsQuery.ToListAsync();

        var totalOutstanding = pendingBills.Sum(b => b.TotalAmount);
        var unitsWithDues = pendingBills.Select(b => b.UnitId).Distinct().Count();

        // Aging buckets
        var current = pendingBills.Where(b => (today - b.DueDate).Days <= 30).Sum(b => b.TotalAmount);
        var thirtyToSixty = pendingBills.Where(b => (today - b.DueDate).Days > 30 && (today - b.DueDate).Days <= 60).Sum(b => b.TotalAmount);
        var sixtyToNinety = pendingBills.Where(b => (today - b.DueDate).Days > 60 && (today - b.DueDate).Days <= 90).Sum(b => b.TotalAmount);
        var overNinety = pendingBills.Where(b => (today - b.DueDate).Days > 90).Sum(b => b.TotalAmount);

        var agingDistribution = new List<AgingBucketDto>
        {
            new() { Bucket = "0-30 Days", DaysMin = 0, DaysMax = 30, Amount = current, Count = pendingBills.Count(b => (today - b.DueDate).Days <= 30), Percentage = totalOutstanding > 0 ? Math.Round(current / totalOutstanding * 100, 1) : 0 },
            new() { Bucket = "31-60 Days", DaysMin = 31, DaysMax = 60, Amount = thirtyToSixty, Count = pendingBills.Count(b => (today - b.DueDate).Days > 30 && (today - b.DueDate).Days <= 60), Percentage = totalOutstanding > 0 ? Math.Round(thirtyToSixty / totalOutstanding * 100, 1) : 0 },
            new() { Bucket = "61-90 Days", DaysMin = 61, DaysMax = 90, Amount = sixtyToNinety, Count = pendingBills.Count(b => (today - b.DueDate).Days > 60 && (today - b.DueDate).Days <= 90), Percentage = totalOutstanding > 0 ? Math.Round(sixtyToNinety / totalOutstanding * 100, 1) : 0 },
            new() { Bucket = "90+ Days", DaysMin = 91, DaysMax = 9999, Amount = overNinety, Count = pendingBills.Count(b => (today - b.DueDate).Days > 90), Percentage = totalOutstanding > 0 ? Math.Round(overNinety / totalOutstanding * 100, 1) : 0 }
        };

        // Top defaulters
        var topDefaulters = pendingBills
            .GroupBy(b => b.UnitId)
            .Select(g =>
            {
                var unit = g.First().Unit;
                var oldestBill = g.OrderBy(b => b.DueDate).First();
                return new DefaulterDto
                {
                    UnitId = unit.UnitId,
                    UnitNumber = unit.UnitNumber,
                    BuildingName = unit.Building?.Name ?? string.Empty,
                    WingName = unit.Wing?.Name,
                    OwnerName = unit.PrimaryOwner?.FullName ?? "Unknown",
                    Mobile = unit.PrimaryOwner?.Mobile,
                    TotalOutstanding = g.Sum(b => b.TotalAmount),
                    OverdueDays = Math.Max(0, (today - oldestBill.DueDate).Days),
                    PendingBillCount = g.Count()
                };
            })
            .OrderByDescending(d => d.TotalOutstanding)
            .Take(topDefaultersLimit)
            .ToList();

        // By building
        var byBuilding = pendingBills
            .Where(b => b.Unit.Building != null)
            .GroupBy(b => new { b.Unit.BuildingId, BuildingName = b.Unit.Building!.Name })
            .Select(g => new BuildingOutstandingDto
            {
                BuildingId = g.Key.BuildingId ?? Guid.Empty,
                BuildingName = g.Key.BuildingName,
                TotalOutstanding = g.Sum(b => b.TotalAmount),
                UnitsWithDues = g.Select(b => b.UnitId).Distinct().Count()
            })
            .OrderByDescending(b => b.TotalOutstanding)
            .ToList();

        // Comparison with last month
        var lastMonthOutstanding = await _context.Bills
            .Where(b => b.SocietyId == societyId &&
                       (b.Status == "Pending" || b.Status == "Overdue") &&
                       b.GeneratedAt < lastMonth)
            .SumAsync(b => (decimal?)b.TotalAmount) ?? 0;

        return new OutstandingKpiDto
        {
            TotalOutstanding = totalOutstanding,
            OutstandingBillCount = pendingBills.Count,
            UnitsWithDues = unitsWithDues,
            AverageOutstandingPerUnit = unitsWithDues > 0 ? totalOutstanding / unitsWithDues : 0,
            Current = current,
            ThirtyToSixty = thirtyToSixty,
            SixtyToNinety = sixtyToNinety,
            OverNinety = overNinety,
            CurrentCount = pendingBills.Count(b => (today - b.DueDate).Days <= 30),
            ThirtyToSixtyCount = pendingBills.Count(b => (today - b.DueDate).Days > 30 && (today - b.DueDate).Days <= 60),
            SixtyToNinetyCount = pendingBills.Count(b => (today - b.DueDate).Days > 60 && (today - b.DueDate).Days <= 90),
            OverNinetyCount = pendingBills.Count(b => (today - b.DueDate).Days > 90),
            AgingDistribution = agingDistribution,
            TopDefaulters = topDefaulters,
            ByBuilding = byBuilding,
            ChangeFromLastMonth = totalOutstanding - lastMonthOutstanding,
            ChangePercentage = lastMonthOutstanding > 0 ? Math.Round((totalOutstanding - lastMonthOutstanding) / lastMonthOutstanding * 100, 1) : 0,
            ChangeDirection = totalOutstanding <= lastMonthOutstanding ? "Down" : "Up"
        };
    }

    private async Task<ComplaintKpiDto> CalculateComplaintKpisAsync(
        Guid societyId, DateTime fromDate, DateTime toDate, Guid? buildingId)
    {
        var today = DateTime.Today;
        var thisMonth = new DateTime(today.Year, today.Month, 1);
        var thisWeek = today.AddDays(-(int)today.DayOfWeek);

        var complaintsQuery = _context.Set<Complaint>()
            .Include(c => c.Category)
            .Include(c => c.Unit)
            .Include(c => c.RaisedByUser)
            .Where(c => c.SocietyId == societyId)
            .AsQueryable();

        if (buildingId.HasValue)
        {
            complaintsQuery = complaintsQuery.Where(c => c.BuildingId == buildingId.Value);
        }

        var allComplaints = await complaintsQuery.ToListAsync();

        var complaintsThisMonth = allComplaints.Where(c => c.RaisedAt >= thisMonth).ToList();
        var complaintsThisWeek = allComplaints.Where(c => c.RaisedAt >= thisWeek).ToList();
        var complaintsToday = allComplaints.Where(c => c.RaisedAt.Date == today).ToList();
        var complaintsInRange = allComplaints.Where(c => c.RaisedAt >= fromDate && c.RaisedAt <= toDate).ToList();

        var resolvedThisMonth = allComplaints.Where(c =>
            c.ResolvedAt.HasValue &&
            c.ResolvedAt.Value >= thisMonth).ToList();

        // Resolution time calculation
        var resolvedComplaints = allComplaints.Where(c => c.ResolvedAt.HasValue).ToList();
        var avgResolutionTime = resolvedComplaints.Count > 0
            ? resolvedComplaints.Average(c => (c.ResolvedAt!.Value - c.RaisedAt).TotalHours)
            : 0;

        var avgFirstResponseTime = allComplaints
            .Where(c => c.AssignedAt.HasValue)
            .Select(c => (c.AssignedAt!.Value - c.RaisedAt).TotalHours)
            .DefaultIfEmpty(0)
            .Average();

        // SLA calculations - using IsEscalated as proxy since SlaStatus doesn't exist
        var slaBreached = allComplaints.Count(c => c.IsEscalated && c.EscalationLevel >= 2);
        var slaAtRisk = allComplaints.Count(c => c.IsEscalated && c.EscalationLevel == 1);
        var totalSlaTracked = allComplaints.Count(c => c.ExpectedResolutionDate.HasValue);

        var byStatus = allComplaints.GroupBy(c => c.Status).ToDictionary(g => g.Key, g => g.Count());
        var byCategory = allComplaints.GroupBy(c => c.Category?.Name ?? "Uncategorized").ToDictionary(g => g.Key, g => g.Count());
        var byUrgency = allComplaints.GroupBy(c => c.Urgency).ToDictionary(g => g.Key, g => g.Count());

        // Monthly trend
        var monthlyTrend = new List<MonthlyComplaintDto>();
        for (int i = 5; i >= 0; i--)
        {
            var monthStart = new DateTime(today.Year, today.Month, 1).AddMonths(-i);
            var monthEnd = monthStart.AddMonths(1);

            var monthComplaints = allComplaints.Where(c => c.RaisedAt >= monthStart && c.RaisedAt < monthEnd).ToList();
            var monthResolved = monthComplaints.Where(c => c.ResolvedAt.HasValue).ToList();

            monthlyTrend.Add(new MonthlyComplaintDto
            {
                Year = monthStart.Year,
                Month = monthStart.Month,
                MonthName = monthStart.ToString("MMM yyyy"),
                Total = monthComplaints.Count,
                Resolved = monthResolved.Count,
                ResolutionRate = monthComplaints.Count > 0 ? Math.Round((decimal)monthResolved.Count / monthComplaints.Count * 100, 1) : 0,
                AvgResolutionHours = monthResolved.Count > 0 ? monthResolved.Average(c => (c.ResolvedAt!.Value - c.RaisedAt).TotalHours) : 0
            });
        }

        // Recent complaints
        var recentComplaints = allComplaints
            .OrderByDescending(c => c.RaisedAt)
            .Take(5)
            .Select(c => new ComplaintSummaryDto
            {
                ComplaintId = c.ComplaintId,
                ComplaintNumber = c.ComplaintNumber,
                Subject = c.Subject,
                Category = c.Category?.Name ?? "Uncategorized",
                Status = c.Status,
                Urgency = c.Urgency,
                UnitNumber = c.Unit?.UnitNumber ?? string.Empty,
                RaisedBy = c.RaisedByUser?.FullName ?? "Unknown",
                RaisedAt = c.RaisedAt,
                AgeInDays = (today - c.RaisedAt.Date).Days,
                IsEscalated = c.IsEscalated,
                SlaAtRisk = c.IsEscalated && c.EscalationLevel == 1
            })
            .ToList();

        return new ComplaintKpiDto
        {
            TotalComplaints = allComplaints.Count,
            OpenComplaints = allComplaints.Count(c => c.Status == "Open"),
            InProgressComplaints = allComplaints.Count(c => c.Status == "InProgress"),
            ResolvedComplaints = allComplaints.Count(c => c.Status == "Resolved"),
            ClosedComplaints = allComplaints.Count(c => c.Status == "Closed"),
            EscalatedComplaints = allComplaints.Count(c => c.IsEscalated),
            ReopenedComplaints = allComplaints.Count(c => c.Status == "Reopened"),
            ComplaintsThisMonth = complaintsThisMonth.Count,
            ComplaintsThisWeek = complaintsThisWeek.Count,
            ComplaintsToday = complaintsToday.Count,
            ResolvedThisMonth = resolvedThisMonth.Count,
            ResolutionRateThisMonth = complaintsThisMonth.Count > 0
                ? Math.Round((decimal)resolvedThisMonth.Count / complaintsThisMonth.Count * 100, 1)
                : 0,
            ResolutionRateOverall = allComplaints.Count > 0
                ? Math.Round((decimal)resolvedComplaints.Count / allComplaints.Count * 100, 1)
                : 0,
            AverageResolutionTimeHours = Math.Round(avgResolutionTime, 1),
            AverageFirstResponseTimeHours = Math.Round(avgFirstResponseTime, 1),
            SlaComplianceRate = totalSlaTracked > 0
                ? Math.Round((decimal)(totalSlaTracked - slaBreached) / totalSlaTracked * 100, 1)
                : 100,
            SlaBreachedCount = slaBreached,
            SlaAtRiskCount = slaAtRisk,
            ByStatus = byStatus,
            ByCategory = byCategory,
            ByUrgency = byUrgency,
            MonthlyTrend = monthlyTrend,
            RecentComplaints = recentComplaints
        };
    }

    private async Task<VisitorKpiDto> CalculateVisitorKpisAsync(
        Guid societyId, DateTime fromDate, DateTime toDate)
    {
        var today = DateTime.Today;
        var thisWeek = today.AddDays(-(int)today.DayOfWeek);
        var thisMonth = new DateTime(today.Year, today.Month, 1);
        var lastWeek = thisWeek.AddDays(-7);

        var visitors = await _context.Set<Visitor>()
            .Include(v => v.Unit)
                .ThenInclude(u => u.Building)
            .Where(v => v.SocietyId == societyId)
            .ToListAsync();

        var visitorsToday = visitors.Where(v => v.EntryTime.Date == today).ToList();
        var visitorsThisWeek = visitors.Where(v => v.EntryTime >= thisWeek).ToList();
        var visitorsThisMonth = visitors.Where(v => v.EntryTime >= thisMonth).ToList();
        var visitorsLastWeek = visitors.Where(v => v.EntryTime >= lastWeek && v.EntryTime < thisWeek).ToList();

        var currentlyInside = visitors.Count(v =>
            v.EntryTime.Date == today &&
            !v.ExitTime.HasValue);

        var byPurpose = visitorsThisMonth
            .GroupBy(v => v.Purpose)
            .ToDictionary(g => g.Key, g => g.Count());

        var vehiclesToday = visitorsToday.Count(v => v.HasVehicle);
        var twoWheelers = visitorsToday.Count(v => v.VehicleType == "TwoWheeler" || v.VehicleType == "Bike");
        var fourWheelers = visitorsToday.Count(v => v.VehicleType == "FourWheeler" || v.VehicleType == "Car");

        // Average visit duration
        var completedVisits = visitors
            .Where(v => v.ExitTime.HasValue)
            .ToList();

        var avgDuration = completedVisits.Count > 0
            ? completedVisits.Average(v => (v.ExitTime!.Value - v.EntryTime).TotalMinutes)
            : 0;

        // Hourly distribution
        var hourlyDistribution = Enumerable.Range(0, 24)
            .Select(hour =>
            {
                var count = visitorsToday.Count(v => v.EntryTime.Hour == hour);
                return new HourlyVisitorDto
                {
                    Hour = hour,
                    TimeRange = $"{hour:D2}:00 - {hour:D2}:59",
                    Count = count,
                    Percentage = visitorsToday.Count > 0 ? Math.Round((decimal)count / visitorsToday.Count * 100, 1) : 0
                };
            })
            .Where(h => h.Count > 0)
            .ToList();

        var peakHour = hourlyDistribution.OrderByDescending(h => h.Count).FirstOrDefault();

        // Top visited units
        var topVisitedUnits = visitorsThisMonth
            .Where(v => v.Unit != null)
            .GroupBy(v => new { v.UnitId, v.Unit!.UnitNumber, BuildingName = v.Unit.Building?.Name ?? "" })
            .Select(g => new UnitVisitorCountDto
            {
                UnitId = g.Key.UnitId,
                UnitNumber = g.Key.UnitNumber,
                BuildingName = g.Key.BuildingName,
                VisitorCount = g.Count()
            })
            .OrderByDescending(u => u.VisitorCount)
            .Take(5)
            .ToList();

        var changeFromLastWeek = visitorsLastWeek.Count > 0
            ? ((decimal)(visitorsThisWeek.Count - visitorsLastWeek.Count) / visitorsLastWeek.Count * 100)
            : 0;

        return new VisitorKpiDto
        {
            TotalVisitorsToday = visitorsToday.Count,
            TotalVisitorsThisWeek = visitorsThisWeek.Count,
            TotalVisitorsThisMonth = visitorsThisMonth.Count,
            CurrentlyInside = currentlyInside,
            CheckedIn = visitorsToday.Count(v => v.Status == "CheckedIn"),
            CheckedOut = visitorsToday.Count(v => v.Status == "CheckedOut"),
            PreApproved = visitorsToday.Count(v => v.IsPreApproved),
            Rejected = visitorsToday.Count(v => v.Status == "Rejected"),
            Expired = visitorsToday.Count(v => v.Status == "Expired"),
            ByPurpose = byPurpose,
            VehiclesParkedToday = vehiclesToday,
            TwoWheelers = twoWheelers,
            FourWheelers = fourWheelers,
            AverageVisitDurationMinutes = Math.Round(avgDuration, 1),
            HourlyDistribution = hourlyDistribution,
            PeakHour = peakHour?.Hour ?? 10,
            PeakHourRange = peakHour?.TimeRange ?? "10:00 - 10:59",
            ChangeFromLastWeek = Math.Round(changeFromLastWeek, 1),
            ChangeDirection = changeFromLastWeek >= 0 ? "Up" : "Down",
            TopVisitedUnits = topVisitedUnits
        };
    }

    private async Task<AmenityKpiDto> CalculateAmenityKpisAsync(
        Guid societyId, DateTime fromDate, DateTime toDate)
    {
        var today = DateTime.Today;
        var thisMonth = new DateTime(today.Year, today.Month, 1);
        var thisYear = new DateTime(today.Year, 1, 1);

        var amenities = await _context.Set<Amenity>()
            .Where(a => a.SocietyId == societyId)
            .ToListAsync();

        var bookings = await _context.Set<AmenityBooking>()
            .Include(b => b.Amenity)
            .Where(b => b.Amenity != null && b.Amenity.SocietyId == societyId)
            .ToListAsync();

        var bookingsThisMonth = bookings.Where(b => b.SlotDate >= thisMonth).ToList();
        var bookingsToday = bookings.Where(b => b.SlotDate?.Date == today).ToList();
        var bookingsThisYear = bookings.Where(b => b.SlotDate >= thisYear).ToList();

        // Revenue calculations (using Amenity.Fee)
        var revenueThisMonth = bookingsThisMonth
            .Where(b => b.Status == 1) // Assuming 1 = Completed
            .Sum(b => b.Amenity?.Fee ?? 0);

        var revenueThisYear = bookingsThisYear
            .Where(b => b.Status == 1)
            .Sum(b => b.Amenity?.Fee ?? 0);

        // Popular amenities
        var popularAmenities = bookings
            .Where(b => b.Amenity != null)
            .GroupBy(b => new { b.AmenityId, AmenityName = b.Amenity!.Name ?? "Unknown" })
            .Select(g => new AmenityUsageDto
            {
                AmenityId = g.Key.AmenityId ?? Guid.Empty,
                AmenityName = g.Key.AmenityName,
                BookingCount = g.Count(),
                Revenue = g.Where(b => b.Status == 1).Sum(b => b.Amenity?.Fee ?? 0)
            })
            .OrderByDescending(a => a.BookingCount)
            .Take(5)
            .ToList();

        // Monthly trend
        var monthlyTrend = new List<MonthlyAmenityDto>();
        for (int i = 5; i >= 0; i--)
        {
            var monthStart = new DateTime(today.Year, today.Month, 1).AddMonths(-i);
            var monthEnd = monthStart.AddMonths(1);

            var monthBookings = bookings.Where(b => b.SlotDate >= monthStart && b.SlotDate < monthEnd).ToList();

            monthlyTrend.Add(new MonthlyAmenityDto
            {
                Year = monthStart.Year,
                Month = monthStart.Month,
                MonthName = monthStart.ToString("MMM yyyy"),
                BookingCount = monthBookings.Count,
                Revenue = monthBookings.Where(b => b.Status == 1).Sum(b => b.Amenity?.Fee ?? 0)
            });
        }

        return new AmenityKpiDto
        {
            TotalAmenities = amenities.Count,
            ActiveAmenities = amenities.Count,
            TotalBookingsThisMonth = bookingsThisMonth.Count,
            TotalBookingsToday = bookingsToday.Count,
            PendingBookings = bookings.Count(b => b.Status == 0),
            CompletedBookings = bookings.Count(b => b.Status == 1),
            CancelledBookings = bookings.Count(b => b.Status == 2),
            RevenueThisMonth = revenueThisMonth,
            RevenueThisYear = revenueThisYear,
            AverageBookingValue = bookings.Count > 0 ? bookings.Average(b => b.Amenity?.Fee ?? 0) : 0,
            PopularAmenities = popularAmenities,
            MonthlyTrend = monthlyTrend
        };
    }

    private async Task<QuickStatsDto> CalculateQuickStatsAsync(Guid societyId)
    {
        var today = DateTime.Today;

        return new QuickStatsDto
        {
            PendingApprovals = 0, // Would need approval tracking
            UpcomingEvents = 0, // Would need events table
            ExpiringDocuments = await _context.Set<VendorDocument>()
                .CountAsync(d => d.Vendor.SocietyId == societyId && d.HasExpiry && d.ExpiryDate <= today.AddDays(30)),
            ExpiringContracts = await _context.Set<VendorContract>()
                .CountAsync(c => c.Vendor.SocietyId == societyId && c.Status == "Active" && c.EndDate <= today.AddDays(30)),
            UnassignedComplaints = await _context.Set<Complaint>()
                .CountAsync(c => c.SocietyId == societyId && c.Status == "Open" && c.AssignedTo == null),
            OverdueWorkOrders = await _context.Set<VendorWorkOrder>()
                .CountAsync(w => w.SocietyId == societyId &&
                    w.Status != "Completed" && w.Status != "Cancelled" &&
                    w.ScheduledDate.HasValue && w.ScheduledDate.Value < today),
            PendingDeliveries = await _context.Set<Delivery>()
                .CountAsync(d => d.SocietyId == societyId && d.Status == "AtGate"),
            StoredParcels = await _context.Set<Delivery>()
                .CountAsync(d => d.SocietyId == societyId && d.StoredAtSecurity)
        };
    }

    private async Task<TrendsDto> CalculateTrendsAsync(Guid societyId)
    {
        // Calculate trends comparing this month to last month
        var today = DateTime.Today;
        var thisMonth = new DateTime(today.Year, today.Month, 1);
        var lastMonth = thisMonth.AddMonths(-1);

        // Collection growth
        var collectionThisMonth = await _context.Payments
            .Include(p => p.Bill)
            .Where(p => p.Bill.SocietyId == societyId &&
                       (p.PaymentStatus == "Success" || p.PaymentStatus == "Completed") &&
                       p.CreatedAt >= thisMonth)
            .SumAsync(p => p.Amount ?? 0);

        var collectionLastMonth = await _context.Payments
            .Include(p => p.Bill)
            .Where(p => p.Bill.SocietyId == societyId &&
                       (p.PaymentStatus == "Success" || p.PaymentStatus == "Completed") &&
                       p.CreatedAt >= lastMonth &&
                       p.CreatedAt < thisMonth)
            .SumAsync(p => p.Amount ?? 0);

        var collectionGrowth = collectionLastMonth > 0
            ? Math.Round((collectionThisMonth - collectionLastMonth) / collectionLastMonth * 100, 1)
            : 0;

        // Property occupancy - would need historical tracking
        var propertyKpis = await GetPropertyKpisAsync(societyId);

        // Complaint reduction
        var complaintsThisMonth = await _context.Set<Complaint>()
            .CountAsync(c => c.SocietyId == societyId && c.RaisedAt >= thisMonth);

        var complaintsLastMonth = await _context.Set<Complaint>()
            .CountAsync(c => c.SocietyId == societyId && c.RaisedAt >= lastMonth && c.RaisedAt < thisMonth);

        var complaintReduction = complaintsLastMonth > 0
            ? Math.Round((decimal)(complaintsLastMonth - complaintsThisMonth) / complaintsLastMonth * 100, 1)
            : 0;

        // Calculate overall health score
        var healthScore = await GetHealthScoreAsync(societyId);

        return new TrendsDto
        {
            CollectionGrowth = collectionGrowth,
            OccupancyGrowth = 0, // Would need historical tracking
            ComplaintReductionRate = complaintReduction,
            VisitorGrowth = 0, // Would need historical tracking
            OverallHealthScore = healthScore.Rating,
            HealthScoreValue = healthScore.Score
        };
    }

    private async Task<List<RecentActivityItemDto>> GetRecentActivityAsync(Guid societyId, int limit)
    {
        var activities = new List<RecentActivityItemDto>();

        // Recent payments
        var recentPayments = await _context.Payments
            .Include(p => p.Bill)
                .ThenInclude(b => b.Unit)
            .Include(p => p.User)
            .Where(p => p.Bill.SocietyId == societyId &&
                       (p.PaymentStatus == "Success" || p.PaymentStatus == "Completed"))
            .OrderByDescending(p => p.CreatedAt)
            .Take(3)
            .ToListAsync();

        activities.AddRange(recentPayments.Select(p => new RecentActivityItemDto
        {
            ActivityType = "Payment",
            Title = "Payment Received",
            Description = $"₹{p.Amount:N0} from Unit {p.Bill.Unit.UnitNumber}",
            Timestamp = p.CreatedAt,
            TimeAgo = GetTimeAgo(p.CreatedAt),
            Icon = "payment",
            EntityId = p.PaymentId.ToString(),
            EntityType = "Payment"
        }));

        // Recent complaints
        var recentComplaints = await _context.Set<Complaint>()
            .Include(c => c.Unit)
            .Where(c => c.SocietyId == societyId)
            .OrderByDescending(c => c.RaisedAt)
            .Take(3)
            .ToListAsync();

        activities.AddRange(recentComplaints.Select(c => new RecentActivityItemDto
        {
            ActivityType = "Complaint",
            Title = c.Status == "Open" ? "New Complaint" : $"Complaint {c.Status}",
            Description = $"{c.Subject} - Unit {c.Unit?.UnitNumber ?? "N/A"}",
            Timestamp = c.RaisedAt,
            TimeAgo = GetTimeAgo(c.RaisedAt),
            Icon = "report_problem",
            EntityId = c.ComplaintId.ToString(),
            EntityType = "Complaint"
        }));

        // Recent visitors
        var recentVisitors = await _context.Set<Visitor>()
            .Include(v => v.Unit)
            .Where(v => v.SocietyId == societyId)
            .OrderByDescending(v => v.EntryTime)
            .Take(3)
            .ToListAsync();

        activities.AddRange(recentVisitors.Select(v => new RecentActivityItemDto
        {
            ActivityType = "Visitor",
            Title = "Visitor Check-in",
            Description = $"{v.Name} visiting Unit {v.Unit?.UnitNumber ?? "N/A"}",
            Timestamp = v.EntryTime,
            TimeAgo = GetTimeAgo(v.EntryTime),
            Icon = "person",
            EntityId = v.VisitorId.ToString(),
            EntityType = "Visitor"
        }));

        return activities
            .OrderByDescending(a => a.Timestamp)
            .Take(limit)
            .ToList();
    }

    private async Task<List<DashboardAlertDto>> GenerateAlertsAsync(Guid societyId)
    {
        var alerts = new List<DashboardAlertDto>();
        var today = DateTime.Today;

        // Overdue bills
        var overdueBills = await _context.Bills
            .CountAsync(b => b.SocietyId == societyId && b.Status == "Overdue");

        if (overdueBills > 0)
        {
            alerts.Add(new DashboardAlertDto
            {
                AlertType = "OverdueBills",
                Severity = overdueBills > 50 ? "Critical" : overdueBills > 20 ? "Warning" : "Info",
                Title = "Overdue Bills",
                Message = $"{overdueBills} bills are overdue and need attention",
                Count = overdueBills,
                ActionUrl = "/billing/overdue",
                CreatedAt = DateTime.UtcNow
            });
        }

        // Unassigned complaints
        var unassignedComplaints = await _context.Set<Complaint>()
            .CountAsync(c => c.SocietyId == societyId && c.Status == "Open" && c.AssignedTo == null);

        if (unassignedComplaints > 0)
        {
            alerts.Add(new DashboardAlertDto
            {
                AlertType = "UnassignedComplaints",
                Severity = unassignedComplaints > 10 ? "Warning" : "Info",
                Title = "Unassigned Complaints",
                Message = $"{unassignedComplaints} complaints need to be assigned",
                Count = unassignedComplaints,
                ActionUrl = "/complaints?status=Open",
                CreatedAt = DateTime.UtcNow
            });
        }

        // Expiring contracts
        var expiringContracts = await _context.Set<VendorContract>()
            .CountAsync(c => c.Vendor.SocietyId == societyId &&
                           c.Status == "Active" &&
                           c.EndDate <= today.AddDays(30));

        if (expiringContracts > 0)
        {
            alerts.Add(new DashboardAlertDto
            {
                AlertType = "ExpiringContracts",
                Severity = "Warning",
                Title = "Contracts Expiring Soon",
                Message = $"{expiringContracts} vendor contracts expiring within 30 days",
                Count = expiringContracts,
                ActionUrl = "/vendors/contracts?expiring=true",
                CreatedAt = DateTime.UtcNow
            });
        }

        // SLA breaches - using escalation as proxy
        var slaBreaches = await _context.Set<Complaint>()
            .CountAsync(c => c.SocietyId == societyId && c.IsEscalated && c.EscalationLevel >= 2);

        if (slaBreaches > 0)
        {
            alerts.Add(new DashboardAlertDto
            {
                AlertType = "SlaBreaches",
                Severity = "Critical",
                Title = "SLA Breaches",
                Message = $"{slaBreaches} complaints have breached SLA",
                Count = slaBreaches,
                ActionUrl = "/complaints?slaStatus=Breached",
                CreatedAt = DateTime.UtcNow
            });
        }

        return alerts.OrderByDescending(a => a.Severity switch
        {
            "Critical" => 3,
            "Warning" => 2,
            _ => 1
        }).ToList();
    }

    #endregion

    #region Helper Methods

    private static (DateTime fromDate, DateTime toDate) GetDateRange(DashboardQueryDto query)
    {
        if (query.FromDate.HasValue && query.ToDate.HasValue)
        {
            return (query.FromDate.Value.Date, query.ToDate.Value.Date);
        }

        var today = DateTime.Today;
        return query.Period?.ToLower() switch
        {
            "today" => (today, today),
            "thisweek" => (today.AddDays(-(int)today.DayOfWeek), today),
            "thismonth" => (new DateTime(today.Year, today.Month, 1), today),
            "thisquarter" => (new DateTime(today.Year, ((today.Month - 1) / 3) * 3 + 1, 1), today),
            "thisyear" => (new DateTime(today.Year, 1, 1), today),
            "last30days" => (today.AddDays(-30), today),
            "last90days" => (today.AddDays(-90), today),
            _ => (new DateTime(today.Year, today.Month, 1), today)
        };
    }

    private static string GetPeriodLabel(string? period, DateTime fromDate, DateTime toDate)
    {
        return period?.ToLower() switch
        {
            "today" => "Today",
            "thisweek" => "This Week",
            "thismonth" => "This Month",
            "thisquarter" => "This Quarter",
            "thisyear" => "This Year",
            "last30days" => "Last 30 Days",
            "last90days" => "Last 90 Days",
            _ => $"{fromDate:MMM dd} - {toDate:MMM dd, yyyy}"
        };
    }

    private static string GetTimeAgo(DateTime dateTime)
    {
        var timeSpan = DateTime.UtcNow - dateTime;

        if (timeSpan.TotalMinutes < 1) return "Just now";
        if (timeSpan.TotalMinutes < 60) return $"{(int)timeSpan.TotalMinutes}m ago";
        if (timeSpan.TotalHours < 24) return $"{(int)timeSpan.TotalHours}h ago";
        if (timeSpan.TotalDays < 7) return $"{(int)timeSpan.TotalDays}d ago";
        return dateTime.ToString("MMM dd");
    }

    private static int CalculateCollectionScore(CollectionKpiDto kpis)
    {
        // Score based on collection rate (max 100)
        return Math.Min(100, (int)kpis.CollectionRateOverall);
    }

    private static int CalculateComplaintScore(ComplaintKpiDto kpis)
    {
        // Score based on resolution rate and SLA compliance
        var resolutionScore = (int)kpis.ResolutionRateOverall;
        var slaScore = (int)kpis.SlaComplianceRate;
        return (resolutionScore + slaScore) / 2;
    }

    private async Task<int> CalculateMaintenanceScoreAsync(Guid societyId)
    {
        var totalWorkOrders = await _context.Set<VendorWorkOrder>()
            .CountAsync(w => w.SocietyId == societyId);

        if (totalWorkOrders == 0) return 80; // Default score if no work orders

        var completedOnTime = await _context.Set<VendorWorkOrder>()
            .CountAsync(w => w.SocietyId == societyId &&
                           (w.Status == "Completed" || w.Status == "Verified") &&
                           (!w.ScheduledDate.HasValue || w.CompletedAt <= w.ScheduledDate));

        return (int)((decimal)completedOnTime / totalWorkOrders * 100);
    }

    private async Task<int> CalculateComplianceScoreAsync(Guid societyId)
    {
        var today = DateTime.Today;

        var totalDocuments = await _context.Set<VendorDocument>()
            .CountAsync(d => d.Vendor.SocietyId == societyId && d.HasExpiry);

        if (totalDocuments == 0) return 100; // No documents to track

        var validDocuments = await _context.Set<VendorDocument>()
            .CountAsync(d => d.Vendor.SocietyId == societyId && d.HasExpiry && d.ExpiryDate > today);

        return (int)((decimal)validDocuments / totalDocuments * 100);
    }

    private static byte[] GenerateCsvExport(AdminDashboardDto dashboard, DashboardExportRequestDto request)
    {
        var csv = new StringBuilder();
        csv.AppendLine($"Dashboard Report for {dashboard.SocietyName}");
        csv.AppendLine($"Generated: {dashboard.GeneratedAt:yyyy-MM-dd HH:mm:ss}");
        csv.AppendLine($"Period: {dashboard.Period}");
        csv.AppendLine();

        if (request.IncludeCollectionReport)
        {
            csv.AppendLine("COLLECTION SUMMARY");
            csv.AppendLine($"Total Collected,₹{dashboard.Collection.TotalCollected:N2}");
            csv.AppendLine($"This Month,₹{dashboard.Collection.TotalCollectedThisMonth:N2}");
            csv.AppendLine($"Collection Rate,{dashboard.Collection.CollectionRateOverall}%");
            csv.AppendLine($"Payments This Month,{dashboard.Collection.PaymentsThisMonth}");
            csv.AppendLine();
        }

        if (request.IncludeOutstandingReport)
        {
            csv.AppendLine("OUTSTANDING SUMMARY");
            csv.AppendLine($"Total Outstanding,₹{dashboard.Outstanding.TotalOutstanding:N2}");
            csv.AppendLine($"Units with Dues,{dashboard.Outstanding.UnitsWithDues}");
            csv.AppendLine($"0-30 Days,₹{dashboard.Outstanding.Current:N2}");
            csv.AppendLine($"31-60 Days,₹{dashboard.Outstanding.ThirtyToSixty:N2}");
            csv.AppendLine($"61-90 Days,₹{dashboard.Outstanding.SixtyToNinety:N2}");
            csv.AppendLine($"90+ Days,₹{dashboard.Outstanding.OverNinety:N2}");
            csv.AppendLine();
        }

        if (request.IncludeComplaintReport)
        {
            csv.AppendLine("COMPLAINT SUMMARY");
            csv.AppendLine($"Total Complaints,{dashboard.Complaints.TotalComplaints}");
            csv.AppendLine($"Open,{dashboard.Complaints.OpenComplaints}");
            csv.AppendLine($"In Progress,{dashboard.Complaints.InProgressComplaints}");
            csv.AppendLine($"Resolved,{dashboard.Complaints.ResolvedComplaints}");
            csv.AppendLine($"Resolution Rate,{dashboard.Complaints.ResolutionRateOverall}%");
            csv.AppendLine();
        }

        if (request.IncludeVisitorReport)
        {
            csv.AppendLine("VISITOR SUMMARY");
            csv.AppendLine($"Today,{dashboard.Visitors.TotalVisitorsToday}");
            csv.AppendLine($"This Week,{dashboard.Visitors.TotalVisitorsThisWeek}");
            csv.AppendLine($"This Month,{dashboard.Visitors.TotalVisitorsThisMonth}");
            csv.AppendLine($"Currently Inside,{dashboard.Visitors.CurrentlyInside}");
            csv.AppendLine();
        }

        if (request.IncludeAmenityReport)
        {
            csv.AppendLine("AMENITY SUMMARY");
            csv.AppendLine($"Total Amenities,{dashboard.Amenities.TotalAmenities}");
            csv.AppendLine($"Bookings This Month,{dashboard.Amenities.TotalBookingsThisMonth}");
            csv.AppendLine($"Revenue This Month,₹{dashboard.Amenities.RevenueThisMonth:N2}");
            csv.AppendLine();
        }

        return Encoding.UTF8.GetBytes(csv.ToString());
    }

    #endregion
}
