using Microsoft.EntityFrameworkCore;
using Society_Management.Data;
using Society_Management.Models.Entities;
using Society_Management.Models.DTOs.Auth;

namespace Society_Management.Services;

public interface ILoginHistoryService
{
    Task LogLoginAttemptAsync(LoginHistoryEntry entry);
    Task<List<LoginHistory>> GetUserLoginHistoryAsync(Guid userId, int take = 10);
    Task<List<LoginHistory>> GetFailedLoginAttemptsAsync(string mobile, Guid? societyId, DateTime since);

    // New admin methods
    Task<LoginHistoryResponseDto> GetLoginHistoryAsync(LoginHistorySearchDto searchDto, Guid? societyScope = null);
    Task<LoginHistoryStatsDto> GetLoginHistoryStatsAsync(DateTime? fromDate = null, DateTime? toDate = null, Guid? societyScope = null);
}

public class LoginHistoryEntry
{
    public Guid? UserId { get; set; }
    public Guid? SocietyId { get; set; }
    public string? Mobile { get; set; }
    public string? Email { get; set; }
    public string LoginStatus { get; set; } = string.Empty;
    public string? FailureReason { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public string LoginMethod { get; set; } = "OTP";
    public string? DeviceType { get; set; }
}

public class LoginHistoryService : ILoginHistoryService
{
    private readonly SocietyManagementDbContext _context;
    private readonly ILogger<LoginHistoryService> _logger;

    public LoginHistoryService(SocietyManagementDbContext context, ILogger<LoginHistoryService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task LogLoginAttemptAsync(LoginHistoryEntry entry)
    {
        try
        {
            var loginHistory = new LoginHistory
            {
                LoginHistoryId = Guid.NewGuid(),
                UserId = entry.UserId,
                SocietyId = entry.SocietyId,
                Mobile = entry.Mobile,
                Email = entry.Email,
                LoginStatus = entry.LoginStatus,
                FailureReason = entry.FailureReason,
                IpAddress = entry.IpAddress,
                UserAgent = entry.UserAgent,
                LoginMethod = entry.LoginMethod,
                DeviceType = entry.DeviceType,
                CreatedAt = DateTime.UtcNow
            };

            _context.LoginHistories.Add(loginHistory);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Login attempt logged for mobile: {Mobile}, status: {Status}", 
                entry.Mobile, entry.LoginStatus);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error logging login attempt for mobile: {Mobile}", entry.Mobile);
        }
    }

    public async Task<List<LoginHistory>> GetUserLoginHistoryAsync(Guid userId, int take = 10)
    {
        try
        {
            return await _context.LoginHistories
                .Where(lh => lh.UserId == userId)
                .OrderByDescending(lh => lh.CreatedAt)
                .Take(take)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting login history for user: {UserId}", userId);
            return new List<LoginHistory>();
        }
    }

    public async Task<List<LoginHistory>> GetFailedLoginAttemptsAsync(string mobile, Guid? societyId, DateTime since)
    {
        try
        {
            return await _context.LoginHistories
                .Where(lh => lh.Mobile == mobile && lh.SocietyId == societyId)
                .Where(lh => lh.LoginStatus == "FAILED")
                .Where(lh => lh.CreatedAt >= since)
                .OrderByDescending(lh => lh.CreatedAt)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting failed login attempts for mobile: {Mobile}", mobile);
            return new List<LoginHistory>();
        }
    }

    public async Task<LoginHistoryResponseDto> GetLoginHistoryAsync(LoginHistorySearchDto searchDto, Guid? societyScope = null)
    {
        try
        {
            // Validate page size
            if (searchDto.PageSize > 100) searchDto.PageSize = 100;
            if (searchDto.PageSize < 1) searchDto.PageSize = 20;
            if (searchDto.Page < 1) searchDto.Page = 1;

            var query = _context.LoginHistories
                .Include(lh => lh.User)
                .Include(lh => lh.Society)
                .AsQueryable();

            // Apply society scope for non-SuperAdmin users
            if (societyScope.HasValue)
            {
                query = query.Where(lh => lh.SocietyId == societyScope.Value);
            }

            // Apply filters
            if (searchDto.UserId.HasValue)
            {
                query = query.Where(lh => lh.UserId == searchDto.UserId.Value);
            }

            if (searchDto.SocietyId.HasValue)
            {
                query = query.Where(lh => lh.SocietyId == searchDto.SocietyId.Value);
            }

            if (!string.IsNullOrEmpty(searchDto.Mobile))
            {
                query = query.Where(lh => lh.Mobile != null && lh.Mobile.Contains(searchDto.Mobile));
            }

            if (!string.IsNullOrEmpty(searchDto.Email))
            {
                query = query.Where(lh => lh.Email != null && lh.Email.Contains(searchDto.Email));
            }

            if (!string.IsNullOrEmpty(searchDto.LoginStatus))
            {
                query = query.Where(lh => lh.LoginStatus == searchDto.LoginStatus.ToUpper());
            }

            if (!string.IsNullOrEmpty(searchDto.LoginMethod))
            {
                query = query.Where(lh => lh.LoginMethod == searchDto.LoginMethod.ToUpper());
            }

            if (!string.IsNullOrEmpty(searchDto.DeviceType))
            {
                query = query.Where(lh => lh.DeviceType == searchDto.DeviceType.ToUpper());
            }

            if (searchDto.FromDate.HasValue)
            {
                query = query.Where(lh => lh.CreatedAt >= searchDto.FromDate.Value);
            }

            if (searchDto.ToDate.HasValue)
            {
                query = query.Where(lh => lh.CreatedAt <= searchDto.ToDate.Value.AddDays(1));
            }

            if (!string.IsNullOrEmpty(searchDto.IpAddress))
            {
                query = query.Where(lh => lh.IpAddress == searchDto.IpAddress);
            }

            if (searchDto.FailedAttemptsOnly)
            {
                query = query.Where(lh => lh.LoginStatus == "FAILED" || lh.LoginStatus == "BLOCKED");
            }

            if (searchDto.SuccessfulLoginsOnly)
            {
                query = query.Where(lh => lh.LoginStatus == "SUCCESS");
            }

            // Get total count before pagination
            var totalRecords = await query.CountAsync();
            var totalPages = (int)Math.Ceiling((double)totalRecords / searchDto.PageSize);

            // Apply pagination and ordering
            var loginHistories = await query
                .OrderByDescending(lh => lh.CreatedAt)
                .Skip((searchDto.Page - 1) * searchDto.PageSize)
                .Take(searchDto.PageSize)
                .ToListAsync();

            // Map to DTOs
            var loginHistoryDtos = loginHistories.Select(MapToLoginHistoryDto).ToList();

            // Get statistics for the current filtered data
            var stats = await GetLoginHistoryStatsForQueryAsync(query);

            return new LoginHistoryResponseDto
            {
                Success = true,
                Message = $"Retrieved {loginHistoryDtos.Count} login history records",
                Page = searchDto.Page,
                PageSize = searchDto.PageSize,
                TotalRecords = totalRecords,
                TotalPages = totalPages,
                LoginHistories = loginHistoryDtos,
                Stats = stats
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting login history");
            return new LoginHistoryResponseDto
            {
                Success = false,
                Message = "An error occurred while retrieving login history"
            };
        }
    }

    public async Task<LoginHistoryStatsDto> GetLoginHistoryStatsAsync(DateTime? fromDate = null, DateTime? toDate = null, Guid? societyScope = null)
    {
        try
        {
            var query = _context.LoginHistories.AsQueryable();

            // Apply society scope
            if (societyScope.HasValue)
            {
                query = query.Where(lh => lh.SocietyId == societyScope.Value);
            }

            // Apply date filters
            if (fromDate.HasValue)
            {
                query = query.Where(lh => lh.CreatedAt >= fromDate.Value);
            }

            if (toDate.HasValue)
            {
                query = query.Where(lh => lh.CreatedAt <= toDate.Value.AddDays(1));
            }

            return await GetLoginHistoryStatsForQueryAsync(query);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting login history statistics");
            return new LoginHistoryStatsDto();
        }
    }

    private async Task<LoginHistoryStatsDto> GetLoginHistoryStatsForQueryAsync(IQueryable<LoginHistory> query)
    {
        try
        {
            var totalAttempts = await query.CountAsync();
            var successfulLogins = await query.CountAsync(lh => lh.LoginStatus == "SUCCESS");
            var failedAttempts = await query.CountAsync(lh => lh.LoginStatus == "FAILED");
            var blockedAttempts = await query.CountAsync(lh => lh.LoginStatus == "BLOCKED");
            var uniqueUsers = await query.Where(lh => lh.UserId.HasValue).Select(lh => lh.UserId).Distinct().CountAsync();
            var uniqueSocieties = await query.Where(lh => lh.SocietyId.HasValue).Select(lh => lh.SocietyId).Distinct().CountAsync();

            var lastSuccessfulLogin = await query
                .Where(lh => lh.LoginStatus == "SUCCESS")
                .OrderByDescending(lh => lh.CreatedAt)
                .Select(lh => lh.CreatedAt)
                .FirstOrDefaultAsync();

            var lastFailedAttempt = await query
                .Where(lh => lh.LoginStatus == "FAILED")
                .OrderByDescending(lh => lh.CreatedAt)
                .Select(lh => lh.CreatedAt)
                .FirstOrDefaultAsync();

            // Get breakdowns
            var loginMethodBreakdown = await query
                .GroupBy(lh => lh.LoginMethod)
                .Select(g => new { Method = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Method, x => x.Count);

            var deviceTypeBreakdown = await query
                .Where(lh => !string.IsNullOrEmpty(lh.DeviceType))
                .GroupBy(lh => lh.DeviceType)
                .Select(g => new { DeviceType = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.DeviceType!, x => x.Count);

            var loginStatusBreakdown = await query
                .GroupBy(lh => lh.LoginStatus)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Status, x => x.Count);

            return new LoginHistoryStatsDto
            {
                TotalAttempts = totalAttempts,
                SuccessfulLogins = successfulLogins,
                FailedAttempts = failedAttempts,
                BlockedAttempts = blockedAttempts,
                UniqueUsers = uniqueUsers,
                UniqueSocieties = uniqueSocieties,
                LastSuccessfulLogin = lastSuccessfulLogin == default ? null : lastSuccessfulLogin,
                LastFailedAttempt = lastFailedAttempt == default ? null : lastFailedAttempt,
                LoginMethodBreakdown = loginMethodBreakdown,
                DeviceTypeBreakdown = deviceTypeBreakdown,
                LoginStatusBreakdown = loginStatusBreakdown
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calculating login history statistics");
            return new LoginHistoryStatsDto();
        }
    }

    private static LoginHistoryDto MapToLoginHistoryDto(LoginHistory loginHistory)
    {
        return new LoginHistoryDto
        {
            LoginHistoryId = loginHistory.LoginHistoryId,
            UserId = loginHistory.UserId,
            UserFullName = loginHistory.User?.FullName ?? loginHistory.Mobile ?? loginHistory.Email,
            SocietyId = loginHistory.SocietyId,
            SocietyName = loginHistory.Society?.Name,
            Mobile = loginHistory.Mobile,
            Email = loginHistory.Email,
            LoginStatus = loginHistory.LoginStatus,
            FailureReason = loginHistory.FailureReason,
            IpAddress = loginHistory.IpAddress,
            UserAgent = loginHistory.UserAgent,
            LoginMethod = loginHistory.LoginMethod,
            DeviceType = loginHistory.DeviceType,
            CreatedAt = loginHistory.CreatedAt,
            TimeAgo = GetTimeAgoString(loginHistory.CreatedAt)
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
}