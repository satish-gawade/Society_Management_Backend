using Microsoft.EntityFrameworkCore;
using Society_Management.Data;
using Society_Management.Models.DTOs.Billing;
using Society_Management.Models.Entities;

namespace Society_Management.Services;

public interface IBillNotificationService
{
    Task ProcessBillGenerationEventAsync(BillGenerationEventDto eventDto);
    Task SendBillGeneratedNotificationsAsync(List<Guid> billIds);
    Task SendDueReminderNotificationsAsync(Guid? societyId = null);
    Task SendOverdueNotificationsAsync(Guid? societyId = null);
    Task<List<BillNotificationDto>> GetPendingNotificationsAsync(int batchSize = 50);
    Task ProcessPendingNotificationsAsync();
}

public class BillNotificationService : IBillNotificationService
{
    private readonly SocietyManagementDbContext _context;
    private readonly ILogger<BillNotificationService> _logger;
    private readonly IEmailService _emailService;
    private readonly ISmsService _smsService;

    public BillNotificationService(
        SocietyManagementDbContext context,
        ILogger<BillNotificationService> logger,
        IEmailService emailService,
        ISmsService smsService)
    {
        _context = context;
        _logger = logger;
        _emailService = emailService;
        _smsService = smsService;
    }

    public async Task ProcessBillGenerationEventAsync(BillGenerationEventDto eventDto)
    {
        try
        {
            switch (eventDto.EventType)
            {
                case "BillsGenerated":
                    await SendBillGeneratedNotificationsAsync(eventDto.BillIds);
                    break;
                case "BillGenerationFailed":
                    await NotifyAdminsOfGenerationFailureAsync(eventDto);
                    break;
                default:
                    _logger.LogWarning("Unknown bill generation event type: {EventType}", eventDto.EventType);
                    break;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing bill generation event: {EventType}", eventDto.EventType);
        }
    }

    public async Task SendBillGeneratedNotificationsAsync(List<Guid> billIds)
    {
        try
        {
            var bills = await _context.Bills
                .Include(b => b.Unit)
                    .ThenInclude(u => u.PrimaryOwner)
                .Include(b => b.MaintenanceSetting)
                .Include(b => b.Society)
                .Where(b => billIds.Contains(b.BillId))
                .ToListAsync();

            foreach (var bill in bills)
            {
                if (bill.Unit?.PrimaryOwner != null)
                {
                    var notification = new BillNotificationDto
                    {
                        NotificationId = Guid.NewGuid(),
                        NotificationType = "BillGenerated",
                        SocietyId = bill.SocietyId,
                        UnitId = bill.UnitId,
                        BillId = bill.BillId,
                        RecipientEmail = bill.Unit.PrimaryOwner.Email ?? string.Empty,
                        RecipientPhone = bill.Unit.PrimaryOwner.Mobile ?? string.Empty,
                        Subject = $"New Maintenance Bill Generated - {bill.BillNumber}",
                        Message = GenerateBillNotificationMessage(bill),
                        TemplateData = new Dictionary<string, object>
                        {
                            ["BillNumber"] = bill.BillNumber ?? "N/A",
                            ["Amount"] = bill.TotalAmount,
                            ["DueDate"] = bill.DueDate.ToString("dd MMM yyyy"),
                            ["UnitNumber"] = bill.Unit.UnitNumber,
                            ["OwnerName"] = bill.Unit.PrimaryOwner.FullName ?? "Resident",
                            ["SocietyName"] = bill.Society?.Name ?? "Society"
                        },
                        ScheduledAt = DateTime.UtcNow
                    };

                    await QueueNotificationAsync(notification);
                }
            }

            _logger.LogInformation("Queued notifications for {Count} bill generation events", bills.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending bill generated notifications");
        }
    }

    public async Task SendDueReminderNotificationsAsync(Guid? societyId = null)
    {
        try
        {
            var reminderDate = DateTime.UtcNow.Date.AddDays(3); // 3 days before due date
            
            var query = _context.Bills
                .Include(b => b.Unit)
                    .ThenInclude(u => u.PrimaryOwner)
                .Include(b => b.MaintenanceSetting)
                .Include(b => b.Society)
                .Where(b => b.Status == "Pending" && b.DueDate.Date == reminderDate);

            if (societyId.HasValue)
            {
                query = query.Where(b => b.SocietyId == societyId.Value);
            }

            var bills = await query.ToListAsync();

            foreach (var bill in bills)
            {
                if (bill.Unit?.PrimaryOwner != null)
                {
                    var notification = new BillNotificationDto
                    {
                        NotificationId = Guid.NewGuid(),
                        NotificationType = "DueReminder",
                        SocietyId = bill.SocietyId,
                        UnitId = bill.UnitId,
                        BillId = bill.BillId,
                        RecipientEmail = bill.Unit.PrimaryOwner.Email ?? string.Empty,
                        RecipientPhone = bill.Unit.PrimaryOwner.Mobile ?? string.Empty,
                        Subject = $"Payment Reminder - Bill Due in 3 Days",
                        Message = GenerateReminderNotificationMessage(bill),
                        TemplateData = new Dictionary<string, object>
                        {
                            ["BillNumber"] = bill.BillNumber ?? "N/A",
                            ["Amount"] = bill.TotalAmount,
                            ["DueDate"] = bill.DueDate.ToString("dd MMM yyyy"),
                            ["UnitNumber"] = bill.Unit.UnitNumber,
                            ["OwnerName"] = bill.Unit.PrimaryOwner.FullName ?? "Resident",
                            ["SocietyName"] = bill.Society?.Name ?? "Society"
                        },
                        ScheduledAt = DateTime.UtcNow
                    };

                    await QueueNotificationAsync(notification);
                }
            }

            _logger.LogInformation("Queued {Count} due reminder notifications", bills.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending due reminder notifications");
        }
    }

    public async Task SendOverdueNotificationsAsync(Guid? societyId = null)
    {
        try
        {
            var today = DateTime.UtcNow.Date;
            
            var query = _context.Bills
                .Include(b => b.Unit)
                    .ThenInclude(u => u.PrimaryOwner)
                .Include(b => b.MaintenanceSetting)
                .Include(b => b.Society)
                .Where(b => b.Status == "Pending" && b.DueDate < today);

            if (societyId.HasValue)
            {
                query = query.Where(b => b.SocietyId == societyId.Value);
            }

            var bills = await query.ToListAsync();

            foreach (var bill in bills)
            {
                if (bill.Unit?.PrimaryOwner != null)
                {
                    var daysOverdue = (today - bill.DueDate).Days;
                    
                    var notification = new BillNotificationDto
                    {
                        NotificationId = Guid.NewGuid(),
                        NotificationType = "OverdueNotice",
                        SocietyId = bill.SocietyId,
                        UnitId = bill.UnitId,
                        BillId = bill.BillId,
                        RecipientEmail = bill.Unit.PrimaryOwner.Email ?? string.Empty,
                        RecipientPhone = bill.Unit.PrimaryOwner.Mobile ?? string.Empty,
                        Subject = $"Overdue Payment Notice - {daysOverdue} Days Overdue",
                        Message = GenerateOverdueNotificationMessage(bill, daysOverdue),
                        TemplateData = new Dictionary<string, object>
                        {
                            ["BillNumber"] = bill.BillNumber ?? "N/A",
                            ["Amount"] = bill.TotalAmount,
                            ["DueDate"] = bill.DueDate.ToString("dd MMM yyyy"),
                            ["DaysOverdue"] = daysOverdue,
                            ["UnitNumber"] = bill.Unit.UnitNumber,
                            ["OwnerName"] = bill.Unit.PrimaryOwner.FullName ?? "Resident",
                            ["SocietyName"] = bill.Society?.Name ?? "Society"
                        },
                        ScheduledAt = DateTime.UtcNow
                    };

                    await QueueNotificationAsync(notification);
                }
            }

            _logger.LogInformation("Queued {Count} overdue notifications", bills.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending overdue notifications");
        }
    }

    public async Task<List<BillNotificationDto>> GetPendingNotificationsAsync(int batchSize = 50)
    {
        // For now, return empty list. In production, this would query a notifications table
        return new List<BillNotificationDto>();
    }

    public async Task ProcessPendingNotificationsAsync()
    {
        try
        {
            var pendingNotifications = await GetPendingNotificationsAsync();
            
            foreach (var notification in pendingNotifications)
            {
                try
                {
                    // Send email notification
                    if (!string.IsNullOrEmpty(notification.RecipientEmail))
                    {
                        await _emailService.SendEmailAsync(
                            notification.RecipientEmail,
                            notification.Subject,
                            notification.Message);
                    }

                    // Send SMS notification for urgent notifications
                    if (!string.IsNullOrEmpty(notification.RecipientPhone) && 
                        (notification.NotificationType == "OverdueNotice" || notification.NotificationType == "DueReminder"))
                    {
                        var smsMessage = GenerateSmsMessage(notification);
                        await _smsService.SendSmsAsync(notification.RecipientPhone, smsMessage);
                    }

                    notification.IsSent = true;
                    notification.SentAt = DateTime.UtcNow;
                }
                catch (Exception ex)
                {
                    notification.ErrorMessage = ex.Message;
                    _logger.LogError(ex, "Error sending notification: {NotificationId}", notification.NotificationId);
                }
            }

            if (pendingNotifications.Any())
            {
                _logger.LogInformation("Processed {Count} pending notifications", pendingNotifications.Count);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing pending notifications");
        }
    }

    private async Task QueueNotificationAsync(BillNotificationDto notification)
    {
        // In production, this would save to a notifications table
        // For now, we'll just process it immediately
        try
        {
            if (!string.IsNullOrEmpty(notification.RecipientEmail))
            {
                await _emailService.SendEmailAsync(
                    notification.RecipientEmail,
                    notification.Subject,
                    notification.Message);
            }

            _logger.LogInformation("Sent notification: {NotificationType} to {Email}", 
                notification.NotificationType, notification.RecipientEmail);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error queueing notification");
        }
    }

    private async Task NotifyAdminsOfGenerationFailureAsync(BillGenerationEventDto eventDto)
    {
        try
        {
            var admins = await _context.Users
                .Include(u => u.UserRoles)
                    .ThenInclude(ur => ur.Role)
                .Where(u => u.SocietyId == eventDto.SocietyId &&
                           u.UserRoles.Any(ur => ur.Role.Name == "SocietyAdmin" || ur.Role.Name == "SuperAdmin"))
                .ToListAsync();

            foreach (var admin in admins)
            {
                var notification = new BillNotificationDto
                {
                    NotificationId = Guid.NewGuid(),
                    NotificationType = "SystemAlert",
                    SocietyId = eventDto.SocietyId,
                    RecipientEmail = admin.Email ?? string.Empty,
                    Subject = "Bill Generation Failed - Action Required",
                    Message = $"Bill generation failed for maintenance setting. Error: {eventDto.ErrorMessage}",
                    ScheduledAt = DateTime.UtcNow
                };

                await QueueNotificationAsync(notification);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error notifying admins of generation failure");
        }
    }

    private static string GenerateBillNotificationMessage(Bill bill)
    {
        return $@"
Dear {bill.Unit?.PrimaryOwner?.FullName ?? "Resident"},

A new maintenance bill has been generated for your unit {bill.Unit?.UnitNumber}.

Bill Details:
- Bill Number: {bill.BillNumber}
- Amount: ₹{bill.TotalAmount:N2}
- Due Date: {bill.DueDate:dd MMM yyyy}
- Description: {bill.Description}

Please make the payment before the due date to avoid late fees.

Thank you,
{bill.Society?.Name ?? "Society Management"}
        ";
    }

    private static string GenerateReminderNotificationMessage(Bill bill)
    {
        return $@"
Dear {bill.Unit?.PrimaryOwner?.FullName ?? "Resident"},

This is a friendly reminder that your maintenance bill is due in 3 days.

Bill Details:
- Bill Number: {bill.BillNumber}
- Amount: ₹{bill.TotalAmount:N2}
- Due Date: {bill.DueDate:dd MMM yyyy}

Please make the payment before the due date to avoid late fees.

Thank you,
{bill.Society?.Name ?? "Society Management"}
        ";
    }

    private static string GenerateOverdueNotificationMessage(Bill bill, int daysOverdue)
    {
        return $@"
Dear {bill.Unit?.PrimaryOwner?.FullName ?? "Resident"},

Your maintenance bill payment is overdue by {daysOverdue} day(s).

Bill Details:
- Bill Number: {bill.BillNumber}
- Amount: ₹{bill.TotalAmount:N2}
- Due Date: {bill.DueDate:dd MMM yyyy}

Please make the payment immediately to avoid further penalties.

Thank you,
{bill.Society?.Name ?? "Society Management"}
        ";
    }

    private static string GenerateSmsMessage(BillNotificationDto notification)
    {
        return notification.NotificationType switch
        {
            "DueReminder" => $"Maintenance bill due in 3 days. Amount: ₹{notification.TemplateData.GetValueOrDefault("Amount", 0)}. Pay now to avoid late fees.",
            "OverdueNotice" => $"Payment overdue! Bill: {notification.TemplateData.GetValueOrDefault("BillNumber", "N/A")}. Pay immediately to avoid penalties.",
            _ => notification.Subject
        };
    }
}

// Placeholder interfaces for email and SMS services
public interface IEmailService
{
    Task SendEmailAsync(string to, string subject, string body);
}

public interface ISmsService
{
    Task SendSmsAsync(string phoneNumber, string message);
}