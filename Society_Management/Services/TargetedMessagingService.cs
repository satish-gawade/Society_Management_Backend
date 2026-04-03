using Microsoft.EntityFrameworkCore;
using Society_Management.Data;
using Society_Management.Models.DTOs.TargetedMessaging;
using Society_Management.Models.Entities;
using System.Text.Json;

namespace Society_Management.Services;

/// <summary>
/// Interface for targeted messaging service
/// </summary>
public interface ITargetedMessagingService
{
    // Send Messages
    Task<SendTargetedMessageResponseDto> SendMessageAsync(Guid societyId, SendTargetedMessageDto dto, Guid userId);
    Task<AudiencePreviewDto> PreviewAudienceAsync(Guid societyId, PreviewAudienceRequestDto dto);

    // Message Management
    Task<TargetedMessageDto?> GetMessageAsync(Guid messageId);
    Task<TargetedMessageSearchResultDto> SearchMessagesAsync(Guid societyId, TargetedMessageQueryDto query);
    Task<CancelMessageResponseDto> CancelMessageAsync(Guid messageId, CancelMessageRequestDto dto, Guid userId);
    Task<ResendFailedResponseDto> ResendFailedAsync(Guid messageId, ResendFailedRequestDto dto, Guid userId);

    // Delivery Tracking
    Task<MessageDeliveryStatusDto> GetDeliveryStatusAsync(Guid messageId);
    Task<DeliveryRecordSearchResultDto> GetDeliveryRecordsAsync(Guid messageId, DeliveryRecordQueryDto query);

    // Templates
    Task<MessageTemplateDto?> CreateTemplateAsync(Guid societyId, CreateMessageTemplateDto dto, Guid userId);
    Task<MessageTemplateDto?> UpdateTemplateAsync(Guid templateId, UpdateMessageTemplateDto dto, Guid userId);
    Task<MessageTemplateDto?> GetTemplateAsync(Guid templateId);
    Task<List<MessageTemplateSummaryDto>> GetTemplatesAsync(Guid societyId, string? category = null);
    Task<bool> DeleteTemplateAsync(Guid templateId, Guid userId);
    Task<PreviewTemplateResponseDto> PreviewTemplateAsync(PreviewTemplateRequestDto dto);

    // User Inbox
    Task<UserInboxResponseDto> GetUserInboxAsync(Guid userId, UserInboxQueryDto query);
    Task<bool> MarkAsReadAsync(Guid userId, MarkMessageReadDto dto);
    Task<bool> AcknowledgeMessageAsync(Guid userId, AcknowledgeMessageDto dto);
    Task<bool> TrackClickAsync(Guid userId, TrackMessageClickDto dto);

    // Statistics
    Task<MessagingStatisticsDto> GetStatisticsAsync(Guid societyId, DateTime? fromDate, DateTime? toDate);

    // Background Processing
    Task ProcessScheduledMessagesAsync();
    Task ProcessPendingDeliveriesAsync();
}

/// <summary>
/// Service for targeted messaging via Notification Hubs
/// </summary>
public class TargetedMessagingService : ITargetedMessagingService
{
    private readonly SocietyManagementDbContext _context;
    private readonly IPushNotificationService _pushNotificationService;
    private readonly ISmsService _smsService;
    private readonly IEmailService _emailService;
    private readonly ILogger<TargetedMessagingService> _logger;

    public TargetedMessagingService(
        SocietyManagementDbContext context,
        IPushNotificationService pushNotificationService,
        ISmsService smsService,
        IEmailService emailService,
        ILogger<TargetedMessagingService> logger)
    {
        _context = context;
        _pushNotificationService = pushNotificationService;
        _smsService = smsService;
        _emailService = emailService;
        _logger = logger;
    }

    #region Send Messages

    public async Task<SendTargetedMessageResponseDto> SendMessageAsync(
        Guid societyId, SendTargetedMessageDto dto, Guid userId)
    {
        var response = new SendTargetedMessageResponseDto();

        try
        {
            // Validate target scope and get audience
            var audiencePreview = await PreviewAudienceAsync(societyId, new PreviewAudienceRequestDto
            {
                TargetScope = dto.TargetScope,
                TargetBuildingIds = dto.TargetBuildingIds,
                TargetWingIds = dto.TargetWingIds,
                TargetFloors = dto.TargetFloors,
                TargetUnitIds = dto.TargetUnitIds,
                TargetUserIds = dto.TargetUserIds,
                UserTypeFilter = dto.UserTypeFilter,
                IncludeDetails = true
            });

            if (audiencePreview.TotalUsers == 0)
            {
                response.Success = false;
                response.Message = "No users found matching the target criteria";
                return response;
            }

            // Apply template if specified
            var title = dto.Title;
            var body = dto.Body;

            if (dto.TemplateId.HasValue)
            {
                var templatePreview = await PreviewTemplateAsync(new PreviewTemplateRequestDto
                {
                    TemplateId = dto.TemplateId.Value,
                    PlaceholderValues = dto.TemplatePlaceholders ?? []
                });

                title = templatePreview.Title;
                body = templatePreview.Body;

                if (templatePreview.MissingPlaceholders.Count > 0)
                {
                    response.Warnings.Add($"Missing placeholders: {string.Join(", ", templatePreview.MissingPlaceholders)}");
                }

                // Update template usage count
                var template = await _context.Set<MessageTemplate>()
                    .FirstOrDefaultAsync(t => t.TemplateId == dto.TemplateId.Value);
                if (template != null)
                {
                    template.UsageCount++;
                }
            }

            // Generate message number
            var messageNumber = await GenerateMessageNumberAsync(societyId);

            // Create message record
            var message = new TargetedMessage
            {
                MessageId = Guid.NewGuid(),
                SocietyId = societyId,
                MessageNumber = messageNumber,
                Title = title,
                Body = body,
                Category = dto.Category,
                Priority = dto.Priority,
                TargetScope = dto.TargetScope,
                TargetBuildingIdsJson = dto.TargetBuildingIds.Count > 0 ? JsonSerializer.Serialize(dto.TargetBuildingIds) : null,
                TargetWingIdsJson = dto.TargetWingIds.Count > 0 ? JsonSerializer.Serialize(dto.TargetWingIds) : null,
                TargetFloorsJson = dto.TargetFloors.Count > 0 ? JsonSerializer.Serialize(dto.TargetFloors) : null,
                TargetUnitIdsJson = dto.TargetUnitIds.Count > 0 ? JsonSerializer.Serialize(dto.TargetUnitIds) : null,
                TargetUserIdsJson = dto.TargetUserIds.Count > 0 ? JsonSerializer.Serialize(dto.TargetUserIds) : null,
                UserTypeFilter = dto.UserTypeFilter,
                NotificationTagsJson = JsonSerializer.Serialize(audiencePreview.NotificationTags),
                Channels = dto.Channels,
                DeepLink = dto.DeepLink,
                ImageUrl = dto.ImageUrl,
                DataPayloadJson = dto.DataPayload != null ? JsonSerializer.Serialize(dto.DataPayload) : null,
                ScheduledAt = dto.ScheduledAt,
                ExpiresAt = dto.ExpiresAt,
                AllowReply = dto.AllowReply,
                RequireAcknowledgment = dto.RequireAcknowledgment,
                TargetCount = audiencePreview.TotalUsers,
                CreatedBy = userId,
                CreatedAt = DateTime.UtcNow
            };

            // Set status based on scheduling
            if (dto.SaveAsDraft)
            {
                message.Status = "Draft";
            }
            else if (dto.ScheduledAt.HasValue && dto.ScheduledAt.Value > DateTime.UtcNow)
            {
                message.Status = "Scheduled";
            }
            else
            {
                message.Status = "Sending";
            }

            _context.Set<TargetedMessage>().Add(message);
            await _context.SaveChangesAsync();

            // Create delivery records for all target users
            var channels = dto.Channels.Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(c => c.Trim()).ToList();

            foreach (var member in audiencePreview.Members)
            {
                foreach (var channel in channels)
                {
                    // Skip channels user doesn't support
                    if (channel == "Push" && !member.HasPushToken) continue;
                    if (channel == "SMS" && !member.HasMobile) continue;
                    if (channel == "Email" && !member.HasEmail) continue;

                    var delivery = new TargetedMessageDelivery
                    {
                        DeliveryId = Guid.NewGuid(),
                        MessageId = message.MessageId,
                        UserId = member.UserId,
                        Channel = channel,
                        Status = "Pending"
                    };

                    _context.Set<TargetedMessageDelivery>().Add(delivery);
                }
            }

            await _context.SaveChangesAsync();

            // Send immediately if not scheduled and not draft
            if (message.Status == "Sending")
            {
                await SendMessageDeliveriesAsync(message);
            }

            response.Success = true;
            response.Message = message.Status == "Draft"
                ? "Message saved as draft"
                : message.Status == "Scheduled"
                    ? $"Message scheduled for {dto.ScheduledAt:g}"
                    : "Message sent successfully";
            response.MessageId = message.MessageId;
            response.MessageNumber = message.MessageNumber;
            response.Status = message.Status;
            response.TargetCount = audiencePreview.TotalUsers;
            response.ScheduledAt = message.ScheduledAt;
            response.SentAt = message.SentAt;
            response.AudiencePreview = audiencePreview;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending targeted message");
            response.Success = false;
            response.Message = "An error occurred while sending the message";
        }

        return response;
    }

    public async Task<AudiencePreviewDto> PreviewAudienceAsync(
        Guid societyId, PreviewAudienceRequestDto dto)
    {
        var preview = new AudiencePreviewDto();

        // Build base query for users
        var usersQuery = _context.Users
            .Include(u => u.UnitMemberships)
                .ThenInclude(um => um.Unit)
                    .ThenInclude(u => u!.Building)
            .Include(u => u.UnitMemberships)
                .ThenInclude(um => um.Unit)
                    .ThenInclude(u => u!.Wing)
            .Where(u => u.Status == 1);

        // Apply society filter through units
        var societyUnitIds = await _context.Units
            .Where(u => u.SocietyId == societyId)
            .Select(u => u.UnitId)
            .ToListAsync();

        // Apply scope-based filtering
        var targetUsers = new List<User>();

        switch (dto.TargetScope.ToLower())
        {
            case "society":
                targetUsers = await usersQuery
                    .Where(u => u.UnitMemberships.Any(um => societyUnitIds.Contains(um.UnitId)))
                    .ToListAsync();
                preview.TargetDescription = "All society members";
                preview.NotificationTags.Add($"society_{societyId}");
                break;

            case "building":
                if (dto.TargetBuildingIds.Count == 0)
                {
                    return preview;
                }

                var buildingUnitIds = await _context.Units
                    .Where(u => u.BuildingId.HasValue && dto.TargetBuildingIds.Contains(u.BuildingId.Value))
                    .Select(u => u.UnitId)
                    .ToListAsync();

                targetUsers = await usersQuery
                    .Where(u => u.UnitMemberships.Any(um => buildingUnitIds.Contains(um.UnitId)))
                    .ToListAsync();

                var buildingNames = await _context.Buildings
                    .Where(b => dto.TargetBuildingIds.Contains(b.BuildingId))
                    .Select(b => b.Name)
                    .ToListAsync();

                preview.TargetDescription = $"Building(s): {string.Join(", ", buildingNames)}";
                foreach (var buildingId in dto.TargetBuildingIds)
                {
                    preview.NotificationTags.Add($"building_{buildingId}");
                }
                break;

            case "wing":
                if (dto.TargetWingIds.Count == 0)
                {
                    return preview;
                }

                var wingUnitIds = await _context.Units
                    .Where(u => u.WingId.HasValue && dto.TargetWingIds.Contains(u.WingId.Value))
                    .Select(u => u.UnitId)
                    .ToListAsync();

                targetUsers = await usersQuery
                    .Where(u => u.UnitMemberships.Any(um => wingUnitIds.Contains(um.UnitId)))
                    .ToListAsync();

                var wingNames = await _context.Wings
                    .Where(w => dto.TargetWingIds.Contains(w.WingId))
                    .Select(w => w.Name)
                    .ToListAsync();

                preview.TargetDescription = $"Wing(s): {string.Join(", ", wingNames)}";
                foreach (var wingId in dto.TargetWingIds)
                {
                    preview.NotificationTags.Add($"wing_{wingId}");
                }
                break;

            case "floor":
                if (dto.TargetFloors.Count == 0 || dto.TargetBuildingIds.Count == 0)
                {
                    return preview;
                }

                var floorUnitIds = await _context.Units
                    .Where(u => u.BuildingId.HasValue && dto.TargetBuildingIds.Contains(u.BuildingId.Value) &&
                               dto.TargetFloors.Contains(u.Floor))
                    .Select(u => u.UnitId)
                    .ToListAsync();

                targetUsers = await usersQuery
                    .Where(u => u.UnitMemberships.Any(um => floorUnitIds.Contains(um.UnitId)))
                    .ToListAsync();

                preview.TargetDescription = $"Floor(s): {string.Join(", ", dto.TargetFloors)}";
                foreach (var buildingId in dto.TargetBuildingIds)
                {
                    foreach (var floor in dto.TargetFloors)
                    {
                        preview.NotificationTags.Add($"floor_{buildingId}_{floor}");
                    }
                }
                break;

            case "units":
                if (dto.TargetUnitIds.Count == 0)
                {
                    return preview;
                }

                targetUsers = await usersQuery
                    .Where(u => u.UnitMemberships.Any(um => dto.TargetUnitIds.Contains(um.UnitId)))
                    .ToListAsync();

                var unitNumbers = await _context.Units
                    .Where(u => dto.TargetUnitIds.Contains(u.UnitId))
                    .Select(u => u.UnitNumber)
                    .ToListAsync();

                preview.TargetDescription = $"Unit(s): {string.Join(", ", unitNumbers.Take(5))}" +
                    (unitNumbers.Count > 5 ? $" and {unitNumbers.Count - 5} more" : "");

                foreach (var unitId in dto.TargetUnitIds)
                {
                    preview.NotificationTags.Add($"unit_{unitId}");
                }
                break;

            case "users":
                if (dto.TargetUserIds.Count == 0)
                {
                    return preview;
                }

                targetUsers = await usersQuery
                    .Where(u => dto.TargetUserIds.Contains(u.UserId))
                    .ToListAsync();

                preview.TargetDescription = $"{dto.TargetUserIds.Count} specific user(s)";
                foreach (var userId in dto.TargetUserIds)
                {
                    preview.NotificationTags.Add($"user_{userId}");
                }
                break;
        }

        // Apply user type filter
        if (!string.IsNullOrEmpty(dto.UserTypeFilter) && dto.UserTypeFilter.ToLower() != "all")
        {
            var relationshipType = dto.UserTypeFilter.ToLower() switch
            {
                "owners" => "Owner",
                "tenants" => "Tenant",
                _ => dto.UserTypeFilter
            };

            targetUsers = targetUsers
                .Where(u => u.UnitMemberships.Any(um => um.RelationshipType == relationshipType))
                .ToList();

            preview.TargetDescription += $" ({dto.UserTypeFilter})";
        }

        // Remove duplicates
        targetUsers = targetUsers.DistinctBy(u => u.UserId).ToList();

        // Get user IDs with push tokens
        var userIds = targetUsers.Select(u => u.UserId).ToList();
        var usersWithPushTokens = await _context.UserDeviceTokens
            .Where(dt => userIds.Contains(dt.UserId) && dt.IsActive)
            .Select(dt => dt.UserId)
            .Distinct()
            .ToListAsync();

        // Build preview stats
        preview.TotalUsers = targetUsers.Count;
        preview.TotalUnits = targetUsers
            .SelectMany(u => u.UnitMemberships.Select(um => um.UnitId))
            .Distinct()
            .Count();

        preview.UsersWithPush = usersWithPushTokens.Count;
        preview.UsersWithSms = targetUsers.Count(u => !string.IsNullOrEmpty(u.Mobile));
        preview.UsersWithEmail = targetUsers.Count(u => !string.IsNullOrEmpty(u.Email));

        // Group by building
        var userBuildingGroups = targetUsers
            .SelectMany(u => u.UnitMemberships.Select(um => new { u.UserId, um.Unit?.Building?.Name }))
            .Where(x => x.Name != null)
            .GroupBy(x => x.Name!)
            .ToDictionary(g => g.Key, g => g.Select(x => x.UserId).Distinct().Count());
        preview.ByBuilding = userBuildingGroups;

        // Group by wing
        var userWingGroups = targetUsers
            .SelectMany(u => u.UnitMemberships.Select(um => new { u.UserId, um.Unit?.Wing?.Name }))
            .Where(x => x.Name != null)
            .GroupBy(x => x.Name!)
            .ToDictionary(g => g.Key, g => g.Select(x => x.UserId).Distinct().Count());
        preview.ByWing = userWingGroups;

        // Group by user type
        var userTypeGroups = targetUsers
            .SelectMany(u => u.UnitMemberships.Select(um => new { u.UserId, um.RelationshipType }))
            .GroupBy(x => x.RelationshipType ?? "Unknown")
            .ToDictionary(g => g.Key, g => g.Select(x => x.UserId).Distinct().Count());
        preview.ByUserType = userTypeGroups;

        // Include member details if requested
        if (dto.IncludeDetails)
        {
            preview.Members = targetUsers.Select(u =>
            {
                var primaryUnit = u.UnitMemberships.FirstOrDefault()?.Unit;
                return new AudienceMemberDto
                {
                    UserId = u.UserId,
                    FullName = u.FullName ?? string.Empty,
                    UnitNumber = primaryUnit?.UnitNumber,
                    BuildingName = primaryUnit?.Building?.Name,
                    WingName = primaryUnit?.Wing?.Name,
                    UserType = u.UnitMemberships.FirstOrDefault()?.RelationshipType ?? "Unknown",
                    HasPushToken = usersWithPushTokens.Contains(u.UserId),
                    HasMobile = !string.IsNullOrEmpty(u.Mobile),
                    HasEmail = !string.IsNullOrEmpty(u.Email)
                };
            }).ToList();
        }


        return preview;
    }

    private async Task SendMessageDeliveriesAsync(TargetedMessage message)
    {
        var pendingDeliveries = await _context.Set<TargetedMessageDelivery>()
            .Include(d => d.User)
            .Where(d => d.MessageId == message.MessageId && d.Status == "Pending")
            .ToListAsync();

        var deliveredCount = 0;
        var failedCount = 0;

        foreach (var delivery in pendingDeliveries)
        {
            try
            {
                var success = await SendDeliveryAsync(message, delivery);

                if (success)
                {
                    delivery.Status = "Sent";
                    delivery.SentAt = DateTime.UtcNow;
                    deliveredCount++;
                }
                else
                {
                    delivery.Status = "Failed";
                    delivery.RetryCount++;
                    failedCount++;
                }
            }
            catch (Exception ex)
            {
                delivery.Status = "Failed";
                delivery.ErrorMessage = ex.Message;
                delivery.RetryCount++;
                failedCount++;
                _logger.LogWarning(ex, "Failed to send delivery {DeliveryId}", delivery.DeliveryId);
            }
        }

        // Update message stats
        message.SentAt = DateTime.UtcNow;
        message.Status = failedCount == pendingDeliveries.Count ? "Failed" : "Sent";
        message.DeliveredCount = deliveredCount;
        message.FailedCount = failedCount;

        await _context.SaveChangesAsync();

        _logger.LogInformation(
            "Message {MessageNumber} sent: {Delivered}/{Total} delivered, {Failed} failed",
            message.MessageNumber, deliveredCount, pendingDeliveries.Count, failedCount);
    }

    private async Task<bool> SendDeliveryAsync(TargetedMessage message, TargetedMessageDelivery delivery)
    {
        if (delivery.User == null)
            return false;

        switch (delivery.Channel.ToLower())
        {
            case "push":
                // Check if user has an active device token
                var hasDeviceToken = await _context.UserDeviceTokens
                    .AnyAsync(dt => dt.UserId == delivery.UserId && dt.IsActive);

                if (!hasDeviceToken)
                    return false;

                var data = new Dictionary<string, string>
                {
                    ["messageId"] = message.MessageId.ToString(),
                    ["messageNumber"] = message.MessageNumber,
                    ["category"] = message.Category,
                    ["requiresAcknowledgment"] = message.RequireAcknowledgment.ToString()
                };

                if (!string.IsNullOrEmpty(message.DataPayloadJson))
                {
                    var additionalData = JsonSerializer.Deserialize<Dictionary<string, string>>(message.DataPayloadJson);
                    if (additionalData != null)
                    {
                        foreach (var kvp in additionalData)
                        {
                            data[kvp.Key] = kvp.Value;
                        }
                    }
                }

                var pushPayload = new PushNotificationPayload
                {
                    Title = message.Title,
                    Body = message.Body,
                    ImageUrl = message.ImageUrl,
                    DeepLink = message.DeepLink,
                    NotificationType = "TargetedMessage",
                    ChannelId = GetChannelIdForCategory(message.Category),
                    Priority = message.Priority == "Urgent" || message.Priority == "High"
                        ? PushNotificationPriority.High
                        : PushNotificationPriority.Normal,
                    Data = data
                };

                var result = await _pushNotificationService.SendToUserAsync(delivery.User.UserId, pushPayload);
                if (result.Success)
                {
                    delivery.ExternalMessageId = result.MessageId;
                }
                return result.Success;

            case "sms":
                if (string.IsNullOrEmpty(delivery.User.Mobile))
                    return false;

                var smsMessage = $"{message.Title}\n\n{message.Body}";
                if (smsMessage.Length > 160)
                {
                    smsMessage = smsMessage[..157] + "...";
                }
                await _smsService.SendSmsAsync(delivery.User.Mobile, smsMessage);
                return true;

            case "email":
                if (string.IsNullOrEmpty(delivery.User.Email))
                    return false;

                await _emailService.SendEmailAsync(
                    delivery.User.Email,
                    message.Title,
                    BuildEmailBody(message));
                return true;

            default:
                _logger.LogWarning("Unknown channel: {Channel}", delivery.Channel);
                return false;
        }
    }

    private static string GetChannelIdForCategory(string category)
    {
        return category.ToLower() switch
        {
            "emergency" => "emergency_notifications",
            "alert" => "alert_notifications",
            "security" => "security_notifications",
            "maintenance" => "maintenance_notifications",
            "payment" => "payment_notifications",
            "event" => "event_notifications",
            _ => "general_notifications"
        };
    }

    private static string BuildEmailBody(TargetedMessage message)
    {
        var body = $@"
            <html>
            <body style='font-family: Arial, sans-serif; max-width: 600px; margin: 0 auto;'>
                <div style='background: #f5f5f5; padding: 20px;'>
                    <h2 style='color: #333;'>{message.Title}</h2>
                    <div style='background: white; padding: 20px; border-radius: 8px;'>
                        <p style='white-space: pre-wrap;'>{message.Body}</p>
                    </div>
                    {(!string.IsNullOrEmpty(message.DeepLink) ? $"<p><a href='{message.DeepLink}' style='color: #0066cc;'>View Details</a></p>" : "")}
                    <p style='color: #666; font-size: 12px; margin-top: 20px;'>
                        This is an automated message from your society management system.
                    </p>
                </div>
            </body>
            </html>";
        return body;
    }

    #endregion

    #region Message Management

    public async Task<TargetedMessageDto?> GetMessageAsync(Guid messageId)
    {
        var message = await _context.Set<TargetedMessage>()
            .Include(m => m.CreatedByUser)
            .FirstOrDefaultAsync(m => m.MessageId == messageId);

        if (message == null)
            return null;

        // Get acknowledged count
        var acknowledgedCount = await _context.Set<TargetedMessageDelivery>()
            .CountAsync(d => d.MessageId == messageId && d.AcknowledgedAt.HasValue);

        return MapToMessageDto(message, acknowledgedCount);
    }

    public async Task<TargetedMessageSearchResultDto> SearchMessagesAsync(
        Guid societyId, TargetedMessageQueryDto query)
    {
        var baseQuery = _context.Set<TargetedMessage>()
            .Include(m => m.CreatedByUser)
            .Where(m => m.SocietyId == societyId && !m.IsDeleted);

        // Apply filters
        if (!string.IsNullOrEmpty(query.Status))
            baseQuery = baseQuery.Where(m => m.Status == query.Status);

        if (!string.IsNullOrEmpty(query.Category))
            baseQuery = baseQuery.Where(m => m.Category == query.Category);

        if (!string.IsNullOrEmpty(query.Priority))
            baseQuery = baseQuery.Where(m => m.Priority == query.Priority);

        if (!string.IsNullOrEmpty(query.TargetScope))
            baseQuery = baseQuery.Where(m => m.TargetScope == query.TargetScope);

        if (query.FromDate.HasValue)
            baseQuery = baseQuery.Where(m => m.CreatedAt >= query.FromDate.Value);

        if (query.ToDate.HasValue)
            baseQuery = baseQuery.Where(m => m.CreatedAt < query.ToDate.Value.AddDays(1));

        if (query.CreatedBy.HasValue)
            baseQuery = baseQuery.Where(m => m.CreatedBy == query.CreatedBy.Value);

        if (!string.IsNullOrEmpty(query.SearchTerm))
        {
            var search = query.SearchTerm.ToLower();
            baseQuery = baseQuery.Where(m =>
                m.Title.ToLower().Contains(search) ||
                m.Body.ToLower().Contains(search) ||
                m.MessageNumber.ToLower().Contains(search));
        }

        var totalCount = await baseQuery.CountAsync();

        // Apply sorting
        baseQuery = query.SortBy?.ToLower() switch
        {
            "title" => query.SortDirection.ToLower() == "asc"
                ? baseQuery.OrderBy(m => m.Title)
                : baseQuery.OrderByDescending(m => m.Title),
            "sentat" => query.SortDirection.ToLower() == "asc"
                ? baseQuery.OrderBy(m => m.SentAt)
                : baseQuery.OrderByDescending(m => m.SentAt),
            "targetcount" => query.SortDirection.ToLower() == "asc"
                ? baseQuery.OrderBy(m => m.TargetCount)
                : baseQuery.OrderByDescending(m => m.TargetCount),
            _ => query.SortDirection.ToLower() == "asc"
                ? baseQuery.OrderBy(m => m.CreatedAt)
                : baseQuery.OrderByDescending(m => m.CreatedAt)
        };

        // Apply pagination
        var messages = await baseQuery
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync();

        var totalPages = (int)Math.Ceiling((double)totalCount / query.PageSize);

        return new TargetedMessageSearchResultDto
        {
            Messages = messages.Select(MapToMessageSummaryDto).ToList(),
            TotalCount = totalCount,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalPages = totalPages,
            HasNextPage = query.Page < totalPages,
            HasPreviousPage = query.Page > 1
        };
    }

    public async Task<CancelMessageResponseDto> CancelMessageAsync(
        Guid messageId, CancelMessageRequestDto dto, Guid userId)
    {
        var response = new CancelMessageResponseDto { MessageId = messageId };

        var message = await _context.Set<TargetedMessage>()
            .FirstOrDefaultAsync(m => m.MessageId == messageId);

        if (message == null)
        {
            response.Success = false;
            response.Message = "Message not found";
            return response;
        }

        var cancellableStatuses = new[] { "Draft", "Scheduled", "Sending" };
        if (!cancellableStatuses.Contains(message.Status))
        {
            response.Success = false;
            response.Message = $"Cannot cancel message with status '{message.Status}'";
            response.PreviousStatus = message.Status;
            response.CurrentStatus = message.Status;
            return response;
        }

        response.PreviousStatus = message.Status;
        message.Status = "Cancelled";
        message.UpdatedBy = userId;
        message.UpdatedAt = DateTime.UtcNow;

        // Cancel pending deliveries
        var pendingDeliveries = await _context.Set<TargetedMessageDelivery>()
            .Where(d => d.MessageId == messageId && d.Status == "Pending")
            .ToListAsync();

        foreach (var delivery in pendingDeliveries)
        {
            delivery.Status = "Cancelled";
            delivery.ErrorMessage = dto.Reason ?? "Message cancelled";
        }

        await _context.SaveChangesAsync();

        response.Success = true;
        response.Message = "Message cancelled successfully";
        response.CurrentStatus = message.Status;

        return response;
    }

    public async Task<ResendFailedResponseDto> ResendFailedAsync(
        Guid messageId, ResendFailedRequestDto dto, Guid userId)
    {
        var response = new ResendFailedResponseDto();

        var message = await _context.Set<TargetedMessage>()
            .FirstOrDefaultAsync(m => m.MessageId == messageId);

        if (message == null)
        {
            response.Success = false;
            response.Message = "Message not found";
            return response;
        }

        var failedDeliveriesQuery = _context.Set<TargetedMessageDelivery>()
            .Include(d => d.User)
            .Where(d => d.MessageId == messageId && d.Status == "Failed");

        if (!dto.ResendAll && dto.DeliveryIds?.Count > 0)
        {
            failedDeliveriesQuery = failedDeliveriesQuery.Where(d => dto.DeliveryIds.Contains(d.DeliveryId));
        }

        var failedDeliveries = await failedDeliveriesQuery.ToListAsync();
        response.TotalFailed = failedDeliveries.Count;

        var resendCount = 0;
        var skipped = 0;

        foreach (var delivery in failedDeliveries)
        {
            if (delivery.RetryCount >= 3)
            {
                skipped++;
                continue;
            }

            delivery.Status = "Pending";
            delivery.ErrorMessage = null;
            resendCount++;
        }

        await _context.SaveChangesAsync();

        // Process pending deliveries
        if (resendCount > 0)
        {
            await SendMessageDeliveriesAsync(message);
        }

        response.Success = true;
        response.Message = $"Resending {resendCount} deliveries";
        response.Resending = resendCount;
        response.Skipped = skipped;

        return response;
    }

    #endregion

    #region Delivery Tracking

    public async Task<MessageDeliveryStatusDto> GetDeliveryStatusAsync(Guid messageId)
    {
        var message = await _context.Set<TargetedMessage>()
            .FirstOrDefaultAsync(m => m.MessageId == messageId);

        if (message == null)
            return new MessageDeliveryStatusDto();

        var deliveries = await _context.Set<TargetedMessageDelivery>()
            .Where(d => d.MessageId == messageId)
            .ToListAsync();

        var status = new MessageDeliveryStatusDto
        {
            MessageId = message.MessageId,
            MessageNumber = message.MessageNumber,
            Status = message.Status,
            TotalTargets = deliveries.Count,
            Pending = deliveries.Count(d => d.Status == "Pending"),
            Sent = deliveries.Count(d => d.Status == "Sent"),
            Delivered = deliveries.Count(d => d.Status == "Delivered" || d.DeliveredAt.HasValue),
            Failed = deliveries.Count(d => d.Status == "Failed"),
            Read = deliveries.Count(d => d.ReadAt.HasValue),
            Clicked = deliveries.Count(d => d.ClickedAt.HasValue),
            Acknowledged = deliveries.Count(d => d.AcknowledgedAt.HasValue)
        };

        status.DeliveryRate = status.TotalTargets > 0
            ? Math.Round((double)status.Delivered / status.TotalTargets * 100, 1)
            : 0;

        status.ReadRate = status.Delivered > 0
            ? Math.Round((double)status.Read / status.Delivered * 100, 1)
            : 0;

        status.ClickRate = status.Delivered > 0
            ? Math.Round((double)status.Clicked / status.Delivered * 100, 1)
            : 0;

        // By channel stats
        var channelGroups = deliveries.GroupBy(d => d.Channel);
        foreach (var group in channelGroups)
        {
            status.ByChannel[group.Key] = new ChannelDeliveryStatsDto
            {
                Channel = group.Key,
                Total = group.Count(),
                Sent = group.Count(d => d.Status == "Sent"),
                Delivered = group.Count(d => d.DeliveredAt.HasValue),
                Failed = group.Count(d => d.Status == "Failed"),
                DeliveryRate = group.Count() > 0
                    ? Math.Round((double)group.Count(d => d.DeliveredAt.HasValue) / group.Count() * 100, 1)
                    : 0
            };
        }

        // Recent failures
        status.RecentFailures = await _context.Set<TargetedMessageDelivery>()
            .Include(d => d.User)
            .Where(d => d.MessageId == messageId && d.Status == "Failed")
            .OrderByDescending(d => d.RetryCount)
            .Take(10)
            .Select(d => new DeliveryFailureDto
            {
                DeliveryId = d.DeliveryId,
                UserId = d.UserId,
                UserName = d.User != null ? d.User.FullName : "Unknown",
                Channel = d.Channel,
                ErrorMessage = d.ErrorMessage ?? "Unknown error",
                RetryCount = d.RetryCount,
                FailedAt = d.SentAt ?? DateTime.UtcNow
            })
            .ToListAsync();

        return status;
    }

    public async Task<DeliveryRecordSearchResultDto> GetDeliveryRecordsAsync(
        Guid messageId, DeliveryRecordQueryDto query)
    {
        var baseQuery = _context.Set<TargetedMessageDelivery>()
            .Include(d => d.User)
            .Include(d => d.Unit)
            .Where(d => d.MessageId == messageId);

        if (!string.IsNullOrEmpty(query.Status))
            baseQuery = baseQuery.Where(d => d.Status == query.Status);

        if (!string.IsNullOrEmpty(query.Channel))
            baseQuery = baseQuery.Where(d => d.Channel == query.Channel);

        if (query.UserId.HasValue)
            baseQuery = baseQuery.Where(d => d.UserId == query.UserId.Value);

        var totalCount = await baseQuery.CountAsync();

        var records = await baseQuery
            .OrderByDescending(d => d.SentAt)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(d => new MessageDeliveryRecordDto
            {
                DeliveryId = d.DeliveryId,
                UserId = d.UserId,
                UserName = d.User != null ? d.User.FullName : "Unknown",
                UnitNumber = d.Unit != null ? d.Unit.UnitNumber : null,
                Channel = d.Channel,
                Status = d.Status,
                Platform = d.Platform,
                SentAt = d.SentAt,
                DeliveredAt = d.DeliveredAt,
                ReadAt = d.ReadAt,
                ClickedAt = d.ClickedAt,
                AcknowledgedAt = d.AcknowledgedAt,
                ErrorMessage = d.ErrorMessage
            })
            .ToListAsync();

        return new DeliveryRecordSearchResultDto
        {
            Records = records,
            TotalCount = totalCount,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalPages = (int)Math.Ceiling((double)totalCount / query.PageSize)
        };
    }

    #endregion

    #region Templates

    public async Task<MessageTemplateDto?> CreateTemplateAsync(
        Guid societyId, CreateMessageTemplateDto dto, Guid userId)
    {
        var template = new MessageTemplate
        {
            TemplateId = Guid.NewGuid(),
            SocietyId = societyId,
            Name = dto.Name,
            Description = dto.Description,
            Category = dto.Category,
            TitleTemplate = dto.TitleTemplate,
            BodyTemplate = dto.BodyTemplate,
            DefaultPriority = dto.DefaultPriority,
            DefaultChannels = dto.DefaultChannels,
            DeepLinkTemplate = dto.DeepLinkTemplate,
            PlaceholdersJson = dto.Placeholders.Count > 0 ? JsonSerializer.Serialize(dto.Placeholders) : null,
            IsSystem = false,
            IsActive = true,
            CreatedBy = userId,
            CreatedAt = DateTime.UtcNow
        };

        _context.Set<MessageTemplate>().Add(template);
        await _context.SaveChangesAsync();

        return MapToTemplateDto(template);
    }

    public async Task<MessageTemplateDto?> UpdateTemplateAsync(
        Guid templateId, UpdateMessageTemplateDto dto, Guid userId)
    {
        var template = await _context.Set<MessageTemplate>()
            .FirstOrDefaultAsync(t => t.TemplateId == templateId);

        if (template == null || template.IsSystem)
            return null;

        if (!string.IsNullOrEmpty(dto.Name))
            template.Name = dto.Name;
        if (dto.Description != null)
            template.Description = dto.Description;
        if (!string.IsNullOrEmpty(dto.Category))
            template.Category = dto.Category;
        if (!string.IsNullOrEmpty(dto.TitleTemplate))
            template.TitleTemplate = dto.TitleTemplate;
        if (!string.IsNullOrEmpty(dto.BodyTemplate))
            template.BodyTemplate = dto.BodyTemplate;
        if (!string.IsNullOrEmpty(dto.DefaultPriority))
            template.DefaultPriority = dto.DefaultPriority;
        if (!string.IsNullOrEmpty(dto.DefaultChannels))
            template.DefaultChannels = dto.DefaultChannels;
        if (dto.DeepLinkTemplate != null)
            template.DeepLinkTemplate = dto.DeepLinkTemplate;
        if (dto.Placeholders != null)
            template.PlaceholdersJson = dto.Placeholders.Count > 0 ? JsonSerializer.Serialize(dto.Placeholders) : null;
        if (dto.IsActive.HasValue)
            template.IsActive = dto.IsActive.Value;

        template.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        return MapToTemplateDto(template);
    }

    public async Task<MessageTemplateDto?> GetTemplateAsync(Guid templateId)
    {
        var template = await _context.Set<MessageTemplate>()
            .FirstOrDefaultAsync(t => t.TemplateId == templateId);

        return template != null ? MapToTemplateDto(template) : null;
    }

    public async Task<List<MessageTemplateSummaryDto>> GetTemplatesAsync(
        Guid societyId, string? category = null)
    {
        var query = _context.Set<MessageTemplate>()
            .Where(t => t.SocietyId == societyId && t.IsActive);

        if (!string.IsNullOrEmpty(category))
            query = query.Where(t => t.Category == category);

        var templates = await query
            .OrderBy(t => t.Category)
            .ThenBy(t => t.Name)
            .ToListAsync();

        return templates.Select(t => new MessageTemplateSummaryDto
        {
            TemplateId = t.TemplateId,
            Name = t.Name,
            Category = t.Category,
            TitleTemplate = t.TitleTemplate,
            IsSystem = t.IsSystem,
            IsActive = t.IsActive,
            UsageCount = t.UsageCount
        }).ToList();
    }

    public async Task<bool> DeleteTemplateAsync(Guid templateId, Guid userId)
    {
        var template = await _context.Set<MessageTemplate>()
            .FirstOrDefaultAsync(t => t.TemplateId == templateId);

        if (template == null || template.IsSystem)
            return false;

        _context.Set<MessageTemplate>().Remove(template);
        await _context.SaveChangesAsync();

        return true;
    }

    public async Task<PreviewTemplateResponseDto> PreviewTemplateAsync(PreviewTemplateRequestDto dto)
    {
        var template = await _context.Set<MessageTemplate>()
            .FirstOrDefaultAsync(t => t.TemplateId == dto.TemplateId);

        if (template == null)
            return new PreviewTemplateResponseDto();

        var title = template.TitleTemplate;
        var body = template.BodyTemplate;
        var deepLink = template.DeepLinkTemplate;
        var missingPlaceholders = new List<string>();

        var placeholders = !string.IsNullOrEmpty(template.PlaceholdersJson)
            ? JsonSerializer.Deserialize<List<string>>(template.PlaceholdersJson) ?? []
            : [];

        foreach (var placeholder in placeholders)
        {
            var key = $"{{{placeholder}}}";
            if (dto.PlaceholderValues.TryGetValue(placeholder, out var value))
            {
                title = title.Replace(key, value);
                body = body.Replace(key, value);
                if (deepLink != null)
                    deepLink = deepLink.Replace(key, value);
            }
            else
            {
                missingPlaceholders.Add(placeholder);
            }
        }

        return new PreviewTemplateResponseDto
        {
            Title = title,
            Body = body,
            DeepLink = deepLink,
            MissingPlaceholders = missingPlaceholders
        };
    }

    #endregion

    #region User Inbox

    public async Task<UserInboxResponseDto> GetUserInboxAsync(Guid userId, UserInboxQueryDto query)
    {
        var baseQuery = _context.Set<TargetedMessageDelivery>()
            .Include(d => d.Message)
                .ThenInclude(m => m!.CreatedByUser)
            .Where(d => d.UserId == userId &&
                       d.Message != null &&
                       d.Message.Status == "Sent" &&
                       (d.Message.ExpiresAt == null || d.Message.ExpiresAt > DateTime.UtcNow));

        if (!string.IsNullOrEmpty(query.Category))
            baseQuery = baseQuery.Where(d => d.Message!.Category == query.Category);

        if (query.UnreadOnly == true)
            baseQuery = baseQuery.Where(d => d.ReadAt == null);

        if (query.RequiresAcknowledgment == true)
            baseQuery = baseQuery.Where(d => d.Message!.RequireAcknowledgment && d.AcknowledgedAt == null);

        var totalCount = await baseQuery.CountAsync();
        var unreadCount = await baseQuery.CountAsync(d => d.ReadAt == null);
        var pendingAck = await baseQuery.CountAsync(d => d.Message!.RequireAcknowledgment && d.AcknowledgedAt == null);

        var deliveries = await baseQuery
            .OrderByDescending(d => d.SentAt)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync();

        return new UserInboxResponseDto
        {
            Messages = deliveries.Select(d => new UserInboxMessageDto
            {
                MessageId = d.Message!.MessageId,
                DeliveryId = d.DeliveryId,
                MessageNumber = d.Message.MessageNumber,
                Title = d.Message.Title,
                Body = d.Message.Body,
                Category = d.Message.Category,
                Priority = d.Message.Priority,
                ImageUrl = d.Message.ImageUrl,
                DeepLink = d.Message.DeepLink,
                IsRead = d.ReadAt.HasValue,
                RequiresAcknowledgment = d.Message.RequireAcknowledgment,
                IsAcknowledged = d.AcknowledgedAt.HasValue,
                ReadAt = d.ReadAt,
                AcknowledgedAt = d.AcknowledgedAt,
                ReceivedAt = d.SentAt ?? d.Message.SentAt ?? d.Message.CreatedAt,
                ExpiresAt = d.Message.ExpiresAt,
                SenderName = d.Message.CreatedByUser?.FullName
            }).ToList(),
            TotalCount = totalCount,
            UnreadCount = unreadCount,
            PendingAcknowledgmentCount = pendingAck,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalPages = (int)Math.Ceiling((double)totalCount / query.PageSize)
        };
    }

    public async Task<bool> MarkAsReadAsync(Guid userId, MarkMessageReadDto dto)
    {
        var delivery = await _context.Set<TargetedMessageDelivery>()
            .FirstOrDefaultAsync(d => d.MessageId == dto.MessageId && d.UserId == userId);

        if (delivery == null)
            return false;

        if (!delivery.ReadAt.HasValue)
        {
            delivery.ReadAt = DateTime.UtcNow;
            delivery.Platform = dto.Platform;
            delivery.Status = "Read";

            // Update message read count
            var message = await _context.Set<TargetedMessage>()
                .FirstOrDefaultAsync(m => m.MessageId == dto.MessageId);
            if (message != null)
            {
                message.ReadCount++;
            }

            await _context.SaveChangesAsync();
        }

        return true;
    }

    public async Task<bool> AcknowledgeMessageAsync(Guid userId, AcknowledgeMessageDto dto)
    {
        var delivery = await _context.Set<TargetedMessageDelivery>()
            .FirstOrDefaultAsync(d => d.MessageId == dto.MessageId && d.UserId == userId);

        if (delivery == null)
            return false;

        if (!delivery.AcknowledgedAt.HasValue)
        {
            delivery.AcknowledgedAt = DateTime.UtcNow;
            if (!delivery.ReadAt.HasValue)
            {
                delivery.ReadAt = DateTime.UtcNow;
            }
            await _context.SaveChangesAsync();
        }

        return true;
    }

    public async Task<bool> TrackClickAsync(Guid userId, TrackMessageClickDto dto)
    {
        var delivery = await _context.Set<TargetedMessageDelivery>()
            .FirstOrDefaultAsync(d => d.MessageId == dto.MessageId && d.UserId == userId);

        if (delivery == null)
            return false;

        if (!delivery.ClickedAt.HasValue)
        {
            delivery.ClickedAt = DateTime.UtcNow;

            // Update message click count
            var message = await _context.Set<TargetedMessage>()
                .FirstOrDefaultAsync(m => m.MessageId == dto.MessageId);
            if (message != null)
            {
                message.ClickCount++;
            }

            await _context.SaveChangesAsync();
        }

        return true;
    }

    #endregion

    #region Statistics

    public async Task<MessagingStatisticsDto> GetStatisticsAsync(
        Guid societyId, DateTime? fromDate, DateTime? toDate)
    {
        var from = fromDate ?? DateTime.Today.AddDays(-30);
        var to = toDate ?? DateTime.Today;

        var messages = await _context.Set<TargetedMessage>()
            .Where(m => m.SocietyId == societyId &&
                       m.CreatedAt >= from &&
                       m.CreatedAt < to.AddDays(1) &&
                       !m.IsDeleted)
            .ToListAsync();

        var deliveries = await _context.Set<TargetedMessageDelivery>()
            .Include(d => d.Message)
            .Where(d => d.Message != null &&
                       d.Message.SocietyId == societyId &&
                       d.Message.CreatedAt >= from &&
                       d.Message.CreatedAt < to.AddDays(1))
            .ToListAsync();

        var stats = new MessagingStatisticsDto
        {
            SocietyId = societyId,
            FromDate = from,
            ToDate = to,
            TotalMessages = messages.Count,
            TotalSent = deliveries.Count(d => d.SentAt.HasValue),
            TotalDelivered = deliveries.Count(d => d.DeliveredAt.HasValue || d.Status == "Delivered"),
            TotalFailed = deliveries.Count(d => d.Status == "Failed"),
            TotalRead = deliveries.Count(d => d.ReadAt.HasValue)
        };

        stats.OverallDeliveryRate = stats.TotalSent > 0
            ? Math.Round((double)stats.TotalDelivered / stats.TotalSent * 100, 1)
            : 0;

        stats.OverallReadRate = stats.TotalDelivered > 0
            ? Math.Round((double)stats.TotalRead / stats.TotalDelivered * 100, 1)
            : 0;

        // By category
        stats.ByCategory = messages.GroupBy(m => m.Category)
            .ToDictionary(g => g.Key, g => g.Count());

        // By priority
        stats.ByPriority = messages.GroupBy(m => m.Priority)
            .ToDictionary(g => g.Key, g => g.Count());

        // By scope
        stats.ByScope = messages.GroupBy(m => m.TargetScope)
            .ToDictionary(g => g.Key, g => g.Count());

        // By status
        stats.ByStatus = messages.GroupBy(m => m.Status)
            .ToDictionary(g => g.Key, g => g.Count());

        // By channel
        var channelGroups = deliveries.GroupBy(d => d.Channel);
        foreach (var group in channelGroups)
        {
            stats.ByChannel[group.Key] = new ChannelStatisticsDto
            {
                Channel = group.Key,
                TotalSent = group.Count(d => d.SentAt.HasValue),
                Delivered = group.Count(d => d.DeliveredAt.HasValue),
                Failed = group.Count(d => d.Status == "Failed"),
                Read = group.Count(d => d.ReadAt.HasValue),
                DeliveryRate = group.Count(d => d.SentAt.HasValue) > 0
                    ? Math.Round((double)group.Count(d => d.DeliveredAt.HasValue) / group.Count(d => d.SentAt.HasValue) * 100, 1)
                    : 0,
                ReadRate = group.Count(d => d.DeliveredAt.HasValue) > 0
                    ? Math.Round((double)group.Count(d => d.ReadAt.HasValue) / group.Count(d => d.DeliveredAt.HasValue) * 100, 1)
                    : 0
            };
        }

        // Daily stats
        var dateRange = Enumerable.Range(0, (to - from).Days + 1)
            .Select(offset => from.AddDays(offset).Date)
            .ToList();

        foreach (var date in dateRange)
        {
            var dayDeliveries = deliveries.Where(d => d.SentAt?.Date == date).ToList();
            if (dayDeliveries.Count > 0)
            {
                stats.DailyStats.Add(new DailyMessagingStatsDto
                {
                    Date = date,
                    MessagesSent = dayDeliveries.Count,
                    Delivered = dayDeliveries.Count(d => d.DeliveredAt.HasValue),
                    Failed = dayDeliveries.Count(d => d.Status == "Failed"),
                    Read = dayDeliveries.Count(d => d.ReadAt.HasValue)
                });
            }
        }

        // Top messages by read rate
        stats.TopMessages = messages
            .Where(m => m.SentAt.HasValue && m.DeliveredCount > 0)
            .OrderByDescending(m => (double)m.ReadCount / m.DeliveredCount)
            .Take(5)
            .Select(m => new TopMessageDto
            {
                MessageId = m.MessageId,
                MessageNumber = m.MessageNumber,
                Title = m.Title,
                Category = m.Category,
                TargetCount = m.TargetCount,
                DeliveredCount = m.DeliveredCount,
                ReadCount = m.ReadCount,
                ReadRate = m.DeliveredCount > 0
                    ? Math.Round((double)m.ReadCount / m.DeliveredCount * 100, 1)
                    : 0,
                SentAt = m.SentAt ?? m.CreatedAt
            })
            .ToList();

        return stats;
    }

    #endregion

    #region Background Processing

    public async Task ProcessScheduledMessagesAsync()
    {
        var scheduledMessages = await _context.Set<TargetedMessage>()
            .Where(m => m.Status == "Scheduled" &&
                       m.ScheduledAt.HasValue &&
                       m.ScheduledAt.Value <= DateTime.UtcNow)
            .ToListAsync();

        foreach (var message in scheduledMessages)
        {
            try
            {
                message.Status = "Sending";
                await _context.SaveChangesAsync();

                await SendMessageDeliveriesAsync(message);

                _logger.LogInformation(
                    "Processed scheduled message {MessageNumber}",
                    message.MessageNumber);
            }
            catch (Exception ex)
            {
                message.Status = "Failed";
                message.ErrorMessage = ex.Message;
                await _context.SaveChangesAsync();

                _logger.LogError(ex,
                    "Failed to process scheduled message {MessageNumber}",
                    message.MessageNumber);
            }
        }
    }

    public async Task ProcessPendingDeliveriesAsync()
    {
        var pendingDeliveries = await _context.Set<TargetedMessageDelivery>()
            .Include(d => d.Message)
            .Include(d => d.User)
            .Where(d => d.Status == "Pending" &&
                       d.RetryCount < 3 &&
                       d.Message != null &&
                       d.Message.Status == "Sending")
            .Take(100)
            .ToListAsync();

        foreach (var delivery in pendingDeliveries)
        {
            try
            {
                var success = await SendDeliveryAsync(delivery.Message!, delivery);
                delivery.Status = success ? "Sent" : "Failed";
                delivery.SentAt = DateTime.UtcNow;
            }
            catch (Exception ex)
            {
                delivery.Status = "Failed";
                delivery.ErrorMessage = ex.Message;
                delivery.RetryCount++;
            }
        }

        await _context.SaveChangesAsync();
    }

    #endregion

    #region Private Helpers

    private async Task<string> GenerateMessageNumberAsync(Guid societyId)
    {
        var currentYear = DateTime.UtcNow.Year;

        var sequence = await _context.Set<TargetedMessageSequence>()
            .FirstOrDefaultAsync(s => s.SocietyId == societyId && s.Year == currentYear);

        if (sequence == null)
        {
            sequence = new TargetedMessageSequence
            {
                SequenceId = Guid.NewGuid(),
                SocietyId = societyId,
                Year = currentYear,
                LastSequence = 0,
                Prefix = "TM"
            };
            _context.Set<TargetedMessageSequence>().Add(sequence);
        }

        sequence.LastSequence++;
        await _context.SaveChangesAsync();

        return $"{sequence.Prefix}-{sequence.Year}-{sequence.LastSequence:D4}";
    }

    private static TargetedMessageDto MapToMessageDto(TargetedMessage message, int acknowledgedCount = 0)
    {
        return new TargetedMessageDto
        {
            MessageId = message.MessageId,
            MessageNumber = message.MessageNumber,
            Title = message.Title,
            Body = message.Body,
            Category = message.Category,
            Priority = message.Priority,
            TargetScope = message.TargetScope,
            TargetDescription = BuildTargetDescription(message),
            Channels = message.Channels,
            DeepLink = message.DeepLink,
            ImageUrl = message.ImageUrl,
            ScheduledAt = message.ScheduledAt,
            SentAt = message.SentAt,
            Status = message.Status,
            TargetCount = message.TargetCount,
            DeliveredCount = message.DeliveredCount,
            FailedCount = message.FailedCount,
            ReadCount = message.ReadCount,
            ClickCount = message.ClickCount,
            DeliveryRate = message.TargetCount > 0
                ? Math.Round((double)message.DeliveredCount / message.TargetCount * 100, 1)
                : 0,
            ReadRate = message.DeliveredCount > 0
                ? Math.Round((double)message.ReadCount / message.DeliveredCount * 100, 1)
                : 0,
            AllowReply = message.AllowReply,
            RequireAcknowledgment = message.RequireAcknowledgment,
            AcknowledgedCount = acknowledgedCount,
            ExpiresAt = message.ExpiresAt,
            CreatedByName = message.CreatedByUser?.FullName,
            CreatedAt = message.CreatedAt
        };
    }

    private static TargetedMessageSummaryDto MapToMessageSummaryDto(TargetedMessage message)
    {
        return new TargetedMessageSummaryDto
        {
            MessageId = message.MessageId,
            MessageNumber = message.MessageNumber,
            Title = message.Title,
            Category = message.Category,
            Priority = message.Priority,
            TargetScope = message.TargetScope,
            TargetDescription = BuildTargetDescription(message),
            Channels = message.Channels,
            Status = message.Status,
            TargetCount = message.TargetCount,
            DeliveredCount = message.DeliveredCount,
            DeliveryRate = message.TargetCount > 0
                ? Math.Round((double)message.DeliveredCount / message.TargetCount * 100, 1)
                : 0,
            ScheduledAt = message.ScheduledAt,
            SentAt = message.SentAt,
            CreatedAt = message.CreatedAt
        };
    }

    private static string BuildTargetDescription(TargetedMessage message)
    {
        var scope = message.TargetScope.ToLower();
        var filter = !string.IsNullOrEmpty(message.UserTypeFilter) ? $" ({message.UserTypeFilter})" : "";

        return scope switch
        {
            "society" => $"All society members{filter}",
            "building" => $"Building targeted{filter}",
            "wing" => $"Wing targeted{filter}",
            "floor" => $"Floor targeted{filter}",
            "units" => $"Specific units{filter}",
            "users" => $"Specific users",
            _ => message.TargetScope
        };
    }

    private static MessageTemplateDto MapToTemplateDto(MessageTemplate template)
    {
        return new MessageTemplateDto
        {
            TemplateId = template.TemplateId,
            Name = template.Name,
            Description = template.Description,
            Category = template.Category,
            TitleTemplate = template.TitleTemplate,
            BodyTemplate = template.BodyTemplate,
            DefaultPriority = template.DefaultPriority,
            DefaultChannels = template.DefaultChannels,
            DeepLinkTemplate = template.DeepLinkTemplate,
            Placeholders = !string.IsNullOrEmpty(template.PlaceholdersJson)
                ? JsonSerializer.Deserialize<List<string>>(template.PlaceholdersJson) ?? []
                : [],
            IsSystem = template.IsSystem,
            IsActive = template.IsActive,
            UsageCount = template.UsageCount,
            CreatedAt = template.CreatedAt
        };
    }

    #endregion
}
