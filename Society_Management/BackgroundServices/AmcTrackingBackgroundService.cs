using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Society_Management.Data;
using Society_Management.Models.Configuration;
using Society_Management.Models.Entities;
using Society_Management.Services;
using System.Text.Json;

namespace Society_Management.BackgroundServices;

/// <summary>
/// Configuration settings for AMC tracking
/// </summary>
public class AmcTrackingSettings
{
    public bool Enabled { get; set; } = true;
    public int CheckIntervalHours { get; set; } = 24; // Run daily
    public int[] ReminderDaysBeforeExpiry { get; set; } = [90, 60, 30, 14, 7, 3, 1]; // Multiple reminder stages
    public int ContractExpiryWarningDays { get; set; } = 90;
    public int DocumentExpiryWarningDays { get; set; } = 60;
    public bool SendSmsReminders { get; set; } = true;
    public bool SendEmailReminders { get; set; } = true;
    public bool SendPushReminders { get; set; } = true;
    public bool AutoCreateRenewalReminders { get; set; } = true;
    public bool NotifyAdminsOnExpiry { get; set; } = true;
    public string CheckTimeUtc { get; set; } = "06:00"; // Time to run daily check
}

/// <summary>
/// Background service for AMC tracking - monitors contract expiry and sends reminders
/// </summary>
public class AmcTrackingBackgroundService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<AmcTrackingBackgroundService> _logger;
    private readonly AmcTrackingSettings _settings;

    public AmcTrackingBackgroundService(
        IServiceProvider serviceProvider,
        IOptions<AmcTrackingSettings> settings,
        ILogger<AmcTrackingBackgroundService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
        _settings = settings.Value;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_settings.Enabled)
        {
            _logger.LogInformation("AMC Tracking background service is disabled");
            return;
        }

        _logger.LogInformation("AMC Tracking background service started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // Calculate delay until next check time
                var delay = CalculateDelayUntilNextRun();
                _logger.LogInformation("AMC Tracking: Next run scheduled in {Delay}", delay);

                await Task.Delay(delay, stoppingToken);

                if (!stoppingToken.IsCancellationRequested)
                {
                    await ProcessAmcTrackingAsync(stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // Graceful shutdown
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in AMC Tracking background service");
                // Wait before retrying
                await Task.Delay(TimeSpan.FromMinutes(30), stoppingToken);
            }
        }

        _logger.LogInformation("AMC Tracking background service stopped");
    }

    private TimeSpan CalculateDelayUntilNextRun()
    {
        var now = DateTime.UtcNow;
        
        if (TimeSpan.TryParse(_settings.CheckTimeUtc, out var targetTime))
        {
            var targetDateTime = now.Date.Add(targetTime);
            
            // If target time has passed today, schedule for tomorrow
            if (targetDateTime <= now)
            {
                targetDateTime = targetDateTime.AddDays(1);
            }
            
            return targetDateTime - now;
        }

        // Fallback to interval-based scheduling
        return TimeSpan.FromHours(_settings.CheckIntervalHours);
    }

    private async Task ProcessAmcTrackingAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Starting AMC tracking process at {Time}", DateTime.UtcNow);

        using var scope = _serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<SocietyManagementDbContext>();
        var smsService = scope.ServiceProvider.GetRequiredService<ISmsService>();
        var pushService = scope.ServiceProvider.GetRequiredService<IPushNotificationService>();

        var societies = await context.Societies
            .Where(s => s.IsActive)
            .Select(s => s.SocietyId)
            .ToListAsync(stoppingToken);

        foreach (var societyId in societies)
        {
            if (stoppingToken.IsCancellationRequested) break;

            try
            {
                await ProcessSocietyAmcAsync(context, societyId, smsService, pushService, stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing AMC tracking for society {SocietyId}", societyId);
            }
        }

        _logger.LogInformation("AMC tracking process completed at {Time}", DateTime.UtcNow);
    }

    private async Task ProcessSocietyAmcAsync(
        SocietyManagementDbContext context,
        Guid societyId,
        ISmsService smsService,
        IPushNotificationService pushService,
        CancellationToken stoppingToken)
    {
        var today = DateTime.Today;

        // Process contract expiry reminders
        await ProcessContractRemindersAsync(context, societyId, today, smsService, pushService, stoppingToken);

        // Process document expiry reminders
        await ProcessDocumentRemindersAsync(context, societyId, today, smsService, pushService, stoppingToken);

        // Process expired contracts
        await ProcessExpiredContractsAsync(context, societyId, today, stoppingToken);

        // Create auto-renewal reminders if enabled
        if (_settings.AutoCreateRenewalReminders)
        {
            await CreatePendingRemindersAsync(context, societyId, today, stoppingToken);
        }

        await context.SaveChangesAsync(stoppingToken);
    }

    private async Task ProcessContractRemindersAsync(
        SocietyManagementDbContext context,
        Guid societyId,
        DateTime today,
        ISmsService smsService,
        IPushNotificationService pushService,
        CancellationToken stoppingToken)
    {
        // Get contracts expiring within warning period
        var expiryThreshold = today.AddDays(_settings.ContractExpiryWarningDays);

        var expiringContracts = await context.Set<VendorContract>()
            .Include(c => c.Vendor)
            .Where(c => c.SocietyId == societyId &&
                       c.Status == "Active" &&
                       c.EndDate <= expiryThreshold &&
                       c.EndDate >= today)
            .ToListAsync(stoppingToken);

        foreach (var contract in expiringContracts)
        {
            var daysUntilExpiry = (contract.EndDate - today).Days;

            // Check if we should send a reminder today based on reminder stages
            if (_settings.ReminderDaysBeforeExpiry.Contains(daysUntilExpiry))
            {
                // Check if reminder already sent for this stage
                var reminderAlreadySent = await context.Set<VendorRenewalReminder>()
                    .AnyAsync(r => r.ContractId == contract.ContractId &&
                                  r.DaysBefore == daysUntilExpiry &&
                                  r.IsSent, stoppingToken);

                if (!reminderAlreadySent)
                {
                    await SendContractExpiryReminderAsync(
                        context, contract, daysUntilExpiry, smsService, pushService, stoppingToken);
                }
            }
        }
    }

    private async Task SendContractExpiryReminderAsync(
        SocietyManagementDbContext context,
        VendorContract contract,
        int daysUntilExpiry,
        ISmsService smsService,
        IPushNotificationService pushService,
        CancellationToken stoppingToken)
    {
        var vendor = contract.Vendor;
        if (vendor == null) return;

        var channels = new List<string>();
        var urgencyLevel = daysUntilExpiry switch
        {
            <= 3 => "Critical",
            <= 7 => "High",
            <= 30 => "Medium",
            _ => "Low"
        };

        var subject = $"🔔 Contract Expiry Alert: {contract.ContractTitle}";
        var message = BuildContractExpiryMessage(contract, vendor, daysUntilExpiry, urgencyLevel);

        // Send SMS
        if (_settings.SendSmsReminders && vendor.EnableSmsNotifications && !string.IsNullOrEmpty(vendor.PrimaryPhone))
        {
            try
            {
                var smsMessage = $"AMC Alert: {contract.ContractTitle} expires in {daysUntilExpiry} days ({contract.EndDate:dd-MMM-yyyy}). Value: ₹{contract.ContractValue:N0}. Please initiate renewal.";
                await smsService.SendSmsAsync(vendor.PrimaryPhone, smsMessage);
                channels.Add("SMS");
                _logger.LogInformation("Contract expiry SMS sent to vendor {VendorName} for contract {ContractTitle}",
                    vendor.Name, contract.ContractTitle);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to send contract expiry SMS");
            }
        }

        // Send Push Notification to admins
        if (_settings.SendPushReminders && _settings.NotifyAdminsOnExpiry)
        {
            try
            {
                var admins = await context.Users
                    .Where(u => u.SocietyId == contract.SocietyId &&
                               u.UserRoles.Any(ur => ur.Role.Name == "Admin" || ur.Role.Name == "Manager"))
                    .ToListAsync(stoppingToken);

                foreach (var admin in admins)
                {
                    var payload = new PushNotificationPayload
                    {
                        Title = subject,
                        Body = $"Contract '{contract.ContractTitle}' with {vendor.Name} expires in {daysUntilExpiry} days",
                        DeepLink = $"/vendors/{vendor.VendorId}/contracts/{contract.ContractId}",
                        NotificationType = "ContractExpiry",
                        ChannelId = "amc_notifications",
                        Priority = urgencyLevel == "Critical" || urgencyLevel == "High"
                            ? PushNotificationPriority.High
                            : PushNotificationPriority.Normal,
                        Data = new Dictionary<string, string>
                        {
                            ["contractId"] = contract.ContractId.ToString(),
                            ["vendorId"] = vendor.VendorId.ToString(),
                            ["daysUntilExpiry"] = daysUntilExpiry.ToString(),
                            ["urgencyLevel"] = urgencyLevel
                        }
                    };

                    await pushService.SendToUserAsync(admin.UserId, payload);
                }
                channels.Add("Push");
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to send contract expiry push notification");
            }
        }

        // Create or update reminder record
        var reminder = await context.Set<VendorRenewalReminder>()
            .FirstOrDefaultAsync(r => r.ContractId == contract.ContractId &&
                                     r.DaysBefore == daysUntilExpiry, stoppingToken);

        if (reminder == null)
        {
            reminder = new VendorRenewalReminder
            {
                ReminderId = Guid.NewGuid(),
                VendorId = vendor.VendorId,
                SocietyId = contract.SocietyId,
                ContractId = contract.ContractId,
                ReminderType = "ContractExpiry",
                ItemName = contract.ContractTitle,
                ExpiryDate = contract.EndDate,
                ReminderDate = DateTime.Today,
                DaysBefore = daysUntilExpiry,
                IsSent = true,
                SentAt = DateTime.UtcNow,
                SentChannels = string.Join(",", channels),
                Status = "Sent",
                CreatedAt = DateTime.UtcNow
            };
            context.Set<VendorRenewalReminder>().Add(reminder);
        }
        else
        {
            reminder.IsSent = true;
            reminder.SentAt = DateTime.UtcNow;
            reminder.SentChannels = string.Join(",", channels);
            reminder.Status = "Sent";
        }

        // Update contract reminder status
        contract.RenewalReminderSent = true;
        contract.RenewalReminderSentAt = DateTime.UtcNow;

        // Create notification log
        var notificationLog = new NotificationLog
        {
            NotificationId = Guid.NewGuid(),
            SocietyId = contract.SocietyId,
            NotificationType = "ContractExpiryReminder",
            EntityType = "VendorContract",
            EntityId = contract.ContractId,
            Title = subject,
            Body = message,
            DeepLink = $"/vendors/{vendor.VendorId}/contracts/{contract.ContractId}",
            DataJson = JsonSerializer.Serialize(new
            {
                contractId = contract.ContractId,
                vendorId = vendor.VendorId,
                vendorName = vendor.Name,
                contractTitle = contract.ContractTitle,
                expiryDate = contract.EndDate,
                daysUntilExpiry,
                urgencyLevel,
                contractValue = contract.ContractValue
            }),
            Priority = urgencyLevel,
            Channels = string.Join(",", channels),
            SmsSent = channels.Contains("SMS"),
            PushSent = channels.Contains("Push"),
            CreatedAt = DateTime.UtcNow
        };

        if (channels.Contains("SMS")) notificationLog.SmsSentAt = DateTime.UtcNow;
        if (channels.Contains("Push")) notificationLog.PushSentAt = DateTime.UtcNow;

        context.Set<NotificationLog>().Add(notificationLog);

        _logger.LogInformation(
            "Contract expiry reminder sent: {ContractTitle} expires in {Days} days, urgency: {Urgency}",
            contract.ContractTitle, daysUntilExpiry, urgencyLevel);
    }

    private static string BuildContractExpiryMessage(
        VendorContract contract, Vendor vendor, int daysUntilExpiry, string urgencyLevel)
    {
        var urgencyEmoji = urgencyLevel switch
        {
            "Critical" => "🚨",
            "High" => "⚠️",
            "Medium" => "📢",
            _ => "ℹ️"
        };

        return $@"{urgencyEmoji} Contract Expiry Reminder

Contract: {contract.ContractTitle}
Vendor: {vendor.Name}
Expiry Date: {contract.EndDate:dd-MMM-yyyy}
Days Remaining: {daysUntilExpiry}
Contract Value: ₹{contract.ContractValue:N0}
Auto Renew: {(contract.AutoRenew ? "Yes" : "No")}

Please review and initiate renewal process if required.";
    }

    private async Task ProcessDocumentRemindersAsync(
        SocietyManagementDbContext context,
        Guid societyId,
        DateTime today,
        ISmsService smsService,
        IPushNotificationService pushService,
        CancellationToken stoppingToken)
    {
        var expiryThreshold = today.AddDays(_settings.DocumentExpiryWarningDays);

        var expiringDocuments = await context.Set<VendorDocument>()
            .Include(d => d.Vendor)
            .Where(d => d.Vendor!.SocietyId == societyId &&
                       d.HasExpiry &&
                       d.ExpiryDate <= expiryThreshold &&
                       d.ExpiryDate >= today &&
                       !d.IsDeleted)
            .ToListAsync(stoppingToken);

        foreach (var document in expiringDocuments)
        {
            var daysUntilExpiry = (document.ExpiryDate!.Value - today).Days;

            // Check if we should send a reminder today
            if (_settings.ReminderDaysBeforeExpiry.Contains(daysUntilExpiry))
            {
                var reminderAlreadySent = await context.Set<VendorRenewalReminder>()
                    .AnyAsync(r => r.DocumentId == document.DocumentId &&
                                  r.DaysBefore == daysUntilExpiry &&
                                  r.IsSent, stoppingToken);

                if (!reminderAlreadySent)
                {
                    await SendDocumentExpiryReminderAsync(
                        context, document, daysUntilExpiry, smsService, pushService, stoppingToken);
                }
            }
        }
    }

    private async Task SendDocumentExpiryReminderAsync(
        SocietyManagementDbContext context,
        VendorDocument document,
        int daysUntilExpiry,
        ISmsService smsService,
        IPushNotificationService pushService,
        CancellationToken stoppingToken)
    {
        var vendor = document.Vendor;
        if (vendor == null) return;

        var channels = new List<string>();
        var documentTypeLabel = document.DocumentType switch
        {
            "License" => "Trade License",
            "Insurance" => "Insurance Policy",
            "Certificate" => "Certificate",
            _ => document.DocumentType
        };

        // Send SMS
        if (_settings.SendSmsReminders && vendor.EnableSmsNotifications && !string.IsNullOrEmpty(vendor.PrimaryPhone))
        {
            try
            {
                var smsMessage = $"Document Expiry Alert: {document.DocumentName} ({documentTypeLabel}) expires in {daysUntilExpiry} days. Please renew before {document.ExpiryDate:dd-MMM-yyyy}.";
                await smsService.SendSmsAsync(vendor.PrimaryPhone, smsMessage);
                channels.Add("SMS");
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to send document expiry SMS");
            }
        }

        // Create reminder record
        var reminder = new VendorRenewalReminder
        {
            ReminderId = Guid.NewGuid(),
            VendorId = vendor.VendorId,
            SocietyId = vendor.SocietyId,
            DocumentId = document.DocumentId,
            ReminderType = document.DocumentType switch
            {
                "License" => "LicenseExpiry",
                "Insurance" => "InsuranceExpiry",
                _ => "DocumentExpiry"
            },
            ItemName = document.DocumentName,
            ExpiryDate = document.ExpiryDate!.Value,
            ReminderDate = DateTime.Today,
            DaysBefore = daysUntilExpiry,
            IsSent = true,
            SentAt = DateTime.UtcNow,
            SentChannels = string.Join(",", channels),
            Status = "Sent",
            CreatedAt = DateTime.UtcNow
        };

        context.Set<VendorRenewalReminder>().Add(reminder);
        document.ExpiryReminderSent = true;

        _logger.LogInformation(
            "Document expiry reminder sent: {DocumentName} expires in {Days} days",
            document.DocumentName, daysUntilExpiry);
    }

    private async Task ProcessExpiredContractsAsync(
        SocietyManagementDbContext context,
        Guid societyId,
        DateTime today,
        CancellationToken stoppingToken)
    {
        // Find contracts that have expired but not marked as expired
        var expiredContracts = await context.Set<VendorContract>()
            .Include(c => c.Vendor)
            .Where(c => c.SocietyId == societyId &&
                       c.Status == "Active" &&
                       c.EndDate < today)
            .ToListAsync(stoppingToken);

        foreach (var contract in expiredContracts)
        {
            // Handle auto-renewal
            if (contract.AutoRenew)
            {
                // Create renewal notification for admin review
                var notification = new NotificationLog
                {
                    NotificationId = Guid.NewGuid(),
                    SocietyId = societyId,
                    NotificationType = "ContractAutoRenewalPending",
                    EntityType = "VendorContract",
                    EntityId = contract.ContractId,
                    Title = $"📋 Auto-Renewal Required: {contract.ContractTitle}",
                    Body = $"Contract with {contract.Vendor?.Name} has expired and is marked for auto-renewal. Please review and confirm.",
                    DeepLink = $"/vendors/{contract.VendorId}/contracts/{contract.ContractId}",
                    Priority = "High",
                    CreatedAt = DateTime.UtcNow
                };
                context.Set<NotificationLog>().Add(notification);

                _logger.LogInformation(
                    "Auto-renewal pending for contract {ContractTitle}",
                    contract.ContractTitle);
            }
            else
            {
                // Mark contract as expired
                contract.Status = "Expired";
                contract.UpdatedAt = DateTime.UtcNow;

                // Clear vendor's active contract if this was it
                if (contract.Vendor != null && contract.Vendor.ActiveContractId == contract.ContractId)
                {
                    contract.Vendor.ActiveContractId = null;
                    contract.Vendor.ContractStartDate = null;
                    contract.Vendor.ContractEndDate = null;
                    contract.Vendor.ContractValue = null;
                }

                _logger.LogInformation(
                    "Contract {ContractTitle} marked as expired",
                    contract.ContractTitle);
            }
        }
    }

    private async Task CreatePendingRemindersAsync(
        SocietyManagementDbContext context,
        Guid societyId,
        DateTime today,
        CancellationToken stoppingToken)
    {
        // Get vendors with their reminder preferences
        var vendors = await context.Set<Vendor>()
            .Where(v => v.SocietyId == societyId &&
                       v.Status == "Active" &&
                       !v.IsDeleted &&
                       v.ContractEndDate.HasValue)
            .ToListAsync(stoppingToken);

        foreach (var vendor in vendors)
        {
            if (!vendor.ContractEndDate.HasValue || !vendor.ActiveContractId.HasValue)
                continue;

            var daysUntilExpiry = (vendor.ContractEndDate.Value - today).Days;

            // Check if we need to create a reminder for this vendor
            foreach (var reminderDay in _settings.ReminderDaysBeforeExpiry)
            {
                if (daysUntilExpiry == reminderDay + 1) // Create reminder one day before it should be sent
                {
                    var existingReminder = await context.Set<VendorRenewalReminder>()
                        .AnyAsync(r => r.VendorId == vendor.VendorId &&
                                      r.ContractId == vendor.ActiveContractId &&
                                      r.DaysBefore == reminderDay, stoppingToken);

                    if (!existingReminder)
                    {
                        var contract = await context.Set<VendorContract>()
                            .FirstOrDefaultAsync(c => c.ContractId == vendor.ActiveContractId, stoppingToken);

                        if (contract != null)
                        {
                            var reminder = new VendorRenewalReminder
                            {
                                ReminderId = Guid.NewGuid(),
                                VendorId = vendor.VendorId,
                                SocietyId = societyId,
                                ContractId = contract.ContractId,
                                ReminderType = "ContractExpiry",
                                ItemName = contract.ContractTitle,
                                ExpiryDate = contract.EndDate,
                                ReminderDate = today.AddDays(1),
                                DaysBefore = reminderDay,
                                Status = "Pending",
                                CreatedAt = DateTime.UtcNow
                            };

                            context.Set<VendorRenewalReminder>().Add(reminder);
                        }
                    }
                }
            }
        }
    }
}

/// <summary>
/// Background service for compliance monitoring
/// </summary>
public class ComplianceMonitoringBackgroundService : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<ComplianceMonitoringBackgroundService> _logger;
    private readonly AmcTrackingSettings _settings;

    public ComplianceMonitoringBackgroundService(
        IServiceProvider serviceProvider,
        IOptions<AmcTrackingSettings> settings,
        ILogger<ComplianceMonitoringBackgroundService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
        _settings = settings.Value;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_settings.Enabled)
        {
            _logger.LogInformation("Compliance monitoring service is disabled");
            return;
        }

        // Run weekly compliance check
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                // Wait until Sunday 2 AM UTC
                var delay = CalculateDelayUntilSunday();
                await Task.Delay(delay, stoppingToken);

                if (!stoppingToken.IsCancellationRequested)
                {
                    await GenerateComplianceReportsAsync(stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in compliance monitoring service");
                await Task.Delay(TimeSpan.FromHours(1), stoppingToken);
            }
        }
    }

    private static TimeSpan CalculateDelayUntilSunday()
    {
        var now = DateTime.UtcNow;
        var daysUntilSunday = ((int)DayOfWeek.Sunday - (int)now.DayOfWeek + 7) % 7;
        if (daysUntilSunday == 0 && now.Hour >= 2)
        {
            daysUntilSunday = 7;
        }
        var nextSunday = now.Date.AddDays(daysUntilSunday).AddHours(2);
        return nextSunday - now;
    }

    private async Task GenerateComplianceReportsAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("Generating weekly compliance reports");

        using var scope = _serviceProvider.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<SocietyManagementDbContext>();

        var societies = await context.Societies
            .Where(s => s.IsActive)
            .ToListAsync(stoppingToken);

        foreach (var society in societies)
        {
            try
            {
                await GenerateSocietyComplianceReportAsync(context, society.SocietyId, stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to generate compliance report for society {SocietyId}", society.SocietyId);
            }
        }
    }

    private async Task GenerateSocietyComplianceReportAsync(
        SocietyManagementDbContext context,
        Guid societyId,
        CancellationToken stoppingToken)
    {
        var today = DateTime.Today;
        var next30Days = today.AddDays(30);
        var next90Days = today.AddDays(90);

        // Get compliance statistics
        var vendors = await context.Set<Vendor>()
            .Where(v => v.SocietyId == societyId && !v.IsDeleted)
            .ToListAsync(stoppingToken);

        var contracts = await context.Set<VendorContract>()
            .Where(c => c.SocietyId == societyId)
            .ToListAsync(stoppingToken);

        var documents = await context.Set<VendorDocument>()
            .Include(d => d.Vendor)
            .Where(d => d.Vendor!.SocietyId == societyId && !d.IsDeleted)
            .ToListAsync(stoppingToken);

        var stats = new
        {
            TotalVendors = vendors.Count,
            ActiveVendors = vendors.Count(v => v.Status == "Active"),
            VerifiedVendors = vendors.Count(v => v.IsVerified),
            VendorsWithoutContracts = vendors.Count(v => !v.ActiveContractId.HasValue),
            TotalContracts = contracts.Count,
            ActiveContracts = contracts.Count(c => c.Status == "Active"),
            ExpiringContractsNext30Days = contracts.Count(c => c.Status == "Active" && c.EndDate <= next30Days && c.EndDate >= today),
            ExpiringContractsNext90Days = contracts.Count(c => c.Status == "Active" && c.EndDate <= next90Days && c.EndDate >= today),
            ExpiredContracts = contracts.Count(c => c.Status == "Expired"),
            TotalDocuments = documents.Count,
            VerifiedDocuments = documents.Count(d => d.IsVerified),
            ExpiringDocumentsNext30Days = documents.Count(d => d.HasExpiry && d.ExpiryDate <= next30Days && d.ExpiryDate >= today),
            ExpiredDocuments = documents.Count(d => d.HasExpiry && d.ExpiryDate < today),
            ComplianceScore = CalculateComplianceScore(vendors, contracts, documents)
        };

        // Create compliance report notification for admins
        var notification = new NotificationLog
        {
            NotificationId = Guid.NewGuid(),
            SocietyId = societyId,
            NotificationType = "WeeklyComplianceReport",
            EntityType = "Society",
            EntityId = societyId,
            Title = "📊 Weekly Vendor Compliance Report",
            Body = $"Compliance Score: {stats.ComplianceScore}%. Active Vendors: {stats.ActiveVendors}. " +
                   $"Expiring Contracts (30 days): {stats.ExpiringContractsNext30Days}. " +
                   $"Expired Documents: {stats.ExpiredDocuments}.",
            DeepLink = "/vendors/dashboard",
            DataJson = JsonSerializer.Serialize(stats),
            Priority = stats.ComplianceScore < 70 ? "High" : "Normal",
            CreatedAt = DateTime.UtcNow
        };

        context.Set<NotificationLog>().Add(notification);
        await context.SaveChangesAsync(stoppingToken);

        _logger.LogInformation(
            "Compliance report generated for society {SocietyId}: Score={Score}%, Active Vendors={ActiveVendors}",
            societyId, stats.ComplianceScore, stats.ActiveVendors);
    }

    private static int CalculateComplianceScore(
        List<Vendor> vendors, List<VendorContract> contracts, List<VendorDocument> documents)
    {
        if (vendors.Count == 0) return 100;

        var today = DateTime.Today;
        var totalPoints = 0;
        var maxPoints = 0;

        // Verification score (30 points)
        maxPoints += 30;
        var verifiedPercentage = vendors.Count > 0 
            ? (double)vendors.Count(v => v.IsVerified) / vendors.Count 
            : 0;
        totalPoints += (int)(verifiedPercentage * 30);

        // Active contract score (40 points)
        maxPoints += 40;
        var activeVendors = vendors.Where(v => v.Status == "Active").ToList();
        if (activeVendors.Count > 0)
        {
            var withActiveContract = activeVendors.Count(v => v.ActiveContractId.HasValue);
            totalPoints += (int)((double)withActiveContract / activeVendors.Count * 40);
        }
        else
        {
            totalPoints += 40; // No active vendors = no penalty
        }

        // Document validity score (30 points)
        maxPoints += 30;
        var documentsWithExpiry = documents.Where(d => d.HasExpiry).ToList();
        if (documentsWithExpiry.Count > 0)
        {
            var validDocuments = documentsWithExpiry.Count(d => d.ExpiryDate >= today);
            totalPoints += (int)((double)validDocuments / documentsWithExpiry.Count * 30);
        }
        else
        {
            totalPoints += 30; // No documents with expiry = no penalty
        }

        return maxPoints > 0 ? (int)((double)totalPoints / maxPoints * 100) : 100;
    }
}
