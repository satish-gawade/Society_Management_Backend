using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Society_Management.Data;
using Society_Management.Models.Entities;
using Society_Management.Services;
using System.Security.Claims;

namespace Society_Management.Controllers;

/// <summary>
/// Controller for managing push notifications and device tokens
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize]
public class NotificationsController : ControllerBase
{
    private readonly IPushNotificationService _pushNotificationService;
    private readonly SocietyManagementDbContext _context;
    private readonly ILogger<NotificationsController> _logger;

    public NotificationsController(
        IPushNotificationService pushNotificationService,
        SocietyManagementDbContext context,
        ILogger<NotificationsController> logger)
    {
        _pushNotificationService = pushNotificationService;
        _context = context;
        _logger = logger;
    }

    #region Device Registration

    /// <summary>
    /// Register device for push notifications
    /// </summary>
    /// <remarks>
    /// Register a device token (FCM/APNS) to receive push notifications.
    /// Call this after user login or when app starts.
    /// 
    /// Sample request:
    /// 
    ///     POST /api/notifications/devices
    ///     {
    ///         "deviceToken": "fcm-device-token-string",
    ///         "platform": "Android",
    ///         "deviceName": "Samsung Galaxy S21",
    ///         "appVersion": "1.0.0"
    ///     }
    /// </remarks>
    [HttpPost("devices")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> RegisterDevice([FromBody] RegisterDeviceDto dto)
    {
        if (string.IsNullOrEmpty(dto.DeviceToken))
            return BadRequest(new { message = "Device token is required" });

        var userId = GetUserId();
        var result = await _pushNotificationService.RegisterDeviceAsync(userId, dto.DeviceToken, dto.Platform);

        if (!result)
            return BadRequest(new { message = "Failed to register device" });

        // Update device name and app version
        var device = await _context.Set<UserDeviceToken>()
            .FirstOrDefaultAsync(d => d.DeviceToken == dto.DeviceToken);

        if (device != null)
        {
            device.DeviceName = dto.DeviceName;
            device.AppVersion = dto.AppVersion;
            await _context.SaveChangesAsync();
        }

        return Ok(new { message = "Device registered successfully" });
    }

    /// <summary>
    /// Unregister device from push notifications
    /// </summary>
    /// <remarks>
    /// Call this on logout or when user disables notifications.
    /// </remarks>
    [HttpDelete("devices/{deviceToken}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> UnregisterDevice(string deviceToken)
    {
        var userId = GetUserId();
        await _pushNotificationService.UnregisterDeviceAsync(userId, deviceToken);
        return NoContent();
    }

    /// <summary>
    /// Get registered devices for current user
    /// </summary>
    [HttpGet("devices")]
    [ProducesResponseType(typeof(List<DeviceInfoDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRegisteredDevices()
    {
        var userId = GetUserId();
        var devices = await _context.Set<UserDeviceToken>()
            .Where(d => d.UserId == userId && d.IsActive)
            .Select(d => new DeviceInfoDto
            {
                DeviceTokenId = d.DeviceTokenId,
                Platform = d.Platform,
                DeviceName = d.DeviceName,
                AppVersion = d.AppVersion,
                LastNotificationAt = d.LastNotificationAt,
                CreatedAt = d.CreatedAt
            })
            .ToListAsync();

        return Ok(devices);
    }

    #endregion

    #region Notification Preferences

    /// <summary>
    /// Get notification preferences for current user
    /// </summary>
    [HttpGet("preferences")]
    [ProducesResponseType(typeof(List<NotificationPreferenceDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetPreferences()
    {
        var userId = GetUserId();
        var preferencesData = await _context.Set<UserNotificationPreference>()
            .Where(p => p.UserId == userId)
            .ToListAsync();

        var preferences = preferencesData.Select(p => new NotificationPreferenceDto
        {
            PreferenceId = p.PreferenceId,
            Category = p.Category,
            EnableSms = p.EnableSms,
            EnablePush = p.EnablePush,
            EnableWhatsApp = p.EnableWhatsApp,
            EnableEmail = p.EnableEmail,
            QuietHoursStart = p.QuietHoursStart?.ToString(@"hh\:mm"),
            QuietHoursEnd = p.QuietHoursEnd?.ToString(@"hh\:mm")
        }).ToList();

        // Return default preferences if none exist
        if (preferences.Count == 0)
        {
            preferences = GetDefaultPreferences();
        }

        return Ok(preferences);
    }

    /// <summary>
    /// Update notification preferences
    /// </summary>
    /// <remarks>
    /// Update notification preferences for a specific category.
    /// 
    /// Categories: Delivery, Visitor, Billing, Announcement, Complaint, Security, General
    /// 
    /// Sample request:
    /// 
    ///     PUT /api/notifications/preferences
    ///     {
    ///         "category": "Delivery",
    ///         "enableSms": true,
    ///         "enablePush": true,
    ///         "enableWhatsApp": false,
    ///         "enableEmail": false,
    ///         "quietHoursStart": "22:00",
    ///         "quietHoursEnd": "07:00"
    ///     }
    /// </remarks>
    [HttpPut("preferences")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdatePreferences([FromBody] UpdateNotificationPreferenceDto dto)
    {
        var userId = GetUserId();

        var preference = await _context.Set<UserNotificationPreference>()
            .FirstOrDefaultAsync(p => p.UserId == userId && p.Category == dto.Category);

        if (preference == null)
        {
            preference = new UserNotificationPreference
            {
                PreferenceId = Guid.NewGuid(),
                UserId = userId,
                Category = dto.Category,
                CreatedAt = DateTime.UtcNow
            };
            _context.Set<UserNotificationPreference>().Add(preference);
        }

        preference.EnableSms = dto.EnableSms;
        preference.EnablePush = dto.EnablePush;
        preference.EnableWhatsApp = dto.EnableWhatsApp;
        preference.EnableEmail = dto.EnableEmail;
        preference.QuietHoursStart = ParseTimeSpan(dto.QuietHoursStart);
        preference.QuietHoursEnd = ParseTimeSpan(dto.QuietHoursEnd);
        preference.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return Ok(new { message = "Preferences updated successfully" });
    }

    /// <summary>
    /// Update all notification preferences at once
    /// </summary>
    [HttpPut("preferences/bulk")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateAllPreferences([FromBody] List<UpdateNotificationPreferenceDto> preferences)
    {
        var userId = GetUserId();

        foreach (var dto in preferences)
        {
            var preference = await _context.Set<UserNotificationPreference>()
                .FirstOrDefaultAsync(p => p.UserId == userId && p.Category == dto.Category);

            if (preference == null)
            {
                preference = new UserNotificationPreference
                {
                    PreferenceId = Guid.NewGuid(),
                    UserId = userId,
                    Category = dto.Category,
                    CreatedAt = DateTime.UtcNow
                };
                _context.Set<UserNotificationPreference>().Add(preference);
            }

            preference.EnableSms = dto.EnableSms;
            preference.EnablePush = dto.EnablePush;
            preference.EnableWhatsApp = dto.EnableWhatsApp;
            preference.EnableEmail = dto.EnableEmail;
            preference.QuietHoursStart = ParseTimeSpan(dto.QuietHoursStart);
            preference.QuietHoursEnd = ParseTimeSpan(dto.QuietHoursEnd);
            preference.UpdatedAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();

        return Ok(new { message = "All preferences updated successfully" });
    }

    #endregion

    #region Notification History

    /// <summary>
    /// Get notification history for current user
    /// </summary>
    /// <remarks>
    /// Get list of notifications sent to the user.
    /// 
    /// Query Parameters:
    /// - `page`: Page number (default: 1)
    /// - `pageSize`: Items per page (default: 20, max: 100)
    /// - `unreadOnly`: Filter unread notifications only
    /// - `category`: Filter by notification type
    /// </remarks>
    [HttpGet("history")]
    [ProducesResponseType(typeof(NotificationHistoryResultDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetNotificationHistory(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] bool unreadOnly = false,
        [FromQuery] string? category = null)
    {
        var userId = GetUserId();

        var query = _context.Set<NotificationLog>()
            .Where(n => n.UserId == userId);

        if (unreadOnly)
        {
            query = query.Where(n => !n.IsRead);
        }

        if (!string.IsNullOrEmpty(category))
        {
            query = query.Where(n => n.NotificationType == category);
        }

        var totalCount = await query.CountAsync();

        var notifications = await query
            .OrderByDescending(n => n.CreatedAt)
            .Skip((page - 1) * Math.Min(pageSize, 100))
            .Take(Math.Min(pageSize, 100))
            .Select(n => new NotificationHistoryDto
            {
                NotificationId = n.NotificationId,
                NotificationType = n.NotificationType,
                Title = n.Title,
                Body = n.Body,
                ImageUrl = n.ImageUrl,
                DeepLink = n.DeepLink,
                EntityType = n.EntityType,
                EntityId = n.EntityId,
                IsRead = n.IsRead,
                ReadAt = n.ReadAt,
                CreatedAt = n.CreatedAt
            })
            .ToListAsync();

        return Ok(new NotificationHistoryResultDto
        {
            Notifications = notifications,
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize,
            UnreadCount = await _context.Set<NotificationLog>()
                .CountAsync(n => n.UserId == userId && !n.IsRead)
        });
    }

    /// <summary>
    /// Mark notification as read
    /// </summary>
    [HttpPut("history/{notificationId:guid}/read")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> MarkAsRead(Guid notificationId)
    {
        var userId = GetUserId();
        var notification = await _context.Set<NotificationLog>()
            .FirstOrDefaultAsync(n => n.NotificationId == notificationId && n.UserId == userId);

        if (notification != null && !notification.IsRead)
        {
            notification.IsRead = true;
            notification.ReadAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }

        return NoContent();
    }

    /// <summary>
    /// Mark all notifications as read
    /// </summary>
    [HttpPut("history/read-all")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> MarkAllAsRead()
    {
        var userId = GetUserId();
        var unreadNotifications = await _context.Set<NotificationLog>()
            .Where(n => n.UserId == userId && !n.IsRead)
            .ToListAsync();

        foreach (var notification in unreadNotifications)
        {
            notification.IsRead = true;
            notification.ReadAt = DateTime.UtcNow;
        }

        await _context.SaveChangesAsync();

        return Ok(new { message = $"{unreadNotifications.Count} notifications marked as read" });
    }

    /// <summary>
    /// Get unread notification count
    /// </summary>
    [HttpGet("history/unread-count")]
    [ProducesResponseType(typeof(int), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUnreadCount()
    {
        var userId = GetUserId();
        var count = await _context.Set<NotificationLog>()
            .CountAsync(n => n.UserId == userId && !n.IsRead);

        return Ok(new { unreadCount = count });
    }

    #endregion

    #region Reference Data

    /// <summary>
    /// Get notification categories
    /// </summary>
    [HttpGet("categories")]
    [AllowAnonymous]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetCategories()
    {
        var categories = new[]
        {
            new { Code = "Delivery", Name = "Parcel & Delivery", Description = "Package arrival and status updates" },
            new { Code = "Visitor", Name = "Visitor", Description = "Visitor arrival and approval requests" },
            new { Code = "Billing", Name = "Billing & Payments", Description = "Bills, payments, and reminders" },
            new { Code = "Announcement", Name = "Announcements", Description = "Society announcements and notices" },
            new { Code = "Complaint", Name = "Complaints & Helpdesk", Description = "Complaint status updates" },
            new { Code = "Security", Name = "Security Alerts", Description = "Security and emergency alerts" },
            new { Code = "Amenity", Name = "Amenity Booking", Description = "Booking confirmations and reminders" },
            new { Code = "General", Name = "General", Description = "General notifications" }
        };

        return Ok(new { categories });
    }

    #endregion

    #region Helper Methods

    private Guid GetUserId()
    {
        var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? User.FindFirst("sub")?.Value;
        return Guid.TryParse(userIdClaim, out var userId) ? userId : Guid.Empty;
    }

    private static TimeSpan? ParseTimeSpan(string? time)
    {
        if (string.IsNullOrEmpty(time))
            return null;
        return TimeSpan.TryParse(time, out var result) ? result : null;
    }

    private static List<NotificationPreferenceDto> GetDefaultPreferences()
    {
        var categories = new[] { "Delivery", "Visitor", "Billing", "Announcement", "Complaint", "Security", "Amenity", "General" };
        return categories.Select(c => new NotificationPreferenceDto
        {
            Category = c,
            EnableSms = c != "General",
            EnablePush = true,
            EnableWhatsApp = false,
            EnableEmail = c == "Billing" || c == "Announcement"
        }).ToList();
    }

    #endregion
}

#region DTOs

public class RegisterDeviceDto
{
    public string DeviceToken { get; set; } = string.Empty;
    public string Platform { get; set; } = "Android"; // Android, iOS, Web
    public string? DeviceName { get; set; }
    public string? AppVersion { get; set; }
}

public class DeviceInfoDto
{
    public Guid DeviceTokenId { get; set; }
    public string Platform { get; set; } = string.Empty;
    public string? DeviceName { get; set; }
    public string? AppVersion { get; set; }
    public DateTime? LastNotificationAt { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class NotificationPreferenceDto
{
    public Guid? PreferenceId { get; set; }
    public string Category { get; set; } = string.Empty;
    public bool EnableSms { get; set; }
    public bool EnablePush { get; set; }
    public bool EnableWhatsApp { get; set; }
    public bool EnableEmail { get; set; }
    public string? QuietHoursStart { get; set; }
    public string? QuietHoursEnd { get; set; }
}

public class UpdateNotificationPreferenceDto
{
    public string Category { get; set; } = string.Empty;
    public bool EnableSms { get; set; } = true;
    public bool EnablePush { get; set; } = true;
    public bool EnableWhatsApp { get; set; } = false;
    public bool EnableEmail { get; set; } = true;
    public string? QuietHoursStart { get; set; }
    public string? QuietHoursEnd { get; set; }
}

public class NotificationHistoryDto
{
    public Guid NotificationId { get; set; }
    public string NotificationType { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Body { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
    public string? DeepLink { get; set; }
    public string? EntityType { get; set; }
    public Guid? EntityId { get; set; }
    public bool IsRead { get; set; }
    public DateTime? ReadAt { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class NotificationHistoryResultDto
{
    public List<NotificationHistoryDto> Notifications { get; set; } = [];
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int UnreadCount { get; set; }
}

#endregion
