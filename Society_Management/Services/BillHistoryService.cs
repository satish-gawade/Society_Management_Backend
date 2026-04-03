using Microsoft.EntityFrameworkCore;
using Society_Management.Data;
using Society_Management.Models.DTOs.Billing;
using Society_Management.Models.Entities;

namespace Society_Management.Services;

public interface IBillHistoryService
{
    Task<BillHistoryResponseDto> GetUnitBillHistoryAsync(Guid unitId, BillHistoryRequestDto request);
    Task<UnitBillStatsDto> GetUnitBillStatsAsync(Guid unitId);
    Task<BillHistoryDto?> GetBillDetailsAsync(Guid billId);
    Task<BillDownloadResponseDto> GetBillDownloadLinkAsync(Guid billId, bool regeneratePdf = false);
    Task<List<BillHistoryDto>> GetOverdueBillsForUnitAsync(Guid unitId);
    Task<BillHistorySummaryDto> GetBillSummaryForUnitAsync(Guid unitId, DateTime? fromDate = null, DateTime? toDate = null);
}

public class BillHistoryService : IBillHistoryService
{
    private readonly SocietyManagementDbContext _context;
    private readonly ILogger<BillHistoryService> _logger;
    private readonly IBillPdfService _billPdfService;
    private readonly IBlobStorageService _blobStorageService;

    public BillHistoryService(
        SocietyManagementDbContext context,
        ILogger<BillHistoryService> logger,
        IBillPdfService billPdfService,
        IBlobStorageService blobStorageService)
    {
        _context = context;
        _logger = logger;
        _billPdfService = billPdfService;
        _blobStorageService = blobStorageService;
    }

    public async Task<BillHistoryResponseDto> GetUnitBillHistoryAsync(Guid unitId, BillHistoryRequestDto request)
    {
        try
        {
            var query = _context.Bills
                .Include(b => b.Unit)
                .Include(b => b.MaintenanceSetting)
                .Include(b => b.Payments)
                .Where(b => b.UnitId == unitId);

            // Apply filters
            if (request.FromDate.HasValue)
            {
                query = query.Where(b => b.DueDate >= request.FromDate.Value);
            }

            if (request.ToDate.HasValue)
            {
                query = query.Where(b => b.DueDate <= request.ToDate.Value);
            }

            if (!string.IsNullOrEmpty(request.Status))
            {
                query = query.Where(b => b.Status == request.Status);
            }

            if (!string.IsNullOrEmpty(request.BillType))
            {
                query = query.Where(b => b.BillType == request.BillType);
            }

            // Get total count before pagination
            var totalCount = await query.CountAsync();

            // Apply sorting
            query = ApplySorting(query, request.SortBy, request.SortOrder);

            // Apply pagination
            var bills = await query
                .Skip((request.Page - 1) * request.PageSize)
                .Take(request.PageSize)
                .ToListAsync();

            var billHistoryDtos = await Task.WhenAll(bills.Select(async b => await MapToBillHistoryDto(b)));

            // Calculate summary
            var summary = await GetBillSummaryForUnitAsync(unitId, request.FromDate, request.ToDate);

            var totalPages = (int)Math.Ceiling((double)totalCount / request.PageSize);

            return new BillHistoryResponseDto
            {
                Bills = billHistoryDtos.ToList(),
                TotalCount = totalCount,
                Page = request.Page,
                PageSize = request.PageSize,
                TotalPages = totalPages,
                HasNextPage = request.Page < totalPages,
                HasPreviousPage = request.Page > 1,
                Summary = summary
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting bill history for unit {UnitId}", unitId);
            throw;
        }
    }

    public async Task<UnitBillStatsDto> GetUnitBillStatsAsync(Guid unitId)
    {
        try
        {
            var unit = await _context.Units.FindAsync(unitId);
            if (unit == null) throw new ArgumentException("Unit not found");

            var currentYear = DateTime.UtcNow.Year;
            var currentMonth = DateTime.UtcNow.Month;

            // Current period summary (last 12 months)
            var currentPeriodStart = new DateTime(currentYear - 1, currentMonth + 1, 1);
            var currentPeriodSummary = await GetBillSummaryForUnitAsync(unitId, currentPeriodStart, DateTime.UtcNow);

            // Last year summary
            var lastYearStart = new DateTime(currentYear - 1, 1, 1);
            var lastYearEnd = new DateTime(currentYear - 1, 12, 31);
            var lastYearSummary = await GetBillSummaryForUnitAsync(unitId, lastYearStart, lastYearEnd);

            // Monthly stats for the last 12 months
            var monthlyStats = new List<MonthlyBillStatsDto>();
            
            for (int i = 11; i >= 0; i--)
            {
                var statsMonth = DateTime.UtcNow.AddMonths(-i);
                var monthStart = new DateTime(statsMonth.Year, statsMonth.Month, 1);
                var monthEnd = monthStart.AddMonths(1).AddDays(-1);

                var monthlyBills = await _context.Bills
                    .Include(b => b.Payments)
                    .Where(b => b.UnitId == unitId && 
                               b.DueDate >= monthStart && 
                               b.DueDate <= monthEnd)
                    .ToListAsync();

                var monthStat = new MonthlyBillStatsDto
                {
                    Year = statsMonth.Year,
                    Month = statsMonth.Month,
                    MonthName = statsMonth.ToString("MMMM yyyy"),
                    TotalAmount = monthlyBills.Sum(b => b.Amount),
                    TotalPaid = monthlyBills.SelectMany(b => b.Payments).Sum(p => p.Amount ?? 0),
                    LateFees = monthlyBills.Sum(b => b.LateFeeAmount ?? 0),
                    BillCount = monthlyBills.Count,
                    AllPaid = monthlyBills.All(b => b.Status == "Paid")
                };

                monthlyStats.Add(monthStat);
            }

            return new UnitBillStatsDto
            {
                UnitId = unitId,
                UnitNumber = unit.UnitNumber,
                CurrentPeriodSummary = currentPeriodSummary,
                LastYearSummary = lastYearSummary,
                MonthlyStats = monthlyStats
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting bill stats for unit {UnitId}", unitId);
            throw;
        }
    }

    public async Task<BillHistoryDto?> GetBillDetailsAsync(Guid billId)
    {
        try
        {
            var bill = await _context.Bills
                .Include(b => b.Unit)
                .Include(b => b.MaintenanceSetting)
                .Include(b => b.Payments)
                .FirstOrDefaultAsync(b => b.BillId == billId);

            if (bill == null) return null;

            return await MapToBillHistoryDto(bill);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting bill details for {BillId}", billId);
            throw;
        }
    }

    public async Task<BillDownloadResponseDto> GetBillDownloadLinkAsync(Guid billId, bool regeneratePdf = false)
    {
        try
        {
            var bill = await _context.Bills
                .Include(b => b.Unit)
                .Include(b => b.MaintenanceSetting)
                .FirstOrDefaultAsync(b => b.BillId == billId);

            if (bill == null)
            {
                return new BillDownloadResponseDto
                {
                    IsSuccess = false,
                    ErrorMessage = "Bill not found"
                };
            }

            string? downloadUrl = null;
            bool wasRegenerated = false;

            // Check if PDF exists and regeneration is not forced
            if (!regeneratePdf && !string.IsNullOrEmpty(bill.PdfUrl))
            {
                // Try to get existing PDF download URL
                try
                {
                    downloadUrl = await _blobStorageService.GetFileDownloadUrlAsync(bill.PdfUrl, TimeSpan.FromHours(1));
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Existing PDF not accessible, will regenerate for bill {BillId}", billId);
                    regeneratePdf = true;
                }
            }

            // Generate PDF if needed
            if (regeneratePdf || string.IsNullOrEmpty(downloadUrl))
            {
                var pdfResult = await _billPdfService.GenerateBillPdfAsync(billId);
                
                if (pdfResult.Success && !string.IsNullOrEmpty(pdfResult.PdfUrl))
                {
                    downloadUrl = await _blobStorageService.GetFileDownloadUrlAsync(pdfResult.PdfUrl, TimeSpan.FromHours(1));
                    wasRegenerated = true;
                }
                else
                {
                    return new BillDownloadResponseDto
                    {
                        IsSuccess = false,
                        ErrorMessage = pdfResult.Message ?? "Failed to generate PDF"
                    };
                }
            }

            // Get file size if possible
            long? fileSize = null;
            try
            {
                if (!string.IsNullOrEmpty(bill.PdfUrl))
                {
                    var fileInfo = await _blobStorageService.GetFileInfoAsync(bill.PdfUrl);
                    fileSize = fileInfo?.Size;
                }
            }
            catch
            {
                // File size is optional, continue without it
            }

            return new BillDownloadResponseDto
            {
                IsSuccess = true,
                DownloadUrl = downloadUrl,
                FileName = bill.PdfFileName ?? $"Bill_{bill.BillNumber}.pdf",
                FileSize = fileSize,
                ExpiryTime = DateTime.UtcNow.AddHours(1),
                WasRegenerated = wasRegenerated
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting download link for bill {BillId}", billId);
            return new BillDownloadResponseDto
            {
                IsSuccess = false,
                ErrorMessage = "An error occurred while processing the request"
            };
        }
    }

    public async Task<List<BillHistoryDto>> GetOverdueBillsForUnitAsync(Guid unitId)
    {
        try
        {
            var today = DateTime.UtcNow.Date;
            
            var overdueBills = await _context.Bills
                .Include(b => b.Unit)
                .Include(b => b.MaintenanceSetting)
                .Include(b => b.Payments)
                .Where(b => b.UnitId == unitId && 
                           b.Status == "Pending" && 
                           b.DueDate < today)
                .OrderBy(b => b.DueDate)
                .ToListAsync();

            var result = await Task.WhenAll(overdueBills.Select(async b => await MapToBillHistoryDto(b)));
            return result.ToList();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting overdue bills for unit {UnitId}", unitId);
            throw;
        }
    }

    public async Task<BillHistorySummaryDto> GetBillSummaryForUnitAsync(Guid unitId, DateTime? fromDate = null, DateTime? toDate = null)
    {
        try
        {
            var query = _context.Bills
                .Include(b => b.Payments)
                .Where(b => b.UnitId == unitId);

            if (fromDate.HasValue)
            {
                query = query.Where(b => b.DueDate >= fromDate.Value);
            }

            if (toDate.HasValue)
            {
                query = query.Where(b => b.DueDate <= toDate.Value);
            }

            var bills = await query.ToListAsync();
            var today = DateTime.UtcNow.Date;

            var summary = new BillHistorySummaryDto
            {
                TotalBills = bills.Count,
                PaidBills = bills.Count(b => b.Status == "Paid"),
                PendingBills = bills.Count(b => b.Status == "Pending"),
                OverdueBills = bills.Count(b => b.Status == "Pending" && b.DueDate < today),
                TotalAmount = bills.Sum(b => b.TotalAmount),
                TotalPaid = bills.SelectMany(b => b.Payments).Sum(p => p.Amount ?? 0),
                TotalLateFees = bills.Sum(b => b.LateFeeAmount ?? 0),
                LastPaymentDate = bills.SelectMany(b => b.Payments).Max(p => (DateTime?)p.CreatedAt),
                NextDueDate = bills.Where(b => b.Status == "Pending" && b.DueDate >= today)
                                  .Min(b => (DateTime?)b.DueDate)
            };

            summary.TotalPending = summary.TotalAmount - summary.TotalPaid;

            return summary;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting bill summary for unit {UnitId}", unitId);
            throw;
        }
    }

    private async Task<BillHistoryDto> MapToBillHistoryDto(Bill bill)
    {
        var today = DateTime.UtcNow.Date;
        var daysOverdue = bill.Status == "Pending" && bill.DueDate < today ? 
            (today - bill.DueDate.Date).Days : 0;

        var payments = bill.Payments.Select(p => new BillPaymentSummaryDto
        {
            PaymentId = p.PaymentId,
            Amount = p.Amount ?? 0,
            PaymentDate = p.CreatedAt,
            PaymentMethod = p.TxnId ?? "Unknown",
            TransactionReference = p.TxnId,
            Status = GetPaymentStatus(p.Status)
        }).ToList();

        var totalPaid = payments.Sum(p => p.Amount);
        
        // Generate PDF download URL if PDF exists
        string? pdfDownloadUrl = null;
        if (!string.IsNullOrEmpty(bill.PdfUrl))
        {
            try
            {
                pdfDownloadUrl = await _blobStorageService.GetFileDownloadUrlAsync(bill.PdfUrl, TimeSpan.FromHours(1));
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Could not generate download URL for bill {BillId}", bill.BillId);
            }
        }

        return new BillHistoryDto
        {
            BillId = bill.BillId,
            BillNumber = bill.BillNumber ?? "N/A",
            Amount = bill.Amount,
            LateFeeAmount = bill.LateFeeAmount,
            TotalAmount = bill.TotalAmount,
            DueDate = bill.DueDate,
            LateFeeApplicableDate = bill.LateFeeApplicableDate,
            Status = bill.Status,
            BillType = bill.BillType,
            Description = bill.Description,
            GeneratedAt = bill.GeneratedAt,
            PaidAt = bill.PaidAt,
            DaysOverdue = daysOverdue,
            IsOverdue = bill.Status == "Pending" && bill.DueDate < today,
            HasPdf = !string.IsNullOrEmpty(bill.PdfUrl),
            PdfDownloadUrl = pdfDownloadUrl,
            PdfFileName = bill.PdfFileName,
            PdfGeneratedAt = bill.PdfGeneratedAt,
            Payments = payments,
            TotalPaid = totalPaid,
            RemainingAmount = bill.TotalAmount - totalPaid,
            HasLateFee = bill.LateFeeAmount.HasValue && bill.LateFeeAmount > 0,
            LateFeeReason = bill.LateFeeAmount.HasValue && bill.LateFeeAmount > 0 ? 
                $"Late fee applied - {daysOverdue} days overdue" : null
        };
    }

    private IQueryable<Bill> ApplySorting(IQueryable<Bill> query, string? sortBy, string? sortOrder)
    {
        var isAscending = sortOrder?.ToLower() != "desc";

        return (sortBy?.ToLower()) switch
        {
            "generatedat" => isAscending ? query.OrderBy(b => b.GeneratedAt) : query.OrderByDescending(b => b.GeneratedAt),
            "amount" => isAscending ? query.OrderBy(b => b.TotalAmount) : query.OrderByDescending(b => b.TotalAmount),
            "status" => isAscending ? query.OrderBy(b => b.Status) : query.OrderByDescending(b => b.Status),
            "billnumber" => isAscending ? query.OrderBy(b => b.BillNumber) : query.OrderByDescending(b => b.BillNumber),
            _ => isAscending ? query.OrderBy(b => b.DueDate) : query.OrderByDescending(b => b.DueDate) // Default to DueDate
        };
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
}