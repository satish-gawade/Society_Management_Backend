using Microsoft.EntityFrameworkCore;
using Society_Management.Data;
using Society_Management.Models.DTOs.Announcement;
using Society_Management.Models.Entities;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Society_Management.Services;

/// <summary>
/// Interface for announcement service
/// </summary>
public interface IAnnouncementService
{
    // CRUD Operations
    Task<AnnouncementResponseDto> CreateAnnouncementAsync(Guid societyId, CreateAnnouncementDto dto, Guid userId);
    Task<AnnouncementResponseDto> UpdateAnnouncementAsync(Guid announcementId, UpdateAnnouncementDto dto, Guid userId);
    Task<AnnouncementDto?> GetAnnouncementAsync(Guid announcementId, Guid? currentUserId = null);
    Task<AnnouncementListResponseDto> GetAnnouncementsAsync(Guid societyId, AnnouncementQueryDto query, Guid? currentUserId = null);
    Task<bool> DeleteAnnouncementAsync(Guid announcementId, Guid userId);

    // Publishing
    Task<AnnouncementResponseDto> PublishAnnouncementAsync(Guid announcementId, PublishAnnouncementDto dto, Guid userId);
    Task<AnnouncementResponseDto> ArchiveAnnouncementAsync(Guid announcementId, Guid userId);
    Task<AnnouncementResponseDto> UnarchiveAnnouncementAsync(Guid announcementId, Guid userId);

    // Attachments
    Task<AttachmentUploadResponseDto> AddAttachmentAsync(Guid announcementId, AddAnnouncementAttachmentDto dto, Guid userId);
    Task<bool> RemoveAttachmentAsync(Guid attachmentId, Guid userId);
    Task<List<AnnouncementAttachmentDto>> GetAttachmentsAsync(Guid announcementId);

    // Interactions
    Task<bool> MarkAsReadAsync(Guid announcementId, Guid userId, int? readDurationSeconds = null);
    Task<bool> AcknowledgeAsync(Guid announcementId, Guid userId, AcknowledgeAnnouncementDto? dto = null);
    Task<bool> ReactAsync(Guid announcementId, Guid userId, ReactToAnnouncementDto dto);
    Task<bool> RemoveReactionAsync(Guid announcementId, Guid userId);

    // Comments
    Task<AnnouncementCommentDto?> AddCommentAsync(Guid announcementId, AddAnnouncementCommentDto dto, Guid userId);
    Task<bool> DeleteCommentAsync(Guid commentId, Guid userId);
    Task<List<AnnouncementCommentDto>> GetCommentsAsync(Guid announcementId, Guid? currentUserId = null);

    // Statistics
    Task<AnnouncementStatisticsDto?> GetStatisticsAsync(Guid announcementId);
    Task<AnnouncementDashboardDto> GetDashboardAsync(Guid societyId);

    // Feed
    Task<AnnouncementListResponseDto> GetFeedAsync(Guid societyId, Guid userId, int page = 1, int pageSize = 20);
}

/// <summary>
/// Service for managing announcements
/// </summary>
public class AnnouncementService : IAnnouncementService
{
    private readonly SocietyManagementDbContext _context;
    private readonly IBlobStorageService _blobStorageService;
    private readonly IPushNotificationService _pushNotificationService;
    private readonly ISmsService _smsService;
    private readonly IEmailService _emailService;
    private readonly ILogger<AnnouncementService> _logger;

    private const string AnnouncementsContainer = "announcements";
    private const string AttachmentsContainer = "announcement-attachments";

    public AnnouncementService(
        SocietyManagementDbContext context,
        IBlobStorageService blobStorageService,
        IPushNotificationService pushNotificationService,
        ISmsService smsService,
        IEmailService emailService,
        ILogger<AnnouncementService> logger)
    {
        _context = context;
        _blobStorageService = blobStorageService;
        _pushNotificationService = pushNotificationService;
        _smsService = smsService;
        _emailService = emailService;
        _logger = logger;
    }

    #region CRUD Operations

    public async Task<AnnouncementResponseDto> CreateAnnouncementAsync(
        Guid societyId, CreateAnnouncementDto dto, Guid userId)
    {
        var response = new AnnouncementResponseDto();

        try
        {
            // Generate announcement number
            var announcementNumber = await GenerateAnnouncementNumberAsync(societyId);

            // Generate summary if not provided
            var summary = dto.Summary ?? GenerateSummaryFromContent(dto.Content);

            // Upload cover image if provided
            string? coverImageUrl = dto.CoverImageUrl;
            if (!string.IsNullOrEmpty(dto.CoverImageBase64))
            {
                coverImageUrl = await UploadImageAsync(dto.CoverImageBase64, $"cover-{announcementNumber}");
            }

            // Determine status
            var status = "Draft";
            DateTime? publishedAt = null;

            if (dto.PublishImmediately)
            {
                status = "Published";
                publishedAt = DateTime.UtcNow;
            }
            else if (dto.ScheduledPublishAt.HasValue && !dto.SaveAsDraft)
            {
                status = "Scheduled";
            }

            // Create announcement
            var announcement = new Announcement
            {
                AnnouncementId = Guid.NewGuid(),
                SocietyId = societyId,
                Title = dto.Title,
                Content = dto.Content,
                Summary = summary,
                AnnouncementType = dto.AnnouncementType,
                Priority = dto.Priority,
                Status = status,
                TargetAudience = dto.TargetAudience,
                TargetBuildingId = dto.TargetBuildingId,
                TargetWingId = dto.TargetWingId,
                CustomTargetUsersJson = dto.CustomTargetUserIds?.Count > 0
                    ? JsonSerializer.Serialize(dto.CustomTargetUserIds)
                    : null,
                CustomTargetUnitsJson = dto.CustomTargetUnitIds?.Count > 0
                    ? JsonSerializer.Serialize(dto.CustomTargetUnitIds)
                    : null,
                ScheduledPublishAt = dto.ScheduledPublishAt,
                PublishedAt = publishedAt,
                ExpiresAt = dto.ExpiresAt,
                CoverImageUrl = coverImageUrl,
                AllowComments = dto.AllowComments,
                AllowReactions = dto.AllowReactions,
                RequireAcknowledgment = dto.RequireAcknowledgment,
                IsPinned = dto.IsPinned,
                PinnedUntil = dto.PinnedUntil,
                SendPushNotification = dto.SendPushNotification,
                SendSms = dto.SendSms,
                SendEmail = dto.SendEmail,
                TagsJson = dto.Tags?.Count > 0 ? JsonSerializer.Serialize(dto.Tags) : null,
                CreatedBy = userId,
                CreatedAt = DateTime.UtcNow,
                PublishedBy = dto.PublishImmediately ? userId : null
            };

            _context.Set<Announcement>().Add(announcement);
            await _context.SaveChangesAsync();

            // Send notifications if published immediately
            if (dto.PublishImmediately)
            {
                var audienceCount = await SendAnnouncementNotificationsAsync(announcement);
                response.NotificationsSent = true;
                response.TargetAudienceCount = audienceCount;
            }

            response.Success = true;
            response.Message = status == "Published"
                ? "Announcement published successfully"
                : status == "Scheduled"
                    ? "Announcement scheduled successfully"
                    : "Announcement saved as draft";
            response.AnnouncementId = announcement.AnnouncementId;
            response.AnnouncementNumber = announcementNumber;
            response.Status = status;
            response.PublishedAt = publishedAt;
            response.ScheduledPublishAt = dto.ScheduledPublishAt;

            _logger.LogInformation("Announcement created: {AnnouncementNumber}, Status: {Status}",
                announcementNumber, status);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating announcement");
            response.Success = false;
            response.Message = "Failed to create announcement";
        }

        return response;
    }

    public async Task<AnnouncementResponseDto> UpdateAnnouncementAsync(
        Guid announcementId, UpdateAnnouncementDto dto, Guid userId)
    {
        var response = new AnnouncementResponseDto { AnnouncementId = announcementId };

        var announcement = await _context.Set<Announcement>()
            .FirstOrDefaultAsync(a => a.AnnouncementId == announcementId && !a.IsDeleted);

        if (announcement == null)
        {
            response.Success = false;
            response.Message = "Announcement not found";
            return response;
        }

        // Only allow editing draft or scheduled announcements
        if (announcement.Status != "Draft" && announcement.Status != "Scheduled")
        {
            response.Success = false;
            response.Message = "Cannot edit published or archived announcements";
            return response;
        }

        // Update fields
        if (!string.IsNullOrEmpty(dto.Title))
            announcement.Title = dto.Title;

        if (!string.IsNullOrEmpty(dto.Content))
        {
            announcement.Content = dto.Content;
            if (string.IsNullOrEmpty(dto.Summary))
                announcement.Summary = GenerateSummaryFromContent(dto.Content);
        }

        if (!string.IsNullOrEmpty(dto.Summary))
            announcement.Summary = dto.Summary;

        if (!string.IsNullOrEmpty(dto.AnnouncementType))
            announcement.AnnouncementType = dto.AnnouncementType;

        if (!string.IsNullOrEmpty(dto.Priority))
            announcement.Priority = dto.Priority;

        if (!string.IsNullOrEmpty(dto.TargetAudience))
            announcement.TargetAudience = dto.TargetAudience;

        if (dto.TargetBuildingId.HasValue)
            announcement.TargetBuildingId = dto.TargetBuildingId;

        if (dto.TargetWingId.HasValue)
            announcement.TargetWingId = dto.TargetWingId;

        if (dto.CustomTargetUserIds != null)
            announcement.CustomTargetUsersJson = JsonSerializer.Serialize(dto.CustomTargetUserIds);

        if (dto.CustomTargetUnitIds != null)
            announcement.CustomTargetUnitsJson = JsonSerializer.Serialize(dto.CustomTargetUnitIds);

        if (dto.ScheduledPublishAt.HasValue)
        {
            announcement.ScheduledPublishAt = dto.ScheduledPublishAt;
            if (announcement.Status == "Draft")
                announcement.Status = "Scheduled";
        }

        if (dto.ExpiresAt.HasValue)
            announcement.ExpiresAt = dto.ExpiresAt;

        // Handle cover image
        if (!string.IsNullOrEmpty(dto.CoverImageBase64))
        {
            announcement.CoverImageUrl = await UploadImageAsync(dto.CoverImageBase64, $"cover-{announcementId}");
        }
        else if (!string.IsNullOrEmpty(dto.CoverImageUrl))
        {
            announcement.CoverImageUrl = dto.CoverImageUrl;
        }

        if (dto.AllowComments.HasValue)
            announcement.AllowComments = dto.AllowComments.Value;

        if (dto.AllowReactions.HasValue)
            announcement.AllowReactions = dto.AllowReactions.Value;

        if (dto.RequireAcknowledgment.HasValue)
            announcement.RequireAcknowledgment = dto.RequireAcknowledgment.Value;

        if (dto.IsPinned.HasValue)
            announcement.IsPinned = dto.IsPinned.Value;

        if (dto.PinnedUntil.HasValue)
            announcement.PinnedUntil = dto.PinnedUntil;

        if (dto.SendPushNotification.HasValue)
            announcement.SendPushNotification = dto.SendPushNotification.Value;

        if (dto.SendSms.HasValue)
            announcement.SendSms = dto.SendSms.Value;

        if (dto.SendEmail.HasValue)
            announcement.SendEmail = dto.SendEmail.Value;

        if (dto.Tags != null)
            announcement.TagsJson = JsonSerializer.Serialize(dto.Tags);

        announcement.UpdatedBy = userId;
        announcement.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        response.Success = true;
        response.Message = "Announcement updated successfully";
        response.Status = announcement.Status;

        return response;
    }

    public async Task<AnnouncementDto?> GetAnnouncementAsync(Guid announcementId, Guid? currentUserId = null)
    {
        var announcement = await _context.Set<Announcement>()
            .Include(a => a.TargetBuilding)
            .Include(a => a.TargetWing)
            .Include(a => a.CreatedByUser)
            .Include(a => a.UpdatedByUser)
            .Include(a => a.PublishedByUser)
            .Include(a => a.Attachments.Where(att => att.DownloadCount >= 0))
            .FirstOrDefaultAsync(a => a.AnnouncementId == announcementId && !a.IsDeleted);

        if (announcement == null)
            return null;

        // Increment view count
        announcement.ViewCount++;
        await _context.SaveChangesAsync();

        // Mark as read if user is logged in
        if (currentUserId.HasValue)
        {
            await MarkAsReadAsync(announcementId, currentUserId.Value);
        }

        return await MapToAnnouncementDtoAsync(announcement, currentUserId);
    }

    public async Task<AnnouncementListResponseDto> GetAnnouncementsAsync(
        Guid societyId, AnnouncementQueryDto query, Guid? currentUserId = null)
    {
        var baseQuery = _context.Set<Announcement>()
            .Include(a => a.CreatedByUser)
            .Include(a => a.Attachments)
            .Where(a => a.SocietyId == societyId && !a.IsDeleted);

        // Apply filters
        if (!string.IsNullOrEmpty(query.Status))
            baseQuery = baseQuery.Where(a => a.Status == query.Status);
        else if (!query.IncludeArchived)
            baseQuery = baseQuery.Where(a => a.Status != "Archived");

        if (!string.IsNullOrEmpty(query.AnnouncementType))
            baseQuery = baseQuery.Where(a => a.AnnouncementType == query.AnnouncementType);

        if (!string.IsNullOrEmpty(query.Priority))
            baseQuery = baseQuery.Where(a => a.Priority == query.Priority);

        if (!string.IsNullOrEmpty(query.TargetAudience))
            baseQuery = baseQuery.Where(a => a.TargetAudience == query.TargetAudience);

        if (query.BuildingId.HasValue)
            baseQuery = baseQuery.Where(a => a.TargetBuildingId == query.BuildingId);

        if (query.WingId.HasValue)
            baseQuery = baseQuery.Where(a => a.TargetWingId == query.WingId);

        if (!string.IsNullOrEmpty(query.SearchTerm))
        {
            var term = query.SearchTerm.ToLower();
            baseQuery = baseQuery.Where(a =>
                a.Title.ToLower().Contains(term) ||
                a.Content.ToLower().Contains(term) ||
                (a.Summary != null && a.Summary.ToLower().Contains(term)));
        }

        if (!string.IsNullOrEmpty(query.Tag))
        {
            baseQuery = baseQuery.Where(a =>
                a.TagsJson != null && a.TagsJson.Contains(query.Tag));
        }

        if (query.FromDate.HasValue)
            baseQuery = baseQuery.Where(a => a.PublishedAt >= query.FromDate || a.CreatedAt >= query.FromDate);

        if (query.ToDate.HasValue)
            baseQuery = baseQuery.Where(a => a.PublishedAt <= query.ToDate || a.CreatedAt <= query.ToDate);

        if (query.IsPinned.HasValue)
            baseQuery = baseQuery.Where(a => a.IsPinned == query.IsPinned);

        if (query.RequiresAcknowledgment.HasValue && query.RequiresAcknowledgment.Value)
            baseQuery = baseQuery.Where(a => a.RequireAcknowledgment);

        // Get total count
        var totalCount = await baseQuery.CountAsync();

        // Apply sorting
        baseQuery = query.SortBy?.ToLower() switch
        {
            "createdat" => query.SortDirection.ToLower() == "asc"
                ? baseQuery.OrderBy(a => a.CreatedAt)
                : baseQuery.OrderByDescending(a => a.CreatedAt),
            "viewcount" => query.SortDirection.ToLower() == "asc"
                ? baseQuery.OrderBy(a => a.ViewCount)
                : baseQuery.OrderByDescending(a => a.ViewCount),
            "reactioncount" => query.SortDirection.ToLower() == "asc"
                ? baseQuery.OrderBy(a => a.ReactionCount)
                : baseQuery.OrderByDescending(a => a.ReactionCount),
            _ => query.SortDirection.ToLower() == "asc"
                ? baseQuery.OrderBy(a => a.IsPinned).ThenBy(a => a.PublishedAt)
                : baseQuery.OrderByDescending(a => a.IsPinned).ThenByDescending(a => a.PublishedAt)
        };

        // Apply pagination
        var announcements = await baseQuery
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .ToListAsync();

        // Get read status for current user
        var readStatuses = new Dictionary<Guid, (bool HasRead, bool HasAcknowledged)>();
        if (currentUserId.HasValue)
        {
            var announcementIds = announcements.Select(a => a.AnnouncementId).ToList();
            var receipts = await _context.Set<AnnouncementReadReceipt>()
                .Where(r => announcementIds.Contains(r.AnnouncementId) && r.UserId == currentUserId)
                .ToListAsync();

            foreach (var receipt in receipts)
            {
                readStatuses[receipt.AnnouncementId] = (true, receipt.Acknowledged);
            }
        }

        // Count unread and pending acknowledgments
        var unreadCount = 0;
        var pendingAckCount = 0;
        if (currentUserId.HasValue)
        {
            var publishedIds = announcements.Where(a => a.Status == "Published").Select(a => a.AnnouncementId).ToList();
            var readIds = readStatuses.Keys.ToList();
            unreadCount = publishedIds.Except(readIds).Count();
            pendingAckCount = announcements
                .Where(a => a.RequireAcknowledgment && readStatuses.TryGetValue(a.AnnouncementId, out var s) && !s.HasAcknowledged)
                .Count();
        }

        var totalPages = (int)Math.Ceiling((double)totalCount / query.PageSize);

        return new AnnouncementListResponseDto
        {
            Announcements = announcements.Select(a => MapToSummaryDto(a, readStatuses.GetValueOrDefault(a.AnnouncementId))).ToList(),
            TotalCount = totalCount,
            Page = query.Page,
            PageSize = query.PageSize,
            TotalPages = totalPages,
            HasNextPage = query.Page < totalPages,
            HasPreviousPage = query.Page > 1,
            UnreadCount = unreadCount,
            PendingAcknowledgmentCount = pendingAckCount
        };
    }

    public async Task<bool> DeleteAnnouncementAsync(Guid announcementId, Guid userId)
    {
        var announcement = await _context.Set<Announcement>()
            .FirstOrDefaultAsync(a => a.AnnouncementId == announcementId && !a.IsDeleted);

        if (announcement == null)
            return false;

        announcement.IsDeleted = true;
        announcement.DeletedAt = DateTime.UtcNow;
        announcement.DeletedBy = userId;

        await _context.SaveChangesAsync();

        _logger.LogInformation("Announcement deleted: {AnnouncementId}", announcementId);
        return true;
    }

    #endregion

    #region Publishing

    public async Task<AnnouncementResponseDto> PublishAnnouncementAsync(
        Guid announcementId, PublishAnnouncementDto dto, Guid userId)
    {
        var response = new AnnouncementResponseDto { AnnouncementId = announcementId };

        var announcement = await _context.Set<Announcement>()
            .FirstOrDefaultAsync(a => a.AnnouncementId == announcementId && !a.IsDeleted);

        if (announcement == null)
        {
            response.Success = false;
            response.Message = "Announcement not found";
            return response;
        }

        if (announcement.Status == "Published")
        {
            response.Success = false;
            response.Message = "Announcement is already published";
            return response;
        }

        if (announcement.Status == "Archived")
        {
            response.Success = false;
            response.Message = "Cannot publish archived announcement";
            return response;
        }

        // Override notification settings if provided
        if (dto.SendPushNotification.HasValue)
            announcement.SendPushNotification = dto.SendPushNotification.Value;
        if (dto.SendSms.HasValue)
            announcement.SendSms = dto.SendSms.Value;
        if (dto.SendEmail.HasValue)
            announcement.SendEmail = dto.SendEmail.Value;

        if (dto.PublishNow)
        {
            announcement.Status = "Published";
            announcement.PublishedAt = DateTime.UtcNow;
            announcement.PublishedBy = userId;
            announcement.ScheduledPublishAt = null;

            await _context.SaveChangesAsync();

            // Send notifications
            var audienceCount = await SendAnnouncementNotificationsAsync(announcement);
            response.NotificationsSent = true;
            response.TargetAudienceCount = audienceCount;
            response.PublishedAt = announcement.PublishedAt;
        }
        else if (dto.NewScheduledTime.HasValue)
        {
            announcement.Status = "Scheduled";
            announcement.ScheduledPublishAt = dto.NewScheduledTime;
            announcement.UpdatedBy = userId;
            announcement.UpdatedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();
            response.ScheduledPublishAt = dto.NewScheduledTime;
        }

        response.Success = true;
        response.Message = dto.PublishNow ? "Announcement published successfully" : "Announcement scheduled";
        response.Status = announcement.Status;

        return response;
    }

    public async Task<AnnouncementResponseDto> ArchiveAnnouncementAsync(Guid announcementId, Guid userId)
    {
        var response = new AnnouncementResponseDto { AnnouncementId = announcementId };

        var announcement = await _context.Set<Announcement>()
            .FirstOrDefaultAsync(a => a.AnnouncementId == announcementId && !a.IsDeleted);

        if (announcement == null)
        {
            response.Success = false;
            response.Message = "Announcement not found";
            return response;
        }

        announcement.Status = "Archived";
        announcement.ArchivedAt = DateTime.UtcNow;
        announcement.ArchivedBy = userId;
        announcement.IsPinned = false;

        await _context.SaveChangesAsync();

        response.Success = true;
        response.Message = "Announcement archived";
        response.Status = "Archived";

        return response;
    }

    public async Task<AnnouncementResponseDto> UnarchiveAnnouncementAsync(Guid announcementId, Guid userId)
    {
        var response = new AnnouncementResponseDto { AnnouncementId = announcementId };

        var announcement = await _context.Set<Announcement>()
            .FirstOrDefaultAsync(a => a.AnnouncementId == announcementId && !a.IsDeleted);

        if (announcement == null)
        {
            response.Success = false;
            response.Message = "Announcement not found";
            return response;
        }

        if (announcement.Status != "Archived")
        {
            response.Success = false;
            response.Message = "Announcement is not archived";
            return response;
        }

        announcement.Status = "Published";
        announcement.ArchivedAt = null;
        announcement.ArchivedBy = null;
        announcement.UpdatedBy = userId;
        announcement.UpdatedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        response.Success = true;
        response.Message = "Announcement restored";
        response.Status = "Published";

        return response;
    }

    #endregion

    #region Attachments

    public async Task<AttachmentUploadResponseDto> AddAttachmentAsync(
        Guid announcementId, AddAnnouncementAttachmentDto dto, Guid userId)
    {
        var response = new AttachmentUploadResponseDto();

        var announcement = await _context.Set<Announcement>()
            .FirstOrDefaultAsync(a => a.AnnouncementId == announcementId && !a.IsDeleted);

        if (announcement == null)
        {
            response.Success = false;
            response.Message = "Announcement not found";
            return response;
        }

        try
        {
            var fileData = Convert.FromBase64String(dto.FileBase64);
            var extension = Path.GetExtension(dto.FileName);
            var blobName = $"{announcementId}/{Guid.NewGuid()}{extension}";

            using var stream = new MemoryStream(fileData);
            var uploadResult = await _blobStorageService.UploadFileAsync(
                AttachmentsContainer, blobName, stream, dto.ContentType ?? "application/octet-stream");

            if (!uploadResult.Success)
            {
                response.Success = false;
                response.Message = "Failed to upload file";
                return response;
            }

            var attachment = new AnnouncementAttachment
            {
                AttachmentId = Guid.NewGuid(),
                AnnouncementId = announcementId,
                FileName = dto.FileName,
                FileExtension = extension,
                ContentType = dto.ContentType,
                FileSizeBytes = fileData.Length,
                FileUrl = uploadResult.FileUrl ?? string.Empty,
                BlobContainer = AttachmentsContainer,
                BlobName = blobName,
                DisplayOrder = dto.DisplayOrder,
                Description = dto.Description,
                UploadedAt = DateTime.UtcNow,
                UploadedBy = userId
            };

            _context.Set<AnnouncementAttachment>().Add(attachment);
            await _context.SaveChangesAsync();

            response.Success = true;
            response.Message = "Attachment uploaded successfully";
            response.AttachmentId = attachment.AttachmentId;
            response.FileUrl = attachment.FileUrl;
            response.FileSizeBytes = attachment.FileSizeBytes;

            _logger.LogInformation("Attachment uploaded for announcement {AnnouncementId}: {FileName}",
                announcementId, dto.FileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading attachment");
            response.Success = false;
            response.Message = "Failed to upload attachment";
        }

        return response;
    }

    public async Task<bool> RemoveAttachmentAsync(Guid attachmentId, Guid userId)
    {
        var attachment = await _context.Set<AnnouncementAttachment>()
            .FirstOrDefaultAsync(a => a.AttachmentId == attachmentId);

        if (attachment == null)
            return false;

        // Delete from blob storage
        if (!string.IsNullOrEmpty(attachment.BlobContainer) && !string.IsNullOrEmpty(attachment.BlobName))
        {
            await _blobStorageService.DeleteFileAsync(attachment.BlobContainer, attachment.BlobName);
        }

        _context.Set<AnnouncementAttachment>().Remove(attachment);
        await _context.SaveChangesAsync();

        return true;
    }

    public async Task<List<AnnouncementAttachmentDto>> GetAttachmentsAsync(Guid announcementId)
    {
        var attachments = await _context.Set<AnnouncementAttachment>()
            .Where(a => a.AnnouncementId == announcementId)
            .OrderBy(a => a.DisplayOrder)
            .ToListAsync();

        return attachments.Select(a => new AnnouncementAttachmentDto
        {
            AttachmentId = a.AttachmentId,
            FileName = a.FileName,
            FileExtension = a.FileExtension,
            ContentType = a.ContentType,
            FileSizeBytes = a.FileSizeBytes,
            FileSizeFormatted = FormatFileSize(a.FileSizeBytes),
            FileUrl = a.FileUrl,
            ThumbnailUrl = a.ThumbnailUrl,
            Description = a.Description,
            DisplayOrder = a.DisplayOrder,
            DownloadCount = a.DownloadCount,
            UploadedAt = a.UploadedAt
        }).ToList();
    }

    #endregion

    #region Interactions

    public async Task<bool> MarkAsReadAsync(Guid announcementId, Guid userId, int? readDurationSeconds = null)
    {
        var existing = await _context.Set<AnnouncementReadReceipt>()
            .FirstOrDefaultAsync(r => r.AnnouncementId == announcementId && r.UserId == userId);

        if (existing != null)
        {
            // Update read duration if provided
            if (readDurationSeconds.HasValue)
            {
                existing.ReadDurationSeconds = (existing.ReadDurationSeconds ?? 0) + readDurationSeconds.Value;
            }
        }
        else
        {
            var receipt = new AnnouncementReadReceipt
            {
                ReadReceiptId = Guid.NewGuid(),
                AnnouncementId = announcementId,
                UserId = userId,
                ReadAt = DateTime.UtcNow,
                ReadDurationSeconds = readDurationSeconds
            };
            _context.Set<AnnouncementReadReceipt>().Add(receipt);
        }

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> AcknowledgeAsync(Guid announcementId, Guid userId, AcknowledgeAnnouncementDto? dto = null)
    {
        var receipt = await _context.Set<AnnouncementReadReceipt>()
            .FirstOrDefaultAsync(r => r.AnnouncementId == announcementId && r.UserId == userId);

        if (receipt == null)
        {
            receipt = new AnnouncementReadReceipt
            {
                ReadReceiptId = Guid.NewGuid(),
                AnnouncementId = announcementId,
                UserId = userId,
                ReadAt = DateTime.UtcNow
            };
            _context.Set<AnnouncementReadReceipt>().Add(receipt);
        }

        receipt.Acknowledged = true;
        receipt.AcknowledgedAt = DateTime.UtcNow;

        // Update acknowledgment count
        var announcement = await _context.Set<Announcement>()
            .FirstOrDefaultAsync(a => a.AnnouncementId == announcementId);

        if (announcement != null)
        {
            announcement.AcknowledgmentCount++;
        }

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> ReactAsync(Guid announcementId, Guid userId, ReactToAnnouncementDto dto)
    {
        var existing = await _context.Set<AnnouncementReaction>()
            .FirstOrDefaultAsync(r => r.AnnouncementId == announcementId && r.UserId == userId);

        if (existing != null)
        {
            // Update reaction type
            existing.ReactionType = dto.ReactionType;
            existing.ReactedAt = DateTime.UtcNow;
        }
        else
        {
            var reaction = new AnnouncementReaction
            {
                ReactionId = Guid.NewGuid(),
                AnnouncementId = announcementId,
                UserId = userId,
                ReactionType = dto.ReactionType,
                ReactedAt = DateTime.UtcNow
            };
            _context.Set<AnnouncementReaction>().Add(reaction);

            // Update reaction count
            var announcement = await _context.Set<Announcement>()
                .FirstOrDefaultAsync(a => a.AnnouncementId == announcementId);

            if (announcement != null)
            {
                announcement.ReactionCount++;
            }
        }

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<bool> RemoveReactionAsync(Guid announcementId, Guid userId)
    {
        var reaction = await _context.Set<AnnouncementReaction>()
            .FirstOrDefaultAsync(r => r.AnnouncementId == announcementId && r.UserId == userId);

        if (reaction == null)
            return false;

        _context.Set<AnnouncementReaction>().Remove(reaction);

        // Update reaction count
        var announcement = await _context.Set<Announcement>()
            .FirstOrDefaultAsync(a => a.AnnouncementId == announcementId);

        if (announcement != null && announcement.ReactionCount > 0)
        {
            announcement.ReactionCount--;
        }

        await _context.SaveChangesAsync();
        return true;
    }

    #endregion

    #region Comments

    public async Task<AnnouncementCommentDto?> AddCommentAsync(
        Guid announcementId, AddAnnouncementCommentDto dto, Guid userId)
    {
        var announcement = await _context.Set<Announcement>()
            .FirstOrDefaultAsync(a => a.AnnouncementId == announcementId && !a.IsDeleted);

        if (announcement == null || !announcement.AllowComments)
            return null;

        var comment = new AnnouncementComment
        {
            CommentId = Guid.NewGuid(),
            AnnouncementId = announcementId,
            UserId = userId,
            ParentCommentId = dto.ParentCommentId,
            Content = dto.Content,
            CreatedAt = DateTime.UtcNow
        };

        _context.Set<AnnouncementComment>().Add(comment);

        // Update counts
        announcement.CommentCount++;

        if (dto.ParentCommentId.HasValue)
        {
            var parent = await _context.Set<AnnouncementComment>()
                .FirstOrDefaultAsync(c => c.CommentId == dto.ParentCommentId);
            if (parent != null)
            {
                parent.ReplyCount++;
            }
        }

        await _context.SaveChangesAsync();

        var user = await _context.Users.FirstOrDefaultAsync(u => u.UserId == userId);

        return new AnnouncementCommentDto
        {
            CommentId = comment.CommentId,
            UserId = comment.UserId,
            UserName = user?.FullName ?? "Unknown",
            UserPhotoUrl = user?.ProfilePhotoUrl,
            Content = comment.Content,
            ParentCommentId = comment.ParentCommentId,
            CreatedAt = comment.CreatedAt
        };
    }

    public async Task<bool> DeleteCommentAsync(Guid commentId, Guid userId)
    {
        var comment = await _context.Set<AnnouncementComment>()
            .FirstOrDefaultAsync(c => c.CommentId == commentId);

        if (comment == null)
            return false;

        // Only author can delete
        if (comment.UserId != userId)
            return false;

        comment.IsDeleted = true;
        comment.DeletedAt = DateTime.UtcNow;

        // Update counts
        var announcement = await _context.Set<Announcement>()
            .FirstOrDefaultAsync(a => a.AnnouncementId == comment.AnnouncementId);

        if (announcement != null && announcement.CommentCount > 0)
        {
            announcement.CommentCount--;
        }

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<List<AnnouncementCommentDto>> GetCommentsAsync(Guid announcementId, Guid? currentUserId = null)
    {
        var comments = await _context.Set<AnnouncementComment>()
            .Include(c => c.User)
            .Where(c => c.AnnouncementId == announcementId && !c.IsDeleted && c.ParentCommentId == null)
            .OrderByDescending(c => c.CreatedAt)
            .ToListAsync();

        var result = new List<AnnouncementCommentDto>();

        foreach (var comment in comments)
        {
            var dto = await MapToCommentDtoAsync(comment, currentUserId);
            result.Add(dto);
        }

        return result;
    }

    #endregion

    #region Statistics

    public async Task<AnnouncementStatisticsDto?> GetStatisticsAsync(Guid announcementId)
    {
        var announcement = await _context.Set<Announcement>()
            .FirstOrDefaultAsync(a => a.AnnouncementId == announcementId && !a.IsDeleted);

        if (announcement == null)
            return null;

        var targetAudienceCount = await GetTargetAudienceCountAsync(announcement);

        var reactions = await _context.Set<AnnouncementReaction>()
            .Where(r => r.AnnouncementId == announcementId)
            .GroupBy(r => r.ReactionType)
            .Select(g => new { Type = g.Key, Count = g.Count() })
            .ToListAsync();

        var readReceipts = await _context.Set<AnnouncementReadReceipt>()
            .Include(r => r.User)
            .Where(r => r.AnnouncementId == announcementId)
            .OrderByDescending(r => r.ReadAt)
            .ToListAsync();

        var avgReadTime = readReceipts.Where(r => r.ReadDurationSeconds.HasValue)
            .Select(r => r.ReadDurationSeconds!.Value)
            .DefaultIfEmpty(0)
            .Average();

        var totalDownloads = await _context.Set<AnnouncementAttachment>()
            .Where(a => a.AnnouncementId == announcementId)
            .SumAsync(a => a.DownloadCount);

        // Get pending acknowledgers
        var acknowledgedUserIds = readReceipts.Where(r => r.Acknowledged).Select(r => r.UserId).ToList();
        var pendingAcknowledgers = new List<PendingAcknowledgerDto>();

        if (announcement.RequireAcknowledgment)
        {
            var allTargetUsers = await GetTargetUsersAsync(announcement);
            pendingAcknowledgers = allTargetUsers
                .Where(u => !acknowledgedUserIds.Contains(u.UserId))
                .Take(50)
                .Select(u => new PendingAcknowledgerDto
                {
                    UserId = u.UserId,
                    UserName = u.FullName,
                    Mobile = u.Mobile,
                    Email = u.Email
                })
                .ToList();
        }

        return new AnnouncementStatisticsDto
        {
            AnnouncementId = announcementId,
            Title = announcement.Title,
            TotalTargetAudience = targetAudienceCount,
            ViewCount = announcement.ViewCount,
            ViewPercentage = targetAudienceCount > 0
                ? Math.Round((double)readReceipts.Count / targetAudienceCount * 100, 1)
                : 0,
            UniqueViewers = readReceipts.Count,
            ReactionCount = announcement.ReactionCount,
            ReactionsByType = reactions.ToDictionary(r => r.Type, r => r.Count),
            CommentCount = announcement.CommentCount,
            AcknowledgmentCount = announcement.AcknowledgmentCount,
            AcknowledgmentPercentage = targetAudienceCount > 0
                ? Math.Round((double)announcement.AcknowledgmentCount / targetAudienceCount * 100, 1)
                : 0,
            AttachmentDownloads = totalDownloads,
            AverageReadTimeSeconds = Math.Round(avgReadTime, 1),
            RecentViewers = readReceipts.Take(20).Select(r => new ViewerDto
            {
                UserId = r.UserId,
                UserName = r.User?.FullName ?? "Unknown",
                ReadAt = r.ReadAt,
                Acknowledged = r.Acknowledged
            }).ToList(),
            PendingAcknowledgers = pendingAcknowledgers
        };
    }

    public async Task<AnnouncementDashboardDto> GetDashboardAsync(Guid societyId)
    {
        var announcements = await _context.Set<Announcement>()
            .Where(a => a.SocietyId == societyId && !a.IsDeleted)
            .ToListAsync();

        var thisMonth = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1);

        var dashboard = new AnnouncementDashboardDto
        {
            TotalAnnouncements = announcements.Count,
            DraftCount = announcements.Count(a => a.Status == "Draft"),
            ScheduledCount = announcements.Count(a => a.Status == "Scheduled"),
            PublishedCount = announcements.Count(a => a.Status == "Published"),
            ArchivedCount = announcements.Count(a => a.Status == "Archived"),
            ThisMonthCount = announcements.Count(a => a.CreatedAt >= thisMonth),
            ByType = announcements.GroupBy(a => a.AnnouncementType).ToDictionary(g => g.Key, g => g.Count()),
            ByPriority = announcements.GroupBy(a => a.Priority).ToDictionary(g => g.Key, g => g.Count())
        };

        // Recent announcements
        dashboard.RecentAnnouncements = announcements
            .Where(a => a.Status == "Published")
            .OrderByDescending(a => a.PublishedAt)
            .Take(5)
            .Select(a => MapToSummaryDto(a, (false, false)))
            .ToList();

        // Upcoming scheduled
        dashboard.UpcomingScheduled = announcements
            .Where(a => a.Status == "Scheduled" && a.ScheduledPublishAt > DateTime.UtcNow)
            .OrderBy(a => a.ScheduledPublishAt)
            .Take(5)
            .Select(a => MapToSummaryDto(a, (false, false)))
            .ToList();

        return dashboard;
    }

    #endregion

    #region Feed

    public async Task<AnnouncementListResponseDto> GetFeedAsync(
        Guid societyId, Guid userId, int page = 1, int pageSize = 20)
    {
        // Get user's unit and building info for filtering
        var userUnit = await _context.UnitMembers
            .Include(um => um.Unit)
            .FirstOrDefaultAsync(um => um.UserId == userId && um.IsActive);

        var baseQuery = _context.Set<Announcement>()
            .Include(a => a.CreatedByUser)
            .Include(a => a.Attachments)
            .Where(a => a.SocietyId == societyId &&
                       !a.IsDeleted &&
                       a.Status == "Published" &&
                       (a.ExpiresAt == null || a.ExpiresAt > DateTime.UtcNow));

        // Filter by audience
        baseQuery = baseQuery.Where(a =>
            a.TargetAudience == "All" ||
            (a.TargetAudience == "Building" && userUnit != null && a.TargetBuildingId == userUnit.Unit!.BuildingId) ||
            (a.TargetAudience == "Wing" && userUnit != null && a.TargetWingId == userUnit.Unit!.WingId) ||
            (a.TargetAudience == "Custom" &&
                (a.CustomTargetUsersJson != null && a.CustomTargetUsersJson.Contains(userId.ToString())) ||
                (a.CustomTargetUnitsJson != null && userUnit != null && a.CustomTargetUnitsJson.Contains(userUnit.UnitId.ToString()))));

        var totalCount = await baseQuery.CountAsync();

        var announcements = await baseQuery
            .OrderByDescending(a => a.IsPinned)
            .ThenByDescending(a => a.PublishedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        // Get read statuses
        var announcementIds = announcements.Select(a => a.AnnouncementId).ToList();
        var receipts = await _context.Set<AnnouncementReadReceipt>()
            .Where(r => announcementIds.Contains(r.AnnouncementId) && r.UserId == userId)
            .ToListAsync();

        var readStatuses = receipts.ToDictionary(r => r.AnnouncementId, r => (true, r.Acknowledged));

        var unreadCount = announcementIds.Except(readStatuses.Keys).Count();
        var pendingAckCount = announcements
            .Where(a => a.RequireAcknowledgment && (!readStatuses.TryGetValue(a.AnnouncementId, out var s) || !s.Item2))
            .Count();

        var totalPages = (int)Math.Ceiling((double)totalCount / pageSize);

        return new AnnouncementListResponseDto
        {
            Announcements = announcements.Select(a => MapToSummaryDto(a, readStatuses.GetValueOrDefault(a.AnnouncementId))).ToList(),
            TotalCount = totalCount,
            Page = page,
            PageSize = pageSize,
            TotalPages = totalPages,
            HasNextPage = page < totalPages,
            HasPreviousPage = page > 1,
            UnreadCount = unreadCount,
            PendingAcknowledgmentCount = pendingAckCount
        };
    }

    #endregion

    #region Private Methods

    private async Task<string> GenerateAnnouncementNumberAsync(Guid societyId)
    {
        var year = DateTime.UtcNow.Year;

        var sequence = await _context.Set<AnnouncementSequence>()
            .FirstOrDefaultAsync(s => s.SocietyId == societyId && s.Year == year);

        if (sequence == null)
        {
            sequence = new AnnouncementSequence
            {
                SequenceId = Guid.NewGuid(),
                SocietyId = societyId,
                Year = year,
                LastSequence = 0,
                Prefix = "ANN"
            };
            _context.Set<AnnouncementSequence>().Add(sequence);
        }

        sequence.LastSequence++;
        await _context.SaveChangesAsync();

        return $"{sequence.Prefix ?? "ANN"}-{year}-{sequence.LastSequence:D4}";
    }

    private static string GenerateSummaryFromContent(string htmlContent, int maxLength = 200)
    {
        // Remove HTML tags
        var text = Regex.Replace(htmlContent, "<[^>]*>", " ");
        // Remove extra whitespace
        text = Regex.Replace(text, @"\s+", " ").Trim();
        // Truncate
        if (text.Length > maxLength)
        {
            text = text[..maxLength].TrimEnd() + "...";
        }
        return text;
    }

    private async Task<string?> UploadImageAsync(string base64Image, string identifier)
    {
        try
        {
            var imageData = Convert.FromBase64String(base64Image);
            var fileName = $"{identifier}-{DateTime.UtcNow:yyyyMMddHHmmss}.jpg";
            using var stream = new MemoryStream(imageData);
            var result = await _blobStorageService.UploadFileAsync(
                AnnouncementsContainer, fileName, stream, "image/jpeg");
            return result.Success ? result.FileUrl : null;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to upload announcement image");
            return null;
        }
    }

    private async Task<int> SendAnnouncementNotificationsAsync(Announcement announcement)
    {
        var targetUsers = await GetTargetUsersAsync(announcement);
        var audienceCount = targetUsers.Count;

        if (audienceCount == 0)
            return 0;

        // Build notification message
        var title = announcement.Priority == "Urgent" || announcement.Priority == "High"
            ? $"🔔 {announcement.Title}"
            : $"📢 {announcement.Title}";

        var body = announcement.Summary ?? GenerateSummaryFromContent(announcement.Content, 150);

        // Send push notifications
        if (announcement.SendPushNotification)
        {
            var payload = new PushNotificationPayload
            {
                Title = title,
                Body = body,
                ImageUrl = announcement.CoverImageUrl,
                DeepLink = $"/announcements/{announcement.AnnouncementId}",
                NotificationType = "Announcement",
                ChannelId = "announcements",
                Priority = announcement.Priority == "Urgent" || announcement.Priority == "High"
                    ? PushNotificationPriority.High
                    : PushNotificationPriority.Normal,
                Data = new Dictionary<string, string>
                {
                    ["announcementId"] = announcement.AnnouncementId.ToString(),
                    ["type"] = announcement.AnnouncementType,
                    ["priority"] = announcement.Priority
                }
            };

            var userIds = targetUsers.Select(u => u.UserId).ToList();
            await _pushNotificationService.SendToUsersAsync(userIds, payload);
        }

        // Send SMS for urgent announcements
        if (announcement.SendSms && (announcement.Priority == "Urgent" || announcement.Priority == "High"))
        {
            foreach (var user in targetUsers.Where(u => !string.IsNullOrEmpty(u.Mobile)))
            {
                try
                {
                    var smsMessage = $"{title}\n{body}";
                    await _smsService.SendSmsAsync(user.Mobile!, smsMessage);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to send SMS to {Mobile}", user.Mobile);
                }
            }
        }

        // Send emails
        if (announcement.SendEmail)
        {
            foreach (var user in targetUsers.Where(u => !string.IsNullOrEmpty(u.Email)))
            {
                try
                {
                    await _emailService.SendEmailAsync(user.Email!, title, announcement.Content);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Failed to send email to {Email}", user.Email);
                }
            }
        }

        // Log notifications
        foreach (var user in targetUsers)
        {
            var notificationLog = new NotificationLog
            {
                NotificationId = Guid.NewGuid(),
                SocietyId = announcement.SocietyId,
                UserId = user.UserId,
                NotificationType = "Announcement",
                EntityType = "Announcement",
                EntityId = announcement.AnnouncementId,
                Title = title,
                Body = body,
                DeepLink = $"/announcements/{announcement.AnnouncementId}",
                PushSent = announcement.SendPushNotification,
                PushSentAt = announcement.SendPushNotification ? DateTime.UtcNow : null,
                SmsSent = announcement.SendSms && !string.IsNullOrEmpty(user.Mobile),
                EmailSent = announcement.SendEmail && !string.IsNullOrEmpty(user.Email),
                CreatedAt = DateTime.UtcNow
            };
            _context.Set<NotificationLog>().Add(notificationLog);
        }

        await _context.SaveChangesAsync();

        _logger.LogInformation("Sent announcement notifications to {Count} users", audienceCount);
        return audienceCount;
    }

    private async Task<List<User>> GetTargetUsersAsync(Announcement announcement)
    {
        IQueryable<User> query = _context.Users.Where(u => u.Status == 1);

        switch (announcement.TargetAudience)
        {
            case "All":
                query = query.Where(u => u.SocietyId == announcement.SocietyId);
                break;

            case "Owners":
                var ownerUnitIds = await _context.Units
                    .Where(u => u.SocietyId == announcement.SocietyId && u.PrimaryOwnerId != null)
                    .Select(u => u.PrimaryOwnerId!.Value)
                    .ToListAsync();
                query = query.Where(u => ownerUnitIds.Contains(u.UserId));
                break;

            case "Tenants":
                var tenantUnitIds = await _context.Units
                    .Where(u => u.SocietyId == announcement.SocietyId && u.CurrentTenantId != null)
                    .Select(u => u.CurrentTenantId!.Value)
                    .ToListAsync();
                query = query.Where(u => tenantUnitIds.Contains(u.UserId));
                break;

            case "Committee":
                query = query.Where(u => u.SocietyId == announcement.SocietyId &&
                    u.UserRoles.Any(ur => ur.Role != null &&
                        (ur.Role.Name.Contains("Committee") || ur.Role.Name.Contains("Admin"))));
                break;

            case "Building":
                if (announcement.TargetBuildingId.HasValue)
                {
                    var buildingUserIds = await _context.UnitMembers
                        .Include(um => um.Unit)
                        .Where(um => um.Unit!.BuildingId == announcement.TargetBuildingId && um.IsActive)
                        .Select(um => um.UserId)
                        .Distinct()
                        .ToListAsync();
                    query = query.Where(u => buildingUserIds.Contains(u.UserId));
                }
                break;

            case "Wing":
                if (announcement.TargetWingId.HasValue)
                {
                    var wingUserIds = await _context.UnitMembers
                        .Include(um => um.Unit)
                        .Where(um => um.Unit!.WingId == announcement.TargetWingId && um.IsActive)
                        .Select(um => um.UserId)
                        .Distinct()
                        .ToListAsync();
                    query = query.Where(u => wingUserIds.Contains(u.UserId));
                }
                break;

            case "Custom":
                var customUserIds = new List<Guid>();
                if (!string.IsNullOrEmpty(announcement.CustomTargetUsersJson))
                {
                    customUserIds = JsonSerializer.Deserialize<List<Guid>>(announcement.CustomTargetUsersJson) ?? [];
                }
                if (!string.IsNullOrEmpty(announcement.CustomTargetUnitsJson))
                {
                    var unitIds = JsonSerializer.Deserialize<List<Guid>>(announcement.CustomTargetUnitsJson) ?? [];
                    var unitUserIds = await _context.UnitMembers
                        .Where(um => unitIds.Contains(um.UnitId) && um.IsActive)
                        .Select(um => um.UserId)
                        .ToListAsync();
                    customUserIds.AddRange(unitUserIds);
                }
                query = query.Where(u => customUserIds.Contains(u.UserId));
                break;
        }

        return await query.ToListAsync();
    }

    private async Task<int> GetTargetAudienceCountAsync(Announcement announcement)
    {
        var users = await GetTargetUsersAsync(announcement);
        return users.Count;
    }

    private async Task<AnnouncementDto> MapToAnnouncementDtoAsync(Announcement announcement, Guid? currentUserId)
    {
        var tags = !string.IsNullOrEmpty(announcement.TagsJson)
            ? JsonSerializer.Deserialize<List<string>>(announcement.TagsJson) ?? []
            : [];

        var dto = new AnnouncementDto
        {
            AnnouncementId = announcement.AnnouncementId,
            Title = announcement.Title,
            Content = announcement.Content,
            Summary = announcement.Summary,
            AnnouncementType = announcement.AnnouncementType,
            Priority = announcement.Priority,
            Status = announcement.Status,
            TargetAudience = announcement.TargetAudience,
            TargetBuildingId = announcement.TargetBuildingId,
            TargetBuildingName = announcement.TargetBuilding?.Name,
            TargetWingId = announcement.TargetWingId,
            TargetWingName = announcement.TargetWing?.Name,
            ScheduledPublishAt = announcement.ScheduledPublishAt,
            PublishedAt = announcement.PublishedAt,
            ExpiresAt = announcement.ExpiresAt,
            CoverImageUrl = announcement.CoverImageUrl,
            AllowComments = announcement.AllowComments,
            AllowReactions = announcement.AllowReactions,
            RequireAcknowledgment = announcement.RequireAcknowledgment,
            IsPinned = announcement.IsPinned,
            PinnedUntil = announcement.PinnedUntil,
            SendPushNotification = announcement.SendPushNotification,
            SendSms = announcement.SendSms,
            SendEmail = announcement.SendEmail,
            ViewCount = announcement.ViewCount,
            ReactionCount = announcement.ReactionCount,
            CommentCount = announcement.CommentCount,
            AcknowledgmentCount = announcement.AcknowledgmentCount,
            Tags = tags,
            Attachments = announcement.Attachments.Select(a => new AnnouncementAttachmentDto
            {
                AttachmentId = a.AttachmentId,
                FileName = a.FileName,
                FileExtension = a.FileExtension,
                ContentType = a.ContentType,
                FileSizeBytes = a.FileSizeBytes,
                FileSizeFormatted = FormatFileSize(a.FileSizeBytes),
                FileUrl = a.FileUrl,
                ThumbnailUrl = a.ThumbnailUrl,
                Description = a.Description,
                DisplayOrder = a.DisplayOrder,
                DownloadCount = a.DownloadCount,
                UploadedAt = a.UploadedAt
            }).ToList(),
            CreatedByName = announcement.CreatedByUser?.FullName,
            CreatedAt = announcement.CreatedAt,
            UpdatedByName = announcement.UpdatedByUser?.FullName,
            UpdatedAt = announcement.UpdatedAt,
            PublishedByName = announcement.PublishedByUser?.FullName
        };

        // Get current user's read status
        if (currentUserId.HasValue)
        {
            var receipt = await _context.Set<AnnouncementReadReceipt>()
                .FirstOrDefaultAsync(r => r.AnnouncementId == announcement.AnnouncementId && r.UserId == currentUserId);

            if (receipt != null)
            {
                dto.HasRead = true;
                dto.ReadAt = receipt.ReadAt;
                dto.HasAcknowledged = receipt.Acknowledged;
            }

            var reaction = await _context.Set<AnnouncementReaction>()
                .FirstOrDefaultAsync(r => r.AnnouncementId == announcement.AnnouncementId && r.UserId == currentUserId);

            dto.UserReaction = reaction?.ReactionType;
        }

        return dto;
    }

    private static AnnouncementSummaryDto MapToSummaryDto(Announcement announcement, (bool HasRead, bool HasAcknowledged) readStatus)
    {
        return new AnnouncementSummaryDto
        {
            AnnouncementId = announcement.AnnouncementId,
            Title = announcement.Title,
            Summary = announcement.Summary,
            AnnouncementType = announcement.AnnouncementType,
            Priority = announcement.Priority,
            Status = announcement.Status,
            TargetAudience = announcement.TargetAudience,
            CoverImageUrl = announcement.CoverImageUrl,
            IsPinned = announcement.IsPinned,
            PublishedAt = announcement.PublishedAt,
            ExpiresAt = announcement.ExpiresAt,
            ViewCount = announcement.ViewCount,
            ReactionCount = announcement.ReactionCount,
            CommentCount = announcement.CommentCount,
            HasAttachments = announcement.Attachments.Count > 0,
            AttachmentCount = announcement.Attachments.Count,
            CreatedByName = announcement.CreatedByUser?.FullName,
            CreatedAt = announcement.CreatedAt,
            HasRead = readStatus.HasRead,
            HasAcknowledged = readStatus.HasAcknowledged
        };
    }

    private async Task<AnnouncementCommentDto> MapToCommentDtoAsync(AnnouncementComment comment, Guid? currentUserId)
    {
        var dto = new AnnouncementCommentDto
        {
            CommentId = comment.CommentId,
            UserId = comment.UserId,
            UserName = comment.User?.FullName ?? "Unknown",
            UserPhotoUrl = comment.User?.ProfilePhotoUrl,
            Content = comment.Content,
            ParentCommentId = comment.ParentCommentId,
            LikeCount = comment.LikeCount,
            ReplyCount = comment.ReplyCount,
            IsEdited = comment.IsEdited,
            EditedAt = comment.EditedAt,
            CreatedAt = comment.CreatedAt
        };

        // Get replies
        var replies = await _context.Set<AnnouncementComment>()
            .Include(c => c.User)
            .Where(c => c.ParentCommentId == comment.CommentId && !c.IsDeleted)
            .OrderBy(c => c.CreatedAt)
            .ToListAsync();

        foreach (var reply in replies)
        {
            dto.Replies.Add(new AnnouncementCommentDto
            {
                CommentId = reply.CommentId,
                UserId = reply.UserId,
                UserName = reply.User?.FullName ?? "Unknown",
                UserPhotoUrl = reply.User?.ProfilePhotoUrl,
                Content = reply.Content,
                ParentCommentId = reply.ParentCommentId,
                LikeCount = reply.LikeCount,
                IsEdited = reply.IsEdited,
                EditedAt = reply.EditedAt,
                CreatedAt = reply.CreatedAt
            });
        }

        return dto;
    }

    private static string FormatFileSize(long bytes)
    {
        string[] sizes = ["B", "KB", "MB", "GB"];
        int order = 0;
        double size = bytes;
        while (size >= 1024 && order < sizes.Length - 1)
        {
            order++;
            size /= 1024;
        }
        return $"{size:0.##} {sizes[order]}";
    }

    #endregion
}
