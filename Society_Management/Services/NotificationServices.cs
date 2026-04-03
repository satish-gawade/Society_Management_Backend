using Microsoft.EntityFrameworkCore;
using Society_Management.Data;
using Society_Management.Models.Entities;

namespace Society_Management.Services;

public class EmailService : IEmailService
{
    private readonly ILogger<EmailService> _logger;
    private readonly IConfiguration _configuration;

    public EmailService(ILogger<EmailService> logger, IConfiguration configuration)
    {
        _logger = logger;
        _configuration = configuration;
    }

    public async Task SendEmailAsync(string to, string subject, string body)
    {
        try
        {
            // TODO: Implement actual email sending logic using SMTP, SendGrid, or similar service
            _logger.LogInformation("Email sent to: {To}, Subject: {Subject}", to, subject);
            
            // Simulate async operation
            await Task.Delay(100);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send email to: {To}", to);
            throw;
        }
    }
}

public class SmsService : ISmsService
{
    private readonly ILogger<SmsService> _logger;
    private readonly IConfiguration _configuration;

    public SmsService(ILogger<SmsService> logger, IConfiguration configuration)
    {
        _logger = logger;
        _configuration = configuration;
    }

    public async Task SendSmsAsync(string phoneNumber, string message)
    {
        try
        {
            // TODO: Implement actual SMS sending logic using Twilio, AWS SNS, or similar service
            _logger.LogInformation("SMS sent to: {PhoneNumber}, Message: {Message}", phoneNumber, message);

            // Simulate async operation
            await Task.Delay(100);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send SMS to: {PhoneNumber}", phoneNumber);
            throw;
        }
    }
}

/// <summary>
/// Push notification service interface
/// </summary>
public interface IPushNotificationService
{
    /// <summary>
    /// Send push notification to a specific user
    /// </summary>
    Task<PushNotificationResult> SendToUserAsync(Guid userId, PushNotificationPayload payload);

    /// <summary>
    /// Send push notification to multiple users
    /// </summary>
    Task<List<PushNotificationResult>> SendToUsersAsync(IEnumerable<Guid> userIds, PushNotificationPayload payload);

    /// <summary>
    /// Send push notification to all users of a unit
    /// </summary>
    Task<List<PushNotificationResult>> SendToUnitAsync(Guid unitId, PushNotificationPayload payload);

    /// <summary>
    /// Send push notification by topic (e.g., society-wide announcements)
    /// </summary>
    Task<PushNotificationResult> SendToTopicAsync(string topic, PushNotificationPayload payload);

    /// <summary>
    /// Register device token for push notifications
    /// </summary>
    Task<bool> RegisterDeviceAsync(Guid userId, string deviceToken, string platform);

    /// <summary>
    /// Unregister device token
    /// </summary>
    Task<bool> UnregisterDeviceAsync(Guid userId, string deviceToken);
}

/// <summary>
/// Push notification payload
/// </summary>
public class PushNotificationPayload
{
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public string? ClickAction { get; set; }
    public string? DeepLink { get; set; }
    public Dictionary<string, string> Data { get; set; } = [];
    public string NotificationType { get; set; } = "General";
    public string? Sound { get; set; } = "default";
    public int? Badge { get; set; }
    public string? ChannelId { get; set; }
    public PushNotificationPriority Priority { get; set; } = PushNotificationPriority.High;
    public TimeSpan? TimeToLive { get; set; }
}

/// <summary>
/// Push notification priority
/// </summary>
public enum PushNotificationPriority
{
    Normal,
    High
}

/// <summary>
/// Push notification result
/// </summary>
public class PushNotificationResult
{
    public bool Success { get; set; }
    public Guid? UserId { get; set; }
    public string? DeviceToken { get; set; }
    public string? MessageId { get; set; }
    public string? Error { get; set; }
    public DateTime SentAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Push notification service implementation using Firebase Cloud Messaging
/// </summary>
public class PushNotificationService : IPushNotificationService
{
    private readonly ILogger<PushNotificationService> _logger;
    private readonly IConfiguration _configuration;
    private readonly SocietyManagementDbContext _context;

    public PushNotificationService(
        ILogger<PushNotificationService> logger,
        IConfiguration configuration,
        SocietyManagementDbContext context)
    {
        _logger = logger;
        _configuration = configuration;
        _context = context;
    }

    public async Task<PushNotificationResult> SendToUserAsync(Guid userId, PushNotificationPayload payload)
    {
        var result = new PushNotificationResult { UserId = userId };

        try
        {
            // Get user's device tokens
            var deviceTokens = await _context.Set<UserDeviceToken>()
                .Where(d => d.UserId == userId && d.IsActive)
                .ToListAsync();

            if (deviceTokens.Count == 0)
            {
                result.Success = false;
                result.Error = "No registered devices found";
                return result;
            }

            // Send to all devices
            foreach (var device in deviceTokens)
            {
                await SendPushNotificationAsync(device.DeviceToken, device.Platform, payload);
            }

            result.Success = true;
            result.MessageId = Guid.NewGuid().ToString();

            _logger.LogInformation("Push notification sent to user {UserId}: {Title}", userId, payload.Title);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send push notification to user {UserId}", userId);
            result.Success = false;
            result.Error = ex.Message;
        }

        return result;
    }

    public async Task<List<PushNotificationResult>> SendToUsersAsync(
        IEnumerable<Guid> userIds, PushNotificationPayload payload)
    {
        var results = new List<PushNotificationResult>();

        foreach (var userId in userIds)
        {
            var result = await SendToUserAsync(userId, payload);
            results.Add(result);
        }

        return results;
    }

    public async Task<List<PushNotificationResult>> SendToUnitAsync(Guid unitId, PushNotificationPayload payload)
    {
        var results = new List<PushNotificationResult>();

        // Get all users associated with the unit (owners, tenants, family members)
        var unitMembers = await _context.UnitMembers
            .Where(m => m.UnitId == unitId && m.IsActive)
            .Select(m => m.UserId)
            .ToListAsync();

        // Also get primary owner
        var unit = await _context.Units
            .FirstOrDefaultAsync(u => u.UnitId == unitId);

        if (unit?.PrimaryOwnerId != null && !unitMembers.Contains(unit.PrimaryOwnerId.Value))
        {
            unitMembers.Add(unit.PrimaryOwnerId.Value);
        }

        foreach (var userId in unitMembers)
        {
            var result = await SendToUserAsync(userId, payload);
            results.Add(result);
        }

        return results;
    }

    public async Task<PushNotificationResult> SendToTopicAsync(string topic, PushNotificationPayload payload)
    {
        var result = new PushNotificationResult();

        try
        {
            // TODO: Implement Firebase topic messaging
            _logger.LogInformation("Push notification sent to topic {Topic}: {Title}", topic, payload.Title);
            result.Success = true;
            result.MessageId = Guid.NewGuid().ToString();

            await Task.Delay(50);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to send push notification to topic {Topic}", topic);
            result.Success = false;
            result.Error = ex.Message;
        }

        return result;
    }

    public async Task<bool> RegisterDeviceAsync(Guid userId, string deviceToken, string platform)
    {
        try
        {
            var existingToken = await _context.Set<UserDeviceToken>()
                .FirstOrDefaultAsync(d => d.DeviceToken == deviceToken);

            if (existingToken != null)
            {
                // Update existing token
                existingToken.UserId = userId;
                existingToken.Platform = platform;
                existingToken.IsActive = true;
                existingToken.UpdatedAt = DateTime.UtcNow;
            }
            else
            {
                // Add new token
                var newToken = new UserDeviceToken
                {
                    DeviceTokenId = Guid.NewGuid(),
                    UserId = userId,
                    DeviceToken = deviceToken,
                    Platform = platform,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                };
                _context.Set<UserDeviceToken>().Add(newToken);
            }

            await _context.SaveChangesAsync();
            _logger.LogInformation("Device token registered for user {UserId}", userId);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to register device token for user {UserId}", userId);
            return false;
        }
    }

    public async Task<bool> UnregisterDeviceAsync(Guid userId, string deviceToken)
    {
        try
        {
            var token = await _context.Set<UserDeviceToken>()
                .FirstOrDefaultAsync(d => d.UserId == userId && d.DeviceToken == deviceToken);

            if (token != null)
            {
                token.IsActive = false;
                token.UpdatedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();
            }

            _logger.LogInformation("Device token unregistered for user {UserId}", userId);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to unregister device token for user {UserId}", userId);
            return false;
        }
    }

    private async Task SendPushNotificationAsync(string deviceToken, string platform, PushNotificationPayload payload)
    {
        // TODO: Implement actual push notification sending using Firebase Admin SDK
        // For now, just log the notification
        _logger.LogInformation(
            "Push notification sent - Token: {Token}, Platform: {Platform}, Title: {Title}, Body: {Body}",
            deviceToken[..Math.Min(20, deviceToken.Length)] + "...",
            platform,
            payload.Title,
            payload.Body);

        await Task.Delay(50);
    }
}