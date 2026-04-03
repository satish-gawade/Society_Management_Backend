using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Society_Management.Data;
using Society_Management.Models.Configuration;
using Society_Management.Models.Entities;

namespace Society_Management.Services;

public interface IFailedAttemptLockoutService
{
    Task<(bool IsLocked, int RemainingAttempts, DateTime? LockoutUntil)> CheckLockoutStatusAsync(string mobile, Guid? societyId);
    Task RecordFailedAttemptAsync(string mobile, Guid? societyId, string reason, string? ipAddress = null);
    Task ResetFailedAttemptsAsync(string mobile, Guid? societyId);
    Task<List<FailedLoginAttempt>> GetFailedAttemptsAsync(string mobile, Guid? societyId, DateTime since);
}

public class FailedAttemptLockoutService : IFailedAttemptLockoutService
{
    private readonly SocietyManagementDbContext _context;
    private readonly OtpSettings _otpSettings;
    private readonly ILogger<FailedAttemptLockoutService> _logger;

    // Lockout configuration - could be moved to appsettings if needed
    private const int MaxFailedAttempts = 5;
    private const int LockoutMinutes = 30;
    private const int TrackingWindowMinutes = 60; // Track attempts within this window

    public FailedAttemptLockoutService(
        SocietyManagementDbContext context,
        IOptions<OtpSettings> otpSettings,
        ILogger<FailedAttemptLockoutService> logger)
    {
        _context = context;
        _otpSettings = otpSettings.Value;
        _logger = logger;
    }

    public async Task<(bool IsLocked, int RemainingAttempts, DateTime? LockoutUntil)> CheckLockoutStatusAsync(string mobile, Guid? societyId)
    {
        try
        {
            var trackingSince = DateTime.UtcNow.AddMinutes(-TrackingWindowMinutes);
            
            // Get recent failed attempts within tracking window
            var recentFailedAttempts = await _context.FailedLoginAttempts
                .Where(f => f.Mobile == mobile && f.SocietyId == societyId)
                .Where(f => f.CreatedAt >= trackingSince)
                .OrderByDescending(f => f.CreatedAt)
                .ToListAsync();

            if (!recentFailedAttempts.Any())
            {
                return (false, MaxFailedAttempts, null);
            }

            // Check if user is currently locked out
            var latestAttempt = recentFailedAttempts.First();
            var lockoutUntil = latestAttempt.CreatedAt.AddMinutes(LockoutMinutes);
            
            if (recentFailedAttempts.Count >= MaxFailedAttempts && DateTime.UtcNow < lockoutUntil)
            {
                _logger.LogWarning("User locked out: Mobile={Mobile}, LockoutUntil={LockoutUntil}", 
                    mobile, lockoutUntil);
                return (true, 0, lockoutUntil);
            }

            // Calculate remaining attempts
            var remainingAttempts = MaxFailedAttempts - recentFailedAttempts.Count;
            return (false, Math.Max(0, remainingAttempts), null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking lockout status for mobile: {Mobile}", mobile);
            // In case of error, don't block the user but log the issue
            return (false, MaxFailedAttempts, null);
        }
    }

    public async Task RecordFailedAttemptAsync(string mobile, Guid? societyId, string reason, string? ipAddress = null)
    {
        try
        {
            var failedAttempt = new FailedLoginAttempt
            {
                FailedAttemptId = Guid.NewGuid(),
                Mobile = mobile,
                SocietyId = societyId,
                AttemptType = "LOGIN",
                FailureReason = reason,
                IpAddress = ipAddress,
                CreatedAt = DateTime.UtcNow
            };

            _context.FailedLoginAttempts.Add(failedAttempt);
            await _context.SaveChangesAsync();

            // Check if this puts the user into lockout
            var (isLocked, remainingAttempts, lockoutUntil) = await CheckLockoutStatusAsync(mobile, societyId);
            
            if (isLocked)
            {
                _logger.LogWarning("User locked out after failed attempt: Mobile={Mobile}, Reason={Reason}, LockoutUntil={LockoutUntil}", 
                    mobile, reason, lockoutUntil);
            }
            else
            {
                _logger.LogInformation("Failed login attempt recorded: Mobile={Mobile}, Reason={Reason}, RemainingAttempts={RemainingAttempts}", 
                    mobile, reason, remainingAttempts);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error recording failed attempt for mobile: {Mobile}", mobile);
        }
    }

    public async Task ResetFailedAttemptsAsync(string mobile, Guid? societyId)
    {
        try
        {
            var trackingSince = DateTime.UtcNow.AddMinutes(-TrackingWindowMinutes);
            
            var recentFailedAttempts = await _context.FailedLoginAttempts
                .Where(f => f.Mobile == mobile && f.SocietyId == societyId)
                .Where(f => f.CreatedAt >= trackingSince)
                .ToListAsync();

            if (recentFailedAttempts.Any())
            {
                // Mark attempts as resolved instead of deleting for audit purposes
                foreach (var attempt in recentFailedAttempts)
                {
                    attempt.IsResolved = true;
                }

                await _context.SaveChangesAsync();
                
                _logger.LogInformation("Reset failed attempts for mobile: {Mobile}, Count: {Count}", 
                    mobile, recentFailedAttempts.Count);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error resetting failed attempts for mobile: {Mobile}", mobile);
        }
    }

    public async Task<List<FailedLoginAttempt>> GetFailedAttemptsAsync(string mobile, Guid? societyId, DateTime since)
    {
        try
        {
            return await _context.FailedLoginAttempts
                .Where(f => f.Mobile == mobile && f.SocietyId == societyId)
                .Where(f => f.CreatedAt >= since)
                .Where(f => !f.IsResolved)
                .OrderByDescending(f => f.CreatedAt)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting failed attempts for mobile: {Mobile}", mobile);
            return new List<FailedLoginAttempt>();
        }
    }
}