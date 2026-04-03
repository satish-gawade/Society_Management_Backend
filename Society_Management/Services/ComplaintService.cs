using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Society_Management.Data;
using Society_Management.Models.Configuration;
using Society_Management.Models.DTOs.Complaint;
using Society_Management.Models.Entities;

namespace Society_Management.Services;

/// <summary>
/// Interface for complaint management service
/// </summary>
public interface IComplaintService
{
    // Complaint CRUD
    Task<CreateComplaintResponseDto> CreateComplaintAsync(Guid societyId, CreateComplaintWithAttachmentsDto dto, Guid userId);
    Task<ComplaintDto?> GetComplaintAsync(Guid complaintId, Guid userId, bool includeDetails = true);
    Task<ComplaintDto?> UpdateComplaintAsync(Guid complaintId, UpdateComplaintDto dto, Guid userId);
    Task<bool> DeleteComplaintAsync(Guid complaintId, Guid userId);

    // Status management
    Task<ComplaintDto?> UpdateStatusAsync(Guid complaintId, UpdateComplaintStatusDto dto, Guid userId);
    Task<AssignmentResponseDto> AssignComplaintAsync(Guid complaintId, AssignComplaintDto dto, Guid userId);
    Task<BulkAssignmentResponseDto> BulkAssignComplaintsAsync(BulkAssignComplaintsDto dto, Guid userId);
    Task<ComplaintDto?> UnassignComplaintAsync(Guid complaintId, string? reason, Guid userId);
    Task<ComplaintDto?> EscalateComplaintAsync(Guid complaintId, EscalateComplaintDto dto, Guid userId);
    Task<ComplaintDto?> ProvideFeedbackAsync(Guid complaintId, ComplaintFeedbackDto dto, Guid userId);

    // Closure and feedback
    Task<ClosureConfirmationResponseDto> ConfirmClosureAsync(Guid complaintId, ConfirmClosureDto dto, Guid userId);
    Task<AutoClosePreviewDto> GetAutoClosePreviewAsync(Guid societyId);
    Task<int> ProcessAutoCloseComplaintsAsync(Guid? societyId = null);
    Task<int> SendAutoCloseRemindersAsync(Guid? societyId = null);
    Task<QualityOfServiceDto> GetQualityOfServiceMetricsAsync(Guid societyId, DateTime? fromDate, DateTime? toDate);

    // Assignment workload
    Task<List<AssigneeWorkloadDto>> GetStaffWorkloadAsync(Guid societyId);
    Task<List<VendorWorkloadDto>> GetVendorWorkloadAsync(Guid societyId);

    // Comments
    Task<ComplaintCommentDto?> AddCommentAsync(Guid complaintId, AddComplaintCommentDto dto, Guid userId);
    Task<ComplaintCommentDto?> UpdateCommentAsync(Guid commentId, UpdateComplaintCommentDto dto, Guid userId);
    Task<bool> DeleteCommentAsync(Guid commentId, Guid userId);

    // Enhanced Comments with mentions and reactions
    Task<EnhancedCommentDto?> AddCommentWithMentionsAsync(Guid complaintId, AddCommentWithMentionsDto dto, Guid userId);
    Task<CommentThreadDto> GetCommentThreadAsync(Guid complaintId, Guid userId, int page = 1, int pageSize = 20);
    Task<bool> AddReactionAsync(Guid commentId, AddReactionDto dto, Guid userId);
    Task<bool> RemoveReactionAsync(Guid commentId, string reactionType, Guid userId);
    Task<MarkCommentsReadResponseDto> MarkCommentsReadAsync(Guid complaintId, MarkCommentsReadDto dto, Guid userId);
    Task<List<MentionableUserDto>> GetMentionableUsersAsync(Guid complaintId, string? searchTerm);
    Task<UnreadMentionsDto> GetUnreadMentionsAsync(Guid userId);

    // Activity Log
    Task<ActivityLogSearchResultDto> GetActivityLogsAsync(ActivityLogSearchDto searchDto, Guid userId);
    Task<ActivityFeedDto> GetActivityFeedAsync(Guid complaintId, Guid userId, int maxItems = 50);

    // Attachments
    Task<ComplaintAttachmentDto?> AddAttachmentAsync(Guid complaintId, ComplaintAttachmentUploadDto dto, Guid userId);
    Task<bool> DeleteAttachmentAsync(Guid attachmentId, Guid userId);

    // Search and list
    Task<ComplaintSearchResultDto> SearchComplaintsAsync(ComplaintSearchDto searchDto, Guid userId);
    Task<List<ComplaintSummaryDto>> GetMyComplaintsAsync(Guid societyId, Guid userId);
    Task<List<ComplaintSummaryDto>> GetAssignedComplaintsAsync(Guid societyId, Guid userId);

    // Categories
    Task<ComplaintCategoryDto?> CreateCategoryAsync(Guid societyId, CreateComplaintCategoryDto dto, Guid userId);
    Task<ComplaintCategoryDto?> UpdateCategoryAsync(Guid categoryId, UpdateComplaintCategoryDto dto, Guid userId);
    Task<List<ComplaintCategoryDto>> GetCategoriesAsync(Guid societyId, bool includeInactive = false);
    Task<bool> DeleteCategoryAsync(Guid categoryId, Guid userId);

    // Statistics
    Task<ComplaintStatisticsDto> GetStatisticsAsync(Guid societyId, DateTime? fromDate, DateTime? toDate);
}

/// <summary>
/// Service for complaint management
/// </summary>
public class ComplaintService : IComplaintService
{
    private readonly SocietyManagementDbContext _context;
    private readonly IBlobStorageService _blobStorageService;
    private readonly ITicketIdGeneratorService _ticketIdGenerator;
    private readonly ILogger<ComplaintService> _logger;
    private readonly ComplaintSettings _complaintSettings;

    private const string ComplaintsContainer = "complaint-attachments";
    private static readonly string[] AllowedImageTypes = ["image/jpeg", "image/png", "image/gif", "image/webp"];
    private static readonly string[] AllowedVideoTypes = ["video/mp4", "video/webm", "video/quicktime"];
    private static readonly string[] AllowedDocumentTypes = ["application/pdf", "application/msword", 
        "application/vnd.openxmlformats-officedocument.wordprocessingml.document"];
    private const long MaxFileSize = 50 * 1024 * 1024; // 50MB

    public ComplaintService(
        SocietyManagementDbContext context,
        IBlobStorageService blobStorageService,
        ITicketIdGeneratorService ticketIdGenerator,
        ILogger<ComplaintService> logger,
        Microsoft.Extensions.Options.IOptions<ComplaintSettings>? complaintSettings = null)
    {
        _context = context;
        _blobStorageService = blobStorageService;
        _ticketIdGenerator = ticketIdGenerator;
        _logger = logger;
        _complaintSettings = complaintSettings?.Value ?? new ComplaintSettings();
    }

    #region Complaint CRUD

    public async Task<CreateComplaintResponseDto> CreateComplaintAsync(
        Guid societyId, CreateComplaintWithAttachmentsDto dto, Guid userId)
    {
        try
        {
            // Validate category exists and belongs to society
            var category = await _context.ComplaintCategories
                .FirstOrDefaultAsync(c => c.CategoryId == dto.CategoryId && c.SocietyId == societyId && c.IsActive);

            if (category == null)
            {
                return new CreateComplaintResponseDto
                {
                    Success = false,
                    Message = "Invalid or inactive category"
                };
            }

            // Generate complaint number using the centralized ticket ID generator
            var ticketResult = await _ticketIdGenerator.GenerateAsync(new TicketIdOptions
            {
                ModulePrefix = "CMP",
                SocietyId = societyId,
                EntityType = "Complaint",
                UserId = userId
            });

            if (!ticketResult.Success)
            {
                return new CreateComplaintResponseDto
                {
                    Success = false,
                    Message = $"Failed to generate complaint number: {ticketResult.ErrorMessage}"
                };
            }

            var complaintNumber = ticketResult.TicketId;

            // Calculate priority based on urgency and category
            var priority = CalculatePriority(dto.Urgency, category.DefaultPriority);

            // Calculate expected resolution date based on SLA
            var expectedResolutionDate = DateTime.UtcNow.AddHours(category.SlaHours);

            var complaint = new Complaint
            {
                ComplaintId = Guid.NewGuid(),
                SocietyId = societyId,
                UnitId = dto.UnitId,
                BuildingId = dto.BuildingId,
                CategoryId = dto.CategoryId,
                ComplaintNumber = complaintNumber,
                Subject = dto.Subject,
                Description = dto.Description,
                Urgency = dto.Urgency,
                Priority = priority,
                Status = "Open",
                SubStatus = "AwaitingAssignment",
                Location = dto.Location,
                RaisedBy = userId,
                RaisedAt = DateTime.UtcNow,
                ExpectedResolutionDate = expectedResolutionDate,
                IsPublic = dto.IsPublic,
                Tags = dto.Tags,
                RelatedComplaintId = dto.RelatedComplaintId,
                CreatedAt = DateTime.UtcNow,
                CreatedBy = userId
            };

            // Auto-assign if category has default assignee
            if (category.AutoAssign && category.DefaultAssigneeId.HasValue)
            {
                complaint.AssignedTo = category.DefaultAssigneeId;
                complaint.AssignedAt = DateTime.UtcNow;
                complaint.SubStatus = "Assigned";
            }

            _context.Complaints.Add(complaint);
            await _context.SaveChangesAsync();

            // Add initial status history
            await AddStatusHistoryAsync(complaint.ComplaintId, "", "Open", "Complaint created", userId);

            // If auto-assigned, add assignment history
            if (complaint.AssignedTo.HasValue)
            {
                await AddAssignmentHistoryAsync(complaint.ComplaintId, null, complaint.AssignedTo, 
                    "Auto-assigned based on category settings", userId);
            }

            // Upload attachments
            if (dto.Attachments?.Count > 0)
            {
                foreach (var attachmentDto in dto.Attachments)
                {
                    await UploadAttachmentAsync(complaint.ComplaintId, attachmentDto, userId, true);
                }
            }

            var result = await GetComplaintAsync(complaint.ComplaintId, userId, true);

            _logger.LogInformation("Complaint created: {ComplaintNumber} by user: {UserId}", 
                complaintNumber, userId);

            return new CreateComplaintResponseDto
            {
                Success = true,
                Message = "Complaint created successfully",
                ComplaintId = complaint.ComplaintId,
                ComplaintNumber = complaintNumber,
                Complaint = result
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating complaint for society: {SocietyId}", societyId);
            return new CreateComplaintResponseDto
            {
                Success = false,
                Message = $"Error creating complaint: {ex.Message}"
            };
        }
    }

    public async Task<ComplaintDto?> GetComplaintAsync(Guid complaintId, Guid userId, bool includeDetails = true)
    {
        var query = _context.Complaints
            .Include(c => c.Society)
            .Include(c => c.Unit)
            .Include(c => c.Building)
            .Include(c => c.Category)
            .Include(c => c.RaisedByUser)
            .Include(c => c.AssignedToUser)
            .Include(c => c.AssignedVendor)
            .Include(c => c.ResolvedByUser)
            .Include(c => c.ClosedByUser)
            .Include(c => c.RelatedComplaint)
            .AsQueryable();

        if (includeDetails)
        {
            query = query
                .Include(c => c.Attachments).ThenInclude(a => a.UploadedByUser)
                .Include(c => c.Comments.Where(cm => !cm.IsDeleted))
                    .ThenInclude(cm => cm.CreatedByUser)
                .Include(c => c.StatusHistory)
                    .ThenInclude(sh => sh.ChangedByUser)
                .Include(c => c.AssignmentHistory)
                    .ThenInclude(ah => ah.AssignedByUser)
                .Include(c => c.AssignmentHistory)
                    .ThenInclude(ah => ah.OldVendor)
                .Include(c => c.AssignmentHistory)
                    .ThenInclude(ah => ah.NewVendor);
        }

        var complaint = await query.FirstOrDefaultAsync(c => c.ComplaintId == complaintId);

        if (complaint == null)
            return null;

        return MapToComplaintDto(complaint, includeDetails);
    }

    public async Task<ComplaintDto?> UpdateComplaintAsync(Guid complaintId, UpdateComplaintDto dto, Guid userId)
    {
        var complaint = await _context.Complaints
            .Include(c => c.Category)
            .FirstOrDefaultAsync(c => c.ComplaintId == complaintId);

        if (complaint == null)
            return null;

        // Only allow updates for open complaints or by the raiser
        if (complaint.Status is "Closed" or "Resolved")
        {
            _logger.LogWarning("Cannot update closed/resolved complaint: {ComplaintId}", complaintId);
            return null;
        }

        if (dto.CategoryId.HasValue && dto.CategoryId != complaint.CategoryId)
        {
            var category = await _context.ComplaintCategories
                .FirstOrDefaultAsync(c => c.CategoryId == dto.CategoryId && c.SocietyId == complaint.SocietyId && c.IsActive);
            
            if (category != null)
            {
                complaint.CategoryId = dto.CategoryId.Value;
                complaint.Priority = CalculatePriority(complaint.Urgency, category.DefaultPriority);
                complaint.ExpectedResolutionDate = complaint.RaisedAt.AddHours(category.SlaHours);
            }
        }

        if (!string.IsNullOrEmpty(dto.Subject))
            complaint.Subject = dto.Subject;

        if (!string.IsNullOrEmpty(dto.Description))
            complaint.Description = dto.Description;

        if (!string.IsNullOrEmpty(dto.Urgency) && dto.Urgency != complaint.Urgency)
        {
            complaint.Urgency = dto.Urgency;
            complaint.Priority = CalculatePriority(dto.Urgency, complaint.Category?.DefaultPriority ?? 3);
        }

        if (dto.Location != null)
            complaint.Location = dto.Location;

        if (dto.IsPublic.HasValue)
            complaint.IsPublic = dto.IsPublic.Value;

        if (dto.Tags != null)
            complaint.Tags = dto.Tags;

        if (!string.IsNullOrEmpty(dto.InternalNotes))
            complaint.InternalNotes = dto.InternalNotes;

        complaint.UpdatedAt = DateTime.UtcNow;
        complaint.UpdatedBy = userId;

        await _context.SaveChangesAsync();

        _logger.LogInformation("Complaint updated: {ComplaintId} by user: {UserId}", complaintId, userId);

        return await GetComplaintAsync(complaintId, userId, true);
    }

    public async Task<bool> DeleteComplaintAsync(Guid complaintId, Guid userId)
    {
        var complaint = await _context.Complaints
            .Include(c => c.Attachments)
            .FirstOrDefaultAsync(c => c.ComplaintId == complaintId);

        if (complaint == null)
            return false;

        // Delete attachments from blob storage
        foreach (var attachment in complaint.Attachments)
        {
            try
            {
                await _blobStorageService.DeleteFileAsync(ComplaintsContainer, attachment.FileName);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to delete attachment blob: {FileName}", attachment.FileName);
            }
        }

        _context.Complaints.Remove(complaint);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Complaint deleted: {ComplaintId} by user: {UserId}", complaintId, userId);

        return true;
    }

    #endregion

    #region Status Management

    public async Task<ComplaintDto?> UpdateStatusAsync(Guid complaintId, UpdateComplaintStatusDto dto, Guid userId)
    {
        var complaint = await _context.Complaints.FindAsync(complaintId);
        if (complaint == null)
            return null;

        var oldStatus = complaint.Status;
        var oldSubStatus = complaint.SubStatus;

        // Validate status transition
        if (!IsValidStatusTransition(oldStatus, dto.Status))
        {
            _logger.LogWarning("Invalid status transition from {OldStatus} to {NewStatus} for complaint: {ComplaintId}",
                oldStatus, dto.Status, complaintId);
            return null;
        }

        complaint.Status = dto.Status;
        complaint.SubStatus = dto.SubStatus;

        switch (dto.Status)
        {
            case "InProgress":
                if (oldStatus == "Open")
                    complaint.SubStatus ??= "UnderReview";
                break;

            case "Resolved":
                complaint.ResolvedAt = DateTime.UtcNow;
                complaint.ResolvedBy = userId;
                complaint.ResolutionNotes = dto.ResolutionNotes;
                break;

            case "Closed":
                complaint.ClosedAt = DateTime.UtcNow;
                complaint.ClosedBy = userId;
                break;

            case "Reopened":
                complaint.ReopenCount++;
                complaint.ResolvedAt = null;
                complaint.ResolvedBy = null;
                complaint.ResolutionNotes = null;
                complaint.ClosedAt = null;
                complaint.ClosedBy = null;
                complaint.IsSatisfied = null;
                complaint.Rating = null;
                complaint.Feedback = null;
                break;
        }

        // Check SLA breach
        if (dto.Status is "Resolved" or "Closed" && complaint.ExpectedResolutionDate.HasValue)
        {
            complaint.SlaBreach = DateTime.UtcNow > complaint.ExpectedResolutionDate.Value;
        }

        complaint.UpdatedAt = DateTime.UtcNow;
        complaint.UpdatedBy = userId;

        await _context.SaveChangesAsync();

        // Add status history
        await AddStatusHistoryAsync(complaintId, oldStatus, dto.Status, dto.Reason, userId, oldSubStatus, dto.SubStatus);

        _logger.LogInformation("Complaint status updated: {ComplaintId} from {OldStatus} to {NewStatus} by user: {UserId}",
            complaintId, oldStatus, dto.Status, userId);

        return await GetComplaintAsync(complaintId, userId, true);
    }

    public async Task<AssignmentResponseDto> AssignComplaintAsync(Guid complaintId, AssignComplaintDto dto, Guid userId)
    {
        var result = new AssignmentResponseDto { ComplaintId = complaintId };

        var complaint = await _context.Complaints
            .Include(c => c.AssignedToUser)
            .Include(c => c.AssignedVendor)
            .FirstOrDefaultAsync(c => c.ComplaintId == complaintId);

        if (complaint == null)
        {
            result.Success = false;
            result.Message = "Complaint not found";
            return result;
        }

        // Validate assignment type and required IDs
        if (dto.AssignmentType is "Staff" or "Both" && !dto.AssigneeId.HasValue)
        {
            result.Success = false;
            result.Message = "Assignee ID is required for Staff assignment";
            return result;
        }

        if (dto.AssignmentType is "Vendor" or "Both" && !dto.VendorId.HasValue)
        {
            result.Success = false;
            result.Message = "Vendor ID is required for Vendor assignment";
            return result;
        }

        // Verify staff exists
        User? assignee = null;
        if (dto.AssigneeId.HasValue)
        {
            assignee = await _context.Users.FindAsync(dto.AssigneeId);
            if (assignee == null)
            {
                result.Success = false;
                result.Message = "Staff member not found";
                return result;
            }
        }

        // Verify vendor exists
        Vendor? vendor = null;
        if (dto.VendorId.HasValue)
        {
            vendor = await _context.Vendors.FindAsync(dto.VendorId);
            if (vendor == null)
            {
                result.Success = false;
                result.Message = "Vendor not found";
                return result;
            }
        }

        // Store old values for history
        var oldAssigneeId = complaint.AssignedTo;
        var oldVendorId = complaint.AssignedVendorId;

        // Update complaint assignment
        complaint.AssignmentType = dto.AssignmentType;
        complaint.AssignedTo = dto.AssigneeId;
        complaint.AssignedVendorId = dto.VendorId;
        complaint.AssignedAt = DateTime.UtcNow;
        complaint.AssignmentNotes = dto.Notes;
        complaint.ScheduledVisitDate = dto.ScheduledVisitDate;

        // Update sub-status if currently awaiting assignment
        if (complaint.SubStatus == "AwaitingAssignment")
            complaint.SubStatus = "Assigned";

        complaint.UpdatedAt = DateTime.UtcNow;
        complaint.UpdatedBy = userId;

        await _context.SaveChangesAsync();

        // Add assignment history
        var history = new ComplaintAssignmentHistory
        {
            HistoryId = Guid.NewGuid(),
            ComplaintId = complaintId,
            AssignmentType = dto.AssignmentType,
            OldAssigneeId = oldAssigneeId,
            NewAssigneeId = dto.AssigneeId,
            OldVendorId = oldVendorId,
            NewVendorId = dto.VendorId,
            Reason = dto.Reason,
            Notes = dto.Notes,
            ScheduledVisitDate = dto.ScheduledVisitDate,
            NotificationSent = dto.SendNotification,
            AssignedAt = DateTime.UtcNow,
            AssignedBy = userId
        };
        _context.Set<ComplaintAssignmentHistory>().Add(history);
        await _context.SaveChangesAsync();

        // Add system comment
        var commentContent = BuildAssignmentCommentContent(dto, assignee, vendor);
        var comment = new ComplaintComment
        {
            CommentId = Guid.NewGuid(),
            ComplaintId = complaintId,
            Content = commentContent,
            CommentType = "Assignment",
            IsSystemGenerated = true,
            IsVisibleToRaiser = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = userId
        };
        _context.Set<ComplaintComment>().Add(comment);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Complaint assigned: {ComplaintId}, Type: {Type}, Staff: {StaffId}, Vendor: {VendorId} by user: {UserId}",
            complaintId, dto.AssignmentType, dto.AssigneeId, dto.VendorId, userId);

        result.Success = true;
        result.Message = "Complaint assigned successfully";
        result.AssignmentType = dto.AssignmentType;
        result.AssignedToName = assignee?.FullName;
        result.AssignedVendorName = vendor?.Name;
        result.AssignedAt = DateTime.UtcNow;
        result.NotificationSent = dto.SendNotification;

        return result;
    }

    public async Task<BulkAssignmentResponseDto> BulkAssignComplaintsAsync(BulkAssignComplaintsDto dto, Guid userId)
    {
        var result = new BulkAssignmentResponseDto
        {
            TotalRequested = dto.ComplaintIds.Count
        };

        foreach (var complaintId in dto.ComplaintIds)
        {
            var assignDto = new AssignComplaintDto
            {
                AssignmentType = dto.AssignmentType,
                AssigneeId = dto.AssigneeId,
                VendorId = dto.VendorId,
                Reason = dto.Reason,
                Notes = dto.Notes,
                SendNotification = dto.SendNotification
            };

            var assignResult = await AssignComplaintAsync(complaintId, assignDto, userId);

            if (assignResult.Success)
            {
                result.SuccessCount++;
                result.Results.Add(assignResult);
            }
            else
            {
                result.FailedCount++;
                result.Errors.Add(new AssignmentErrorDto
                {
                    ComplaintId = complaintId,
                    Error = assignResult.Message
                });
            }
        }

        result.Success = result.FailedCount == 0;
        result.Message = result.Success 
            ? $"All {result.SuccessCount} complaints assigned successfully"
            : $"{result.SuccessCount} of {result.TotalRequested} complaints assigned. {result.FailedCount} failed.";

        _logger.LogInformation("Bulk assignment: {Success}/{Total} by user: {UserId}",
            result.SuccessCount, result.TotalRequested, userId);

        return result;
    }

    public async Task<ComplaintDto?> UnassignComplaintAsync(Guid complaintId, string? reason, Guid userId)
    {
        var complaint = await _context.Complaints
            .Include(c => c.AssignedToUser)
            .Include(c => c.AssignedVendor)
            .FirstOrDefaultAsync(c => c.ComplaintId == complaintId);

        if (complaint == null)
            return null;

        var oldAssigneeId = complaint.AssignedTo;
        var oldVendorId = complaint.AssignedVendorId;

        // Clear assignment
        complaint.AssignedTo = null;
        complaint.AssignedVendorId = null;
        complaint.AssignmentType = null;
        complaint.AssignmentNotes = null;
        complaint.ScheduledVisitDate = null;
        complaint.SubStatus = "AwaitingAssignment";
        complaint.UpdatedAt = DateTime.UtcNow;
        complaint.UpdatedBy = userId;

        await _context.SaveChangesAsync();

        // Add assignment history for unassignment
        var history = new ComplaintAssignmentHistory
        {
            HistoryId = Guid.NewGuid(),
            ComplaintId = complaintId,
            AssignmentType = "Unassigned",
            OldAssigneeId = oldAssigneeId,
            NewAssigneeId = null,
            OldVendorId = oldVendorId,
            NewVendorId = null,
            Reason = reason ?? "Unassigned",
            AssignedAt = DateTime.UtcNow,
            AssignedBy = userId
        };
        _context.Set<ComplaintAssignmentHistory>().Add(history);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Complaint unassigned: {ComplaintId} by user: {UserId}", complaintId, userId);

        return await GetComplaintAsync(complaintId, userId, true);
    }

    public async Task<List<AssigneeWorkloadDto>> GetStaffWorkloadAsync(Guid societyId)
    {
        var staffMembers = await _context.UserRoles
            .Include(ur => ur.User)
            .Include(ur => ur.Role)
            .Where(ur => ur.User!.SocietyId == societyId && 
                        (ur.Role!.Name == "SocietyAdmin" || ur.Role.Name == "Staff" || ur.Role.Name == "Security"))
            .Select(ur => ur.User!)
            .Distinct()
            .ToListAsync();

        var workloads = new List<AssigneeWorkloadDto>();
        var now = DateTime.UtcNow;
        var todayStart = now.Date;
        var weekStart = now.Date.AddDays(-(int)now.DayOfWeek);

        foreach (var staff in staffMembers)
        {
            var complaints = await _context.Complaints
                .Where(c => c.AssignedTo == staff.UserId && c.SocietyId == societyId)
                .ToListAsync();

            workloads.Add(new AssigneeWorkloadDto
            {
                UserId = staff.UserId,
                Name = staff.FullName,
                Email = staff.Email,
                Phone = staff.Mobile,
                TotalAssigned = complaints.Count,
                OpenComplaints = complaints.Count(c => c.Status == "Open"),
                InProgressComplaints = complaints.Count(c => c.Status == "InProgress"),
                ResolvedToday = complaints.Count(c => c.ResolvedAt >= todayStart),
                ResolvedThisWeek = complaints.Count(c => c.ResolvedAt >= weekStart),
                AverageResolutionHours = complaints.Where(c => c.ResolvedAt.HasValue)
                    .DefaultIfEmpty()
                    .Average(c => c == null ? 0 : (c.ResolvedAt!.Value - c.RaisedAt).TotalHours),
                IsAvailable = complaints.Count(c => c.Status is "Open" or "InProgress") < 10
            });
        }

        return workloads.OrderBy(w => w.OpenComplaints + w.InProgressComplaints).ToList();
    }

    public async Task<List<VendorWorkloadDto>> GetVendorWorkloadAsync(Guid societyId)
    {
        var vendors = await _context.Vendors
            .Where(v => v.SocietyId == societyId || v.SocietyId == null)
            .ToListAsync();

        var workloads = new List<VendorWorkloadDto>();
        var monthStart = new DateTime(DateTime.UtcNow.Year, DateTime.UtcNow.Month, 1);

        foreach (var vendor in vendors)
        {
            var complaints = await _context.Complaints
                .Where(c => c.AssignedVendorId == vendor.VendorId && c.SocietyId == societyId)
                .ToListAsync();

            workloads.Add(new VendorWorkloadDto
            {
                VendorId = vendor.VendorId,
                Name = vendor.Name ?? "Unknown Vendor",
                Category = vendor.Category,
                TotalAssigned = complaints.Count,
                OpenComplaints = complaints.Count(c => c.Status == "Open"),
                InProgressComplaints = complaints.Count(c => c.Status == "InProgress"),
                ResolvedThisMonth = complaints.Count(c => c.ResolvedAt >= monthStart),
                AverageResolutionHours = complaints.Where(c => c.ResolvedAt.HasValue)
                    .DefaultIfEmpty()
                    .Average(c => c == null ? 0 : (c.ResolvedAt!.Value - c.RaisedAt).TotalHours),
                IsAvailable = complaints.Count(c => c.Status is "Open" or "InProgress") < 5
            });
        }

        return workloads.OrderBy(w => w.OpenComplaints + w.InProgressComplaints).ToList();
    }

    private static string BuildAssignmentCommentContent(AssignComplaintDto dto, User? assignee, Vendor? vendor)
    {
        var parts = new List<string>();

        if (dto.AssignmentType == "Staff" && assignee != null)
        {
            parts.Add($"Assigned to staff member: {assignee.FullName}");
        }
        else if (dto.AssignmentType == "Vendor" && vendor != null)
        {
            parts.Add($"Assigned to vendor: {vendor.Name}");
        }
        else if (dto.AssignmentType == "Both")
        {
            if (assignee != null)
                parts.Add($"Assigned to staff: {assignee.FullName}");
            if (vendor != null)
                parts.Add($"Assigned to vendor: {vendor.Name}");
        }

        if (dto.ScheduledVisitDate.HasValue)
            parts.Add($"Scheduled visit: {dto.ScheduledVisitDate.Value:MMM dd, yyyy HH:mm}");

        if (!string.IsNullOrEmpty(dto.Notes))
            parts.Add($"Instructions: {dto.Notes}");

        return string.Join(". ", parts);
    }

    public async Task<ComplaintDto?> EscalateComplaintAsync(Guid complaintId, EscalateComplaintDto dto, Guid userId)
    {
        var complaint = await _context.Complaints.FindAsync(complaintId);
        if (complaint == null)
            return null;

        complaint.IsEscalated = true;
        complaint.EscalationLevel++;
        complaint.EscalatedAt = DateTime.UtcNow;
        complaint.EscalatedBy = userId;
        complaint.EscalationReason = dto.Reason;

        // If escalation target specified, reassign
        if (dto.EscalateToUserId.HasValue)
        {
            var oldAssigneeId = complaint.AssignedTo;
            complaint.AssignedTo = dto.EscalateToUserId;
            complaint.AssignedAt = DateTime.UtcNow;
            complaint.AssignmentType = "Staff";

            var history = new ComplaintAssignmentHistory
            {
                HistoryId = Guid.NewGuid(),
                ComplaintId = complaintId,
                AssignmentType = "Staff",
                OldAssigneeId = oldAssigneeId,
                NewAssigneeId = dto.EscalateToUserId,
                Reason = $"Escalation: {dto.Reason}",
                AssignedAt = DateTime.UtcNow,
                AssignedBy = userId
            };
            _context.Set<ComplaintAssignmentHistory>().Add(history);
        }

        complaint.UpdatedAt = DateTime.UtcNow;
        complaint.UpdatedBy = userId;

        await _context.SaveChangesAsync();

        // Add system comment for escalation
        var comment = new ComplaintComment
        {
            CommentId = Guid.NewGuid(),
            ComplaintId = complaintId,
            Content = $"Complaint escalated to level {complaint.EscalationLevel}. Reason: {dto.Reason}",
            CommentType = "StatusUpdate",
            IsSystemGenerated = true,
            IsVisibleToRaiser = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = userId
        };
        _context.Set<ComplaintComment>().Add(comment);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Complaint escalated: {ComplaintId} to level: {Level} by user: {UserId}",
            complaintId, complaint.EscalationLevel, userId);

        return await GetComplaintAsync(complaintId, userId, true);
    }

    public async Task<ComplaintDto?> ProvideFeedbackAsync(Guid complaintId, ComplaintFeedbackDto dto, Guid userId)
    {
        var complaint = await _context.Complaints.FindAsync(complaintId);
        if (complaint == null)
            return null;

        // Only allow feedback on resolved/closed complaints by the raiser
        if (complaint.Status is not ("Resolved" or "Closed"))
        {
            _logger.LogWarning("Cannot provide feedback on non-resolved complaint: {ComplaintId}", complaintId);
            return null;
        }

        if (complaint.RaisedBy != userId)
        {
            _logger.LogWarning("Only complaint raiser can provide feedback: {ComplaintId}", complaintId);
            return null;
        }

        complaint.IsSatisfied = dto.IsSatisfied;
        complaint.Rating = dto.Rating;
        complaint.Feedback = dto.Feedback;
        complaint.UpdatedAt = DateTime.UtcNow;
        complaint.UpdatedBy = userId;

        // If ConfirmClosure is true, also close the complaint
        if (dto.ConfirmClosure && complaint.Status == "Resolved")
        {
            var oldStatus = complaint.Status;
            complaint.Status = "Closed";
            complaint.ClosedAt = DateTime.UtcNow;
            complaint.ClosedBy = userId;

            await AddStatusHistoryAsync(complaintId, oldStatus, "Closed", 
                "Closure confirmed by raiser with feedback", userId);
        }

        await _context.SaveChangesAsync();

        _logger.LogInformation("Feedback provided for complaint: {ComplaintId} by user: {UserId}", complaintId, userId);

        return await GetComplaintAsync(complaintId, userId, true);
    }

    public async Task<ClosureConfirmationResponseDto> ConfirmClosureAsync(
        Guid complaintId, ConfirmClosureDto dto, Guid userId)
    {
        var result = new ClosureConfirmationResponseDto { ComplaintId = complaintId };

        var complaint = await _context.Complaints
            .Include(c => c.RaisedByUser)
            .FirstOrDefaultAsync(c => c.ComplaintId == complaintId);

        if (complaint == null)
        {
            result.Message = "Complaint not found";
            return result;
        }

        // Only the raiser can confirm closure
        if (complaint.RaisedBy != userId)
        {
            result.Message = "Only the complaint raiser can confirm closure";
            return result;
        }

        // Must be in Resolved status
        if (complaint.Status != "Resolved")
        {
            result.Message = "Complaint must be in Resolved status to confirm closure";
            return result;
        }

        var oldStatus = complaint.Status;

        // Update complaint with feedback and close
        complaint.IsSatisfied = dto.IsSatisfied;
        complaint.Rating = dto.Rating;
        complaint.Feedback = dto.Feedback;
        complaint.Status = "Closed";
        complaint.ClosedAt = DateTime.UtcNow;
        complaint.ClosedBy = userId;
        complaint.UpdatedAt = DateTime.UtcNow;
        complaint.UpdatedBy = userId;

        await _context.SaveChangesAsync();

        // Add status history
        await AddStatusHistoryAsync(complaintId, oldStatus, "Closed",
            $"Closure confirmed by raiser. Rating: {dto.Rating}/5, Satisfied: {dto.IsSatisfied}", userId);

        // Add system comment
        var comment = new ComplaintComment
        {
            CommentId = Guid.NewGuid(),
            ComplaintId = complaintId,
            Content = BuildClosureCommentContent(dto),
            CommentType = "StatusUpdate",
            IsSystemGenerated = true,
            IsVisibleToRaiser = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = userId
        };
        _context.Set<ComplaintComment>().Add(comment);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Complaint closed with confirmation: {ComplaintId} by user: {UserId}, Rating: {Rating}",
            complaintId, userId, dto.Rating);

        result.Success = true;
        result.Message = "Complaint closure confirmed successfully";
        result.ComplaintNumber = complaint.ComplaintNumber;
        result.PreviousStatus = oldStatus;
        result.NewStatus = "Closed";
        result.ClosedAt = complaint.ClosedAt!.Value;
        result.Rating = dto.Rating;
        result.IsSatisfied = dto.IsSatisfied;
        result.Feedback = dto.Feedback;

        return result;
    }

    public async Task<AutoClosePreviewDto> GetAutoClosePreviewAsync(Guid societyId)
    {
        var cutoffDate = DateTime.UtcNow.AddDays(-_complaintSettings.AutoCloseDaysAfterResolution);

        var complaints = await _context.Complaints
            .Include(c => c.RaisedByUser)
            .Where(c => c.SocietyId == societyId
                && c.Status == "Resolved"
                && c.ResolvedAt.HasValue
                && c.ResolvedAt.Value <= cutoffDate)
            .OrderBy(c => c.ResolvedAt)
            .ToListAsync();

        return new AutoClosePreviewDto
        {
            TotalComplaintsToAutoClose = complaints.Count,
            Complaints = complaints.Select(c => new AutoCloseComplaintDto
            {
                ComplaintId = c.ComplaintId,
                ComplaintNumber = c.ComplaintNumber,
                Subject = c.Subject,
                ResolvedAt = c.ResolvedAt!.Value,
                DaysUntilAutoClose = (int)(cutoffDate - c.ResolvedAt!.Value).TotalDays,
                RaiserName = c.RaisedByUser?.FullName ?? string.Empty,
                RaiserEmail = c.RaisedByUser?.Email
            }).ToList()
        };
    }

    public async Task<int> ProcessAutoCloseComplaintsAsync(Guid? societyId = null)
    {
        if (!_complaintSettings.AutoCloseEnabled)
        {
            _logger.LogInformation("Auto-close is disabled in settings");
            return 0;
        }

        var cutoffDate = DateTime.UtcNow.AddDays(-_complaintSettings.AutoCloseDaysAfterResolution);
        var systemUserId = Guid.Empty; // System action

        var query = _context.Complaints
            .Where(c => c.Status == "Resolved"
                && c.ResolvedAt.HasValue
                && c.ResolvedAt.Value <= cutoffDate);

        if (societyId.HasValue)
            query = query.Where(c => c.SocietyId == societyId.Value);

        var complaints = await query
            .Take(_complaintSettings.AutoCloseBatchSize)
            .ToListAsync();

        var closedCount = 0;

        foreach (var complaint in complaints)
        {
            try
            {
                var oldStatus = complaint.Status;

                complaint.Status = "Closed";
                complaint.ClosedAt = DateTime.UtcNow;
                complaint.ClosedBy = systemUserId;
                complaint.UpdatedAt = DateTime.UtcNow;
                complaint.UpdatedBy = systemUserId;

                // Set assumed satisfaction if enabled
                if (_complaintSettings.AssumesSatisfiedOnAutoClose)
                {
                    complaint.IsSatisfied = true;
                    complaint.Rating = _complaintSettings.DefaultRatingOnAutoClose;
                    complaint.Feedback = string.Format(_complaintSettings.AutoCloseSystemMessage,
                        _complaintSettings.AutoCloseDaysAfterResolution);
                }

                await _context.SaveChangesAsync();

                // Add status history
                await AddStatusHistoryAsync(complaint.ComplaintId, oldStatus, "Closed",
                    $"Auto-closed after {_complaintSettings.AutoCloseDaysAfterResolution} days without response",
                    systemUserId);

                // Add system comment
                var comment = new ComplaintComment
                {
                    CommentId = Guid.NewGuid(),
                    ComplaintId = complaint.ComplaintId,
                    Content = $"🔒 This complaint has been automatically closed after {_complaintSettings.AutoCloseDaysAfterResolution} days without response.\n\n" +
                              "If you still have concerns about this issue, please reopen the complaint.",
                    CommentType = "StatusUpdate",
                    IsSystemGenerated = true,
                    IsVisibleToRaiser = true,
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = systemUserId
                };
                _context.Set<ComplaintComment>().Add(comment);
                await _context.SaveChangesAsync();

                closedCount++;
                _logger.LogInformation("Auto-closed complaint: {ComplaintId}, Number: {Number}",
                    complaint.ComplaintId, complaint.ComplaintNumber);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error auto-closing complaint: {ComplaintId}", complaint.ComplaintId);
            }
        }

        _logger.LogInformation("Auto-close completed. Closed {Count} complaints", closedCount);
        return closedCount;
    }

    public async Task<int> SendAutoCloseRemindersAsync(Guid? societyId = null)
    {
        if (!_complaintSettings.SendReminderBeforeAutoClose)
        {
            return 0;
        }

        var reminderDate = DateTime.UtcNow.AddDays(-(_complaintSettings.AutoCloseDaysAfterResolution - 
            _complaintSettings.ReminderDaysBeforeAutoClose));

        var query = _context.Complaints
            .Include(c => c.RaisedByUser)
            .Where(c => c.Status == "Resolved"
                && c.ResolvedAt.HasValue
                && c.ResolvedAt.Value <= reminderDate
                && c.ResolvedAt.Value > DateTime.UtcNow.AddDays(-_complaintSettings.AutoCloseDaysAfterResolution));

        if (societyId.HasValue)
            query = query.Where(c => c.SocietyId == societyId.Value);

        var complaints = await query.ToListAsync();

        // In a real implementation, this would send email/SMS notifications
        // For now, we just add system comments as reminders
        var reminderCount = 0;

        foreach (var complaint in complaints)
        {
            // Check if reminder already sent (look for existing reminder comment)
            var hasReminder = await _context.Set<ComplaintComment>()
                .AnyAsync(c => c.ComplaintId == complaint.ComplaintId
                    && c.IsSystemGenerated
                    && c.Content.Contains("auto-close reminder"));

            if (!hasReminder)
            {
                var comment = new ComplaintComment
                {
                    CommentId = Guid.NewGuid(),
                    ComplaintId = complaint.ComplaintId,
                    Content = $"⏰ Auto-close reminder: This complaint will be automatically closed in {_complaintSettings.ReminderDaysBeforeAutoClose} days if no action is taken.\n\n" +
                              "Please provide your feedback or reopen the complaint if the issue is not resolved.",
                    CommentType = "Reminder",
                    IsSystemGenerated = true,
                    IsVisibleToRaiser = true,
                    CreatedAt = DateTime.UtcNow,
                    CreatedBy = Guid.Empty
                };
                _context.Set<ComplaintComment>().Add(comment);
                reminderCount++;
            }
        }

        if (reminderCount > 0)
        {
            await _context.SaveChangesAsync();
        }

        _logger.LogInformation("Sent {Count} auto-close reminders", reminderCount);
        return reminderCount;
    }

    public async Task<QualityOfServiceDto> GetQualityOfServiceMetricsAsync(
        Guid societyId, DateTime? fromDate, DateTime? toDate)
    {
        var society = await _context.Societies.FindAsync(societyId);
        var startDate = fromDate ?? DateTime.UtcNow.AddMonths(-3);
        var endDate = toDate ?? DateTime.UtcNow;

        var complaints = await _context.Complaints
            .Include(c => c.Category)
            .Include(c => c.AssignedToUser)
            .Where(c => c.SocietyId == societyId
                && c.RaisedAt >= startDate
                && c.RaisedAt <= endDate)
            .ToListAsync();

        var qos = new QualityOfServiceDto
        {
            SocietyId = societyId,
            SocietyName = society?.Name,
            PeriodStart = startDate,
            PeriodEnd = endDate,
            TotalResolved = complaints.Count(c => c.Status == "Resolved"),
            TotalClosed = complaints.Count(c => c.Status == "Closed"),
            EscalatedCount = complaints.Count(c => c.IsEscalated),
            ReopenedCount = complaints.Sum(c => c.ReopenCount)
        };

        // Closure metrics
        var closedComplaints = complaints.Where(c => c.Status == "Closed").ToList();
        qos.ConfirmedClosures = closedComplaints.Count(c => c.ClosedBy != Guid.Empty);
        qos.AutoClosedCount = closedComplaints.Count(c => c.ClosedBy == Guid.Empty);
        qos.ConfirmedClosureRate = closedComplaints.Count > 0
            ? qos.ConfirmedClosures * 100.0 / closedComplaints.Count
            : 0;

        // Satisfaction metrics
        var withFeedback = complaints.Where(c => c.IsSatisfied.HasValue).ToList();
        if (withFeedback.Count > 0)
        {
            qos.OverallSatisfactionRate = withFeedback.Count(c => c.IsSatisfied == true) * 100.0 / withFeedback.Count;
        }

        var withRating = complaints.Where(c => c.Rating.HasValue).ToList();
        if (withRating.Count > 0)
        {
            qos.AverageRating = withRating.Average(c => c.Rating!.Value);
            qos.RatingDistribution = withRating
                .GroupBy(c => c.Rating!.Value)
                .ToDictionary(g => g.Key, g => g.Count());
        }

        // Response metrics
        var resolvedComplaints = complaints.Where(c => c.ResolvedAt.HasValue).ToList();
        if (resolvedComplaints.Count > 0)
        {
            qos.AverageResolutionTimeHours = resolvedComplaints
                .Average(c => (c.ResolvedAt!.Value - c.RaisedAt).TotalHours);
        }

        var slaRelevant = complaints.Where(c => c.Status is "Resolved" or "Closed").ToList();
        if (slaRelevant.Count > 0)
        {
            qos.SlaComplianceRate = slaRelevant.Count(c => !c.SlaBreach) * 100.0 / slaRelevant.Count;
        }

        // Category-wise quality
        qos.ByCategory = complaints
            .Where(c => c.CategoryId != Guid.Empty)
            .GroupBy(c => new { c.CategoryId, CategoryName = c.Category?.Name ?? "Unknown" })
            .Select(g =>
            {
                var catComplaints = g.ToList();
                var catResolved = catComplaints.Where(c => c.ResolvedAt.HasValue).ToList();
                var catWithFeedback = catComplaints.Where(c => c.IsSatisfied.HasValue).ToList();
                var catWithRating = catComplaints.Where(c => c.Rating.HasValue).ToList();
                var catSlaRelevant = catComplaints.Where(c => c.Status is "Resolved" or "Closed").ToList();

                return new CategoryQualityDto
                {
                    CategoryId = g.Key.CategoryId,
                    CategoryName = g.Key.CategoryName,
                    TotalComplaints = catComplaints.Count,
                    ResolvedCount = catResolved.Count,
                    SatisfactionRate = catWithFeedback.Count > 0
                        ? catWithFeedback.Count(c => c.IsSatisfied == true) * 100.0 / catWithFeedback.Count
                        : 0,
                    AverageRating = catWithRating.Count > 0
                        ? catWithRating.Average(c => c.Rating!.Value)
                        : 0,
                    AverageResolutionHours = catResolved.Count > 0
                        ? catResolved.Average(c => (c.ResolvedAt!.Value - c.RaisedAt).TotalHours)
                        : 0,
                    SlaComplianceRate = catSlaRelevant.Count > 0
                        ? catSlaRelevant.Count(c => !c.SlaBreach) * 100.0 / catSlaRelevant.Count
                        : 0
                };
            })
            .OrderByDescending(c => c.TotalComplaints)
            .ToList();

        // Assignee performance
        var assigneeGroups = complaints
            .Where(c => c.AssignedTo.HasValue)
            .GroupBy(c => new { AssigneeId = c.AssignedTo!.Value, AssigneeName = c.AssignedToUser?.FullName ?? "Unknown" })
            .Select(g =>
            {
                var assComplaints = g.ToList();
                var assResolved = assComplaints.Where(c => c.ResolvedAt.HasValue).ToList();
                var assWithFeedback = assComplaints.Where(c => c.IsSatisfied.HasValue).ToList();
                var assWithRating = assComplaints.Where(c => c.Rating.HasValue).ToList();
                var assSlaRelevant = assComplaints.Where(c => c.Status is "Resolved" or "Closed").ToList();

                return new AssigneeQualityDto
                {
                    UserId = g.Key.AssigneeId,
                    Name = g.Key.AssigneeName,
                    AssignedCount = assComplaints.Count,
                    ResolvedCount = assResolved.Count,
                    SatisfactionRate = assWithFeedback.Count > 0
                        ? assWithFeedback.Count(c => c.IsSatisfied == true) * 100.0 / assWithFeedback.Count
                        : 0,
                    AverageRating = assWithRating.Count > 0
                        ? assWithRating.Average(c => c.Rating!.Value)
                        : 0,
                    AverageResolutionHours = assResolved.Count > 0
                        ? assResolved.Average(c => (c.ResolvedAt!.Value - c.RaisedAt).TotalHours)
                        : 0,
                    SlaComplianceRate = assSlaRelevant.Count > 0
                        ? assSlaRelevant.Count(c => !c.SlaBreach) * 100.0 / assSlaRelevant.Count
                        : 0,
                    ReopenedCount = assComplaints.Sum(c => c.ReopenCount)
                };
            })
            .ToList();

        qos.TopPerformers = assigneeGroups
            .Where(a => a.ResolvedCount >= 3) // Minimum 3 resolved for ranking
            .OrderByDescending(a => a.AverageRating)
            .ThenBy(a => a.AverageResolutionHours)
            .Take(5)
            .ToList();

        qos.LowPerformers = assigneeGroups
            .Where(a => a.ResolvedCount >= 3)
            .OrderBy(a => a.AverageRating)
            .ThenByDescending(a => a.AverageResolutionHours)
            .Take(5)
            .ToList();

        return qos;
    }

    private static string BuildClosureCommentContent(ConfirmClosureDto dto)
    {
        var stars = dto.Rating > 0 ? new string('⭐', dto.Rating) : "No rating";
        var satisfaction = dto.IsSatisfied ? "✅ Satisfied" : "❌ Not Satisfied";

        var content = $"📋 Complaint closure confirmed\n\n" +
                      $"Rating: {stars} ({dto.Rating}/5)\n" +
                      $"Status: {satisfaction}\n";

        if (!string.IsNullOrEmpty(dto.Feedback))
            content += $"\nFeedback: {dto.Feedback}\n";

        if (!string.IsNullOrEmpty(dto.ServiceQualityNotes))
            content += $"\nService Quality Notes: {dto.ServiceQualityNotes}";

        return content;
    }

    #endregion

    #region Comments

    public async Task<ComplaintCommentDto?> AddCommentAsync(Guid complaintId, AddComplaintCommentDto dto, Guid userId)
    {
        var complaint = await _context.Complaints.FindAsync(complaintId);
        if (complaint == null)
            return null;

        var comment = new ComplaintComment
        {
            CommentId = Guid.NewGuid(),
            ComplaintId = complaintId,
            ParentCommentId = dto.ParentCommentId,
            Content = dto.Content,
            CommentType = "Comment",
            IsInternal = dto.IsInternal,
            IsVisibleToRaiser = !dto.IsInternal,
            IsSystemGenerated = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = userId
        };

        _context.Set<ComplaintComment>().Add(comment);
        await _context.SaveChangesAsync();

        // Upload attachments with comment
        if (dto.Attachments?.Count > 0)
        {
            foreach (var attachmentDto in dto.Attachments)
            {
                await UploadAttachmentAsync(complaintId, attachmentDto, userId, false, comment.CommentId);
            }
        }

        _logger.LogInformation("Comment added to complaint: {ComplaintId} by user: {UserId}", complaintId, userId);

        return await GetCommentDtoAsync(comment.CommentId);
    }

    public async Task<ComplaintCommentDto?> UpdateCommentAsync(Guid commentId, UpdateComplaintCommentDto dto, Guid userId)
    {
        var comment = await _context.Set<ComplaintComment>().FindAsync(commentId);
        if (comment == null || comment.IsDeleted)
            return null;

        // Only allow update by creator
        if (comment.CreatedBy != userId)
        {
            _logger.LogWarning("User {UserId} cannot update comment: {CommentId}", userId, commentId);
            return null;
        }

        comment.Content = dto.Content;
        comment.UpdatedAt = DateTime.UtcNow;
        comment.UpdatedBy = userId;

        await _context.SaveChangesAsync();

        return await GetCommentDtoAsync(commentId);
    }

    public async Task<bool> DeleteCommentAsync(Guid commentId, Guid userId)
    {
        var comment = await _context.Set<ComplaintComment>().FindAsync(commentId);
        if (comment == null || comment.IsDeleted)
            return false;

        comment.IsDeleted = true;
        comment.DeletedAt = DateTime.UtcNow;

        await _context.SaveChangesAsync();

        _logger.LogInformation("Comment deleted: {CommentId} by user: {UserId}", commentId, userId);

        return true;
    }

    #endregion

    #region Attachments

    public async Task<ComplaintAttachmentDto?> AddAttachmentAsync(
        Guid complaintId, ComplaintAttachmentUploadDto dto, Guid userId)
    {
        var complaint = await _context.Complaints.FindAsync(complaintId);
        if (complaint == null)
            return null;

        return await UploadAttachmentAsync(complaintId, dto, userId, false);
    }

    public async Task<bool> DeleteAttachmentAsync(Guid attachmentId, Guid userId)
    {
        var attachment = await _context.Set<ComplaintAttachment>().FindAsync(attachmentId);
        if (attachment == null)
            return false;

        // Delete from blob storage
        try
        {
            await _blobStorageService.DeleteFileAsync(ComplaintsContainer, attachment.FileName);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to delete attachment blob: {FileName}", attachment.FileName);
        }

        _context.Set<ComplaintAttachment>().Remove(attachment);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Attachment deleted: {AttachmentId} by user: {UserId}", attachmentId, userId);

        return true;
    }

    #endregion

    #region Search and List

    public async Task<ComplaintSearchResultDto> SearchComplaintsAsync(ComplaintSearchDto searchDto, Guid userId)
    {
        var query = _context.Complaints
            .Include(c => c.Category)
            .Include(c => c.RaisedByUser)
            .Include(c => c.AssignedToUser)
            .AsQueryable();

        // Apply filters
        if (searchDto.SocietyId.HasValue)
            query = query.Where(c => c.SocietyId == searchDto.SocietyId);

        if (searchDto.UnitId.HasValue)
            query = query.Where(c => c.UnitId == searchDto.UnitId);

        if (searchDto.BuildingId.HasValue)
            query = query.Where(c => c.BuildingId == searchDto.BuildingId);

        if (searchDto.CategoryId.HasValue)
            query = query.Where(c => c.CategoryId == searchDto.CategoryId);

        if (!string.IsNullOrEmpty(searchDto.Status))
            query = query.Where(c => c.Status == searchDto.Status);

        if (!string.IsNullOrEmpty(searchDto.Urgency))
            query = query.Where(c => c.Urgency == searchDto.Urgency);

        if (searchDto.MinPriority.HasValue)
            query = query.Where(c => c.Priority >= searchDto.MinPriority);

        if (searchDto.MaxPriority.HasValue)
            query = query.Where(c => c.Priority <= searchDto.MaxPriority);

        if (searchDto.RaisedBy.HasValue)
            query = query.Where(c => c.RaisedBy == searchDto.RaisedBy);

        if (searchDto.AssignedTo.HasValue)
            query = query.Where(c => c.AssignedTo == searchDto.AssignedTo);

        if (searchDto.IsEscalated.HasValue)
            query = query.Where(c => c.IsEscalated == searchDto.IsEscalated);

        if (searchDto.SlaBreach.HasValue)
            query = query.Where(c => c.SlaBreach == searchDto.SlaBreach);

        if (searchDto.IsPublic.HasValue)
            query = query.Where(c => c.IsPublic == searchDto.IsPublic);

        if (searchDto.FromDate.HasValue)
            query = query.Where(c => c.RaisedAt >= searchDto.FromDate);

        if (searchDto.ToDate.HasValue)
            query = query.Where(c => c.RaisedAt <= searchDto.ToDate);

        if (searchDto.Unassigned == true)
            query = query.Where(c => c.AssignedTo == null);

        if (searchDto.IsOverdue == true)
            query = query.Where(c => c.Status != "Closed" && c.Status != "Resolved" 
                && c.ExpectedResolutionDate < DateTime.UtcNow);

        if (!string.IsNullOrEmpty(searchDto.SearchText))
        {
            var searchText = searchDto.SearchText.ToLower();
            query = query.Where(c => 
                c.ComplaintNumber.ToLower().Contains(searchText) ||
                c.Subject.ToLower().Contains(searchText) ||
                c.Description.ToLower().Contains(searchText));
        }

        if (!string.IsNullOrEmpty(searchDto.Tags))
        {
            var tags = searchDto.Tags.Split(',').Select(t => t.Trim().ToLower());
            query = query.Where(c => c.Tags != null && tags.Any(t => c.Tags.ToLower().Contains(t)));
        }

        // Get total count
        var totalCount = await query.CountAsync();

        // Apply sorting
        query = searchDto.SortBy?.ToLower() switch
        {
            "complaintnumber" => searchDto.SortDescending 
                ? query.OrderByDescending(c => c.ComplaintNumber) 
                : query.OrderBy(c => c.ComplaintNumber),
            "subject" => searchDto.SortDescending 
                ? query.OrderByDescending(c => c.Subject) 
                : query.OrderBy(c => c.Subject),
            "priority" => searchDto.SortDescending 
                ? query.OrderByDescending(c => c.Priority) 
                : query.OrderBy(c => c.Priority),
            "status" => searchDto.SortDescending 
                ? query.OrderByDescending(c => c.Status) 
                : query.OrderBy(c => c.Status),
            "raisedat" => searchDto.SortDescending 
                ? query.OrderByDescending(c => c.RaisedAt) 
                : query.OrderBy(c => c.RaisedAt),
            _ => searchDto.SortDescending 
                ? query.OrderByDescending(c => c.RaisedAt) 
                : query.OrderBy(c => c.RaisedAt)
        };

        // Apply pagination
        var complaints = await query
            .Skip((searchDto.Page - 1) * searchDto.PageSize)
            .Take(searchDto.PageSize)
            .ToListAsync();

        return new ComplaintSearchResultDto
        {
            Items = complaints.Select(MapToComplaintSummaryDto).ToList(),
            TotalCount = totalCount,
            PageNumber = searchDto.Page,
            PageSize = searchDto.PageSize,
            TotalPages = (int)Math.Ceiling(totalCount / (double)searchDto.PageSize)
        };
    }

    public async Task<List<ComplaintSummaryDto>> GetMyComplaintsAsync(Guid societyId, Guid userId)
    {
        var complaints = await _context.Complaints
            .Include(c => c.Category)
            .Include(c => c.AssignedToUser)
            .Where(c => c.SocietyId == societyId && c.RaisedBy == userId)
            .OrderByDescending(c => c.RaisedAt)
            .ToListAsync();

        return complaints.Select(MapToComplaintSummaryDto).ToList();
    }

    public async Task<List<ComplaintSummaryDto>> GetAssignedComplaintsAsync(Guid societyId, Guid userId)
    {
        var complaints = await _context.Complaints
            .Include(c => c.Category)
            .Include(c => c.RaisedByUser)
            .Where(c => c.SocietyId == societyId && c.AssignedTo == userId && c.Status != "Closed")
            .OrderByDescending(c => c.Priority)
            .ThenByDescending(c => c.RaisedAt)
            .ToListAsync();

        return complaints.Select(MapToComplaintSummaryDto).ToList();
    }

    #endregion

    #region Categories

    public async Task<ComplaintCategoryDto?> CreateCategoryAsync(
        Guid societyId, CreateComplaintCategoryDto dto, Guid userId)
    {
        // Check for duplicate name
        var exists = await _context.ComplaintCategories
            .AnyAsync(c => c.SocietyId == societyId && c.Name == dto.Name);

        if (exists)
        {
            _logger.LogWarning("Category with name {Name} already exists for society: {SocietyId}", 
                dto.Name, societyId);
            return null;
        }

        var category = new ComplaintCategory
        {
            CategoryId = Guid.NewGuid(),
            SocietyId = societyId,
            ParentCategoryId = dto.ParentCategoryId,
            Name = dto.Name,
            Description = dto.Description,
            Icon = dto.Icon,
            ColorCode = dto.ColorCode,
            DefaultPriority = dto.DefaultPriority,
            SlaHours = dto.SlaHours,
            DefaultAssigneeId = dto.DefaultAssigneeId,
            AutoAssign = dto.AutoAssign,
            DisplayOrder = dto.DisplayOrder,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = userId
        };

        _context.ComplaintCategories.Add(category);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Complaint category created: {CategoryName} for society: {SocietyId}", 
            dto.Name, societyId);

        return await GetCategoryDtoAsync(category.CategoryId);
    }

    public async Task<ComplaintCategoryDto?> UpdateCategoryAsync(
        Guid categoryId, UpdateComplaintCategoryDto dto, Guid userId)
    {
        var category = await _context.ComplaintCategories.FindAsync(categoryId);
        if (category == null)
            return null;

        if (dto.ParentCategoryId.HasValue)
            category.ParentCategoryId = dto.ParentCategoryId;

        if (!string.IsNullOrEmpty(dto.Name))
            category.Name = dto.Name;

        if (dto.Description != null)
            category.Description = dto.Description;

        if (dto.Icon != null)
            category.Icon = dto.Icon;

        if (dto.ColorCode != null)
            category.ColorCode = dto.ColorCode;

        if (dto.DefaultPriority.HasValue)
            category.DefaultPriority = dto.DefaultPriority.Value;

        if (dto.SlaHours.HasValue)
            category.SlaHours = dto.SlaHours.Value;

        if (dto.DefaultAssigneeId.HasValue)
            category.DefaultAssigneeId = dto.DefaultAssigneeId;

        if (dto.AutoAssign.HasValue)
            category.AutoAssign = dto.AutoAssign.Value;

        if (dto.DisplayOrder.HasValue)
            category.DisplayOrder = dto.DisplayOrder.Value;

        if (dto.IsActive.HasValue)
            category.IsActive = dto.IsActive.Value;

        category.UpdatedAt = DateTime.UtcNow;
        category.UpdatedBy = userId;

        await _context.SaveChangesAsync();

        return await GetCategoryDtoAsync(categoryId);
    }

    public async Task<List<ComplaintCategoryDto>> GetCategoriesAsync(Guid societyId, bool includeInactive = false)
    {
        var query = _context.ComplaintCategories
            .Include(c => c.ParentCategory)
            .Include(c => c.DefaultAssignee)
            .Include(c => c.SubCategories)
            .Where(c => c.SocietyId == societyId && c.ParentCategoryId == null);

        if (!includeInactive)
            query = query.Where(c => c.IsActive);

        var categories = await query
            .OrderBy(c => c.DisplayOrder)
            .ThenBy(c => c.Name)
            .ToListAsync();

        var result = new List<ComplaintCategoryDto>();
        foreach (var category in categories)
        {
            var dto = await GetCategoryDtoAsync(category.CategoryId);
            if (dto != null)
                result.Add(dto);
        }

        return result;
    }

    public async Task<bool> DeleteCategoryAsync(Guid categoryId, Guid userId)
    {
        var category = await _context.ComplaintCategories
            .Include(c => c.Complaints)
            .Include(c => c.SubCategories)
            .FirstOrDefaultAsync(c => c.CategoryId == categoryId);

        if (category == null)
            return false;

        // Don't delete if has complaints or subcategories
        if (category.Complaints.Count > 0)
        {
            _logger.LogWarning("Cannot delete category with complaints: {CategoryId}", categoryId);
            return false;
        }

        if (category.SubCategories.Count > 0)
        {
            _logger.LogWarning("Cannot delete category with subcategories: {CategoryId}", categoryId);
            return false;
        }

        _context.ComplaintCategories.Remove(category);
        await _context.SaveChangesAsync();

        _logger.LogInformation("Complaint category deleted: {CategoryId} by user: {UserId}", categoryId, userId);

        return true;
    }

    #endregion

    #region Statistics

    public async Task<ComplaintStatisticsDto> GetStatisticsAsync(
        Guid societyId, DateTime? fromDate, DateTime? toDate)
    {
        var query = _context.Complaints.Where(c => c.SocietyId == societyId);

        if (fromDate.HasValue)
            query = query.Where(c => c.RaisedAt >= fromDate);

        if (toDate.HasValue)
            query = query.Where(c => c.RaisedAt <= toDate);

        var complaints = await query.ToListAsync();
        var society = await _context.Societies.FindAsync(societyId);

        var stats = new ComplaintStatisticsDto
        {
            SocietyId = societyId,
            SocietyName = society?.Name,
            PeriodStart = fromDate,
            PeriodEnd = toDate,
            TotalComplaints = complaints.Count,
            OpenComplaints = complaints.Count(c => c.Status == "Open"),
            InProgressComplaints = complaints.Count(c => c.Status == "InProgress"),
            OnHoldComplaints = complaints.Count(c => c.Status == "OnHold"),
            ResolvedComplaints = complaints.Count(c => c.Status == "Resolved"),
            ClosedComplaints = complaints.Count(c => c.Status == "Closed"),
            EscalatedComplaints = complaints.Count(c => c.IsEscalated),
            SlaBreachedComplaints = complaints.Count(c => c.SlaBreach),
            ByUrgency = complaints.GroupBy(c => c.Urgency)
                .ToDictionary(g => g.Key, g => g.Count())
        };

        // By category
        var byCategory = await _context.Complaints
            .Where(c => c.SocietyId == societyId)
            .GroupBy(c => new { c.CategoryId, c.Category!.Name })
            .Select(g => new CategoryComplaintCountDto
            {
                CategoryId = g.Key.CategoryId,
                CategoryName = g.Key.Name,
                TotalCount = g.Count(),
                OpenCount = g.Count(c => c.Status == "Open" || c.Status == "InProgress"),
                ResolvedCount = g.Count(c => c.Status == "Resolved" || c.Status == "Closed")
            })
            .ToListAsync();

        stats.ByCategory = byCategory;

        // Calculate averages
        var resolvedComplaints = complaints.Where(c => c.ResolvedAt.HasValue).ToList();
        if (resolvedComplaints.Count > 0)
        {
            stats.AverageResolutionTimeHours = resolvedComplaints
                .Average(c => (c.ResolvedAt!.Value - c.RaisedAt).TotalHours);

            var withFeedback = resolvedComplaints.Where(c => c.IsSatisfied.HasValue).ToList();
            if (withFeedback.Count > 0)
            {
                stats.CustomerSatisfactionRate = withFeedback.Count(c => c.IsSatisfied == true) * 100.0 / withFeedback.Count;
                
                var withRating = withFeedback.Where(c => c.Rating.HasValue).ToList();
                if (withRating.Count > 0)
                    stats.AverageRating = withRating.Average(c => c.Rating!.Value);
            }
        }

        // SLA compliance rate
        if (complaints.Count > 0)
        {
            var closedOrResolved = complaints.Where(c => c.Status is "Resolved" or "Closed").ToList();
            if (closedOrResolved.Count > 0)
            {
                stats.SlaComplianceRate = closedOrResolved.Count(c => !c.SlaBreach) * 100.0 / closedOrResolved.Count;
            }
        }

        return stats;
    }

    #endregion

    #region Helper Methods

    private static int CalculatePriority(string urgency, int categoryDefaultPriority)
    {
        var urgencyWeight = urgency switch
        {
            "Critical" => -2,
            "High" => -1,
            "Medium" => 0,
            "Low" => 1,
            _ => 0
        };

        return Math.Clamp(categoryDefaultPriority + urgencyWeight, 1, 5);
    }

    private static bool IsValidStatusTransition(string currentStatus, string newStatus)
    {
        return (currentStatus, newStatus) switch
        {
            ("Open", "InProgress") => true,
            ("Open", "OnHold") => true,
            ("Open", "Resolved") => true,
            ("Open", "Closed") => true,
            ("InProgress", "OnHold") => true,
            ("InProgress", "Resolved") => true,
            ("InProgress", "Closed") => true,
            ("OnHold", "InProgress") => true,
            ("OnHold", "Resolved") => true,
            ("OnHold", "Closed") => true,
            ("Resolved", "Closed") => true,
            ("Resolved", "Reopened") => true,
            ("Closed", "Reopened") => true,
            ("Reopened", "InProgress") => true,
            ("Reopened", "Resolved") => true,
            ("Reopened", "Closed") => true,
            _ => false
        };
    }

    private async Task AddStatusHistoryAsync(
        Guid complaintId, string oldStatus, string newStatus, string? reason, Guid userId,
        string? oldSubStatus = null, string? newSubStatus = null)
    {
        // Calculate time in old status
        int timeInOldStatus = 0;
        var lastHistory = await _context.Set<ComplaintStatusHistory>()
            .Where(h => h.ComplaintId == complaintId)
            .OrderByDescending(h => h.ChangedAt)
            .FirstOrDefaultAsync();

        if (lastHistory != null)
        {
            timeInOldStatus = (int)(DateTime.UtcNow - lastHistory.ChangedAt).TotalMinutes;
        }

        var history = new ComplaintStatusHistory
        {
            HistoryId = Guid.NewGuid(),
            ComplaintId = complaintId,
            OldStatus = oldStatus,
            NewStatus = newStatus,
            OldSubStatus = oldSubStatus,
            NewSubStatus = newSubStatus,
            Reason = reason,
            TimeInOldStatusMinutes = timeInOldStatus,
            ChangedAt = DateTime.UtcNow,
            ChangedBy = userId
        };

        _context.Set<ComplaintStatusHistory>().Add(history);
        await _context.SaveChangesAsync();
    }

    private async Task AddAssignmentHistoryAsync(
        Guid complaintId, Guid? oldAssigneeId, Guid? newAssigneeId, string? reason, Guid userId)
    {
        var history = new ComplaintAssignmentHistory
        {
            HistoryId = Guid.NewGuid(),
            ComplaintId = complaintId,
            OldAssigneeId = oldAssigneeId,
            NewAssigneeId = newAssigneeId,
            Reason = reason,
            AssignedAt = DateTime.UtcNow,
            AssignedBy = userId
        };

        _context.Set<ComplaintAssignmentHistory>().Add(history);
        await _context.SaveChangesAsync();
    }

    private async Task<ComplaintAttachmentDto?> UploadAttachmentAsync(
        Guid complaintId, ComplaintAttachmentUploadDto dto, Guid userId, 
        bool isInitial, Guid? commentId = null)
    {
        try
        {
            // Validate content type
            var fileType = GetFileType(dto.ContentType);
            if (string.IsNullOrEmpty(fileType))
            {
                _logger.LogWarning("Invalid content type: {ContentType}", dto.ContentType);
                return null;
            }

            // Decode base64
            var fileBytes = Convert.FromBase64String(dto.FileContent);

            // Validate file size
            if (fileBytes.Length > MaxFileSize)
            {
                _logger.LogWarning("File too large: {Size} bytes", fileBytes.Length);
                return null;
            }

            // Generate unique filename
            var extension = Path.GetExtension(dto.FileName);
            var fileName = $"{complaintId}/{Guid.NewGuid()}{extension}";

            // Upload to blob storage
            using var stream = new MemoryStream(fileBytes);
            var uploadResult = await _blobStorageService.UploadFileAsync(
                ComplaintsContainer, fileName, stream, dto.ContentType);

            if (!uploadResult.Success || string.IsNullOrEmpty(uploadResult.FileUrl))
            {
                _logger.LogError("Failed to upload attachment to blob storage for complaint: {ComplaintId}", complaintId);
                return null;
            }

            var attachment = new ComplaintAttachment
            {
                AttachmentId = Guid.NewGuid(),
                ComplaintId = complaintId,
                FileName = fileName,
                OriginalFileName = dto.FileName,
                ContentType = dto.ContentType,
                FileType = fileType,
                FileSize = fileBytes.Length,
                BlobUrl = uploadResult.FileUrl,
                ContainerName = ComplaintsContainer,
                Description = dto.Description,
                IsInitialAttachment = isInitial,
                CommentId = commentId,
                UploadedAt = DateTime.UtcNow,
                UploadedBy = userId
            };

            _context.Set<ComplaintAttachment>().Add(attachment);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Attachment uploaded for complaint: {ComplaintId}, file: {FileName}", 
                complaintId, dto.FileName);

            return MapToAttachmentDto(attachment);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading attachment for complaint: {ComplaintId}", complaintId);
            return null;
        }
    }

    private static string GetFileType(string contentType)
    {
        if (AllowedImageTypes.Contains(contentType))
            return "Image";
        if (AllowedVideoTypes.Contains(contentType))
            return "Video";
        if (AllowedDocumentTypes.Contains(contentType))
            return "Document";
        return string.Empty;
    }

    private static string FormatFileSize(long bytes)
    {
        string[] sizes = ["B", "KB", "MB", "GB"];
        double len = bytes;
        int order = 0;
        while (len >= 1024 && order < sizes.Length - 1)
        {
            order++;
            len /= 1024;
        }
        return $"{len:0.##} {sizes[order]}";
    }

    private static string FormatTimeSpan(int minutes)
    {
        if (minutes < 60)
            return $"{minutes}m";
        if (minutes < 1440)
            return $"{minutes / 60}h {minutes % 60}m";
        return $"{minutes / 1440}d {(minutes % 1440) / 60}h";
    }

    private static string FormatAge(DateTime raisedAt)
    {
        var age = DateTime.UtcNow - raisedAt;
        if (age.TotalMinutes < 60)
            return $"{(int)age.TotalMinutes} minutes ago";
        if (age.TotalHours < 24)
            return $"{(int)age.TotalHours} hours ago";
        if (age.TotalDays < 7)
            return $"{(int)age.TotalDays} days ago";
        return raisedAt.ToString("MMM dd, yyyy");
    }

    private ComplaintDto MapToComplaintDto(Complaint complaint, bool includeDetails)
    {
        var isOverdue = complaint.Status is not ("Closed" or "Resolved") 
            && complaint.ExpectedResolutionDate.HasValue 
            && DateTime.UtcNow > complaint.ExpectedResolutionDate;

        var dto = new ComplaintDto
        {
            ComplaintId = complaint.ComplaintId,
            SocietyId = complaint.SocietyId,
            SocietyName = complaint.Society?.Name ?? string.Empty,
            UnitId = complaint.UnitId,
            UnitNumber = complaint.Unit?.UnitNumber,
            BuildingId = complaint.BuildingId,
            BuildingName = complaint.Building?.Name,
            CategoryId = complaint.CategoryId,
            CategoryName = complaint.Category?.Name ?? string.Empty,
            CategoryIcon = complaint.Category?.Icon,
            CategoryColorCode = complaint.Category?.ColorCode,
            ComplaintNumber = complaint.ComplaintNumber,
            Subject = complaint.Subject,
            Description = complaint.Description,
            Urgency = complaint.Urgency,
            Priority = complaint.Priority,
            Status = complaint.Status,
            SubStatus = complaint.SubStatus,
            Location = complaint.Location,
            RaisedBy = complaint.RaisedBy,
            RaisedByName = complaint.RaisedByUser?.FullName ?? string.Empty,
            RaisedByPhone = complaint.RaisedByUser?.Mobile,
            RaisedAt = complaint.RaisedAt,
            // Assignment fields
            AssignmentType = complaint.AssignmentType,
            AssignedTo = complaint.AssignedTo,
            AssignedToName = complaint.AssignedToUser?.FullName,
            AssignedVendorId = complaint.AssignedVendorId,
            AssignedVendorName = complaint.AssignedVendor?.Name,
            AssignedAt = complaint.AssignedAt,
            AssignmentNotes = complaint.AssignmentNotes,
            ScheduledVisitDate = complaint.ScheduledVisitDate,
            ExpectedResolutionDate = complaint.ExpectedResolutionDate,
            ResolvedAt = complaint.ResolvedAt,
            ResolvedBy = complaint.ResolvedBy,
            ResolvedByName = complaint.ResolvedByUser?.FullName,
            ResolutionNotes = complaint.ResolutionNotes,
            ClosedAt = complaint.ClosedAt,
            ClosedBy = complaint.ClosedBy,
            ClosedByName = complaint.ClosedByUser?.FullName,
            IsSatisfied = complaint.IsSatisfied,
            Rating = complaint.Rating,
            Feedback = complaint.Feedback,
            IsEscalated = complaint.IsEscalated,
            EscalationLevel = complaint.EscalationLevel,
            EscalatedAt = complaint.EscalatedAt,
            EscalationReason = complaint.EscalationReason,
            ReopenCount = complaint.ReopenCount,
            IsPublic = complaint.IsPublic,
            Tags = complaint.Tags,
            RelatedComplaintId = complaint.RelatedComplaintId,
            RelatedComplaintNumber = complaint.RelatedComplaint?.ComplaintNumber,
            SlaBreach = complaint.SlaBreach,
            TimeSpentMinutes = complaint.TimeSpentMinutes,
            TimeSpentFormatted = FormatTimeSpan(complaint.TimeSpentMinutes),
            EstimatedCost = complaint.EstimatedCost,
            ActualCost = complaint.ActualCost,
            AttachmentCount = complaint.Attachments?.Count ?? 0,
            CommentCount = complaint.Comments?.Count(c => !c.IsDeleted) ?? 0,
            CreatedAt = complaint.CreatedAt,
            UpdatedAt = complaint.UpdatedAt,
            AgeFormatted = FormatAge(complaint.RaisedAt),
            IsOverdue = isOverdue
        };

        if (isOverdue && complaint.ExpectedResolutionDate.HasValue)
        {
            var overdueDuration = DateTime.UtcNow - complaint.ExpectedResolutionDate.Value;
            dto.SlaRemainingFormatted = $"Overdue by {FormatTimeSpan((int)overdueDuration.TotalMinutes)}";
        }
        else if (complaint.ExpectedResolutionDate.HasValue && complaint.Status is not ("Closed" or "Resolved"))
        {
            var remaining = complaint.ExpectedResolutionDate.Value - DateTime.UtcNow;
            dto.SlaRemainingFormatted = $"{FormatTimeSpan((int)remaining.TotalMinutes)} remaining";
        }

        if (includeDetails)
        {
            dto.Attachments = complaint.Attachments?.Select(MapToAttachmentDto).ToList() ?? [];
            dto.Comments = complaint.Comments?
                .Where(c => !c.IsDeleted && c.ParentCommentId == null)
                .Select(c => MapToCommentDto(c, complaint.Comments!))
                .ToList() ?? [];
            dto.StatusHistory = complaint.StatusHistory?
                .OrderByDescending(h => h.ChangedAt)
                .Select(MapToStatusHistoryDto)
                .ToList() ?? [];
            dto.AssignmentHistory = complaint.AssignmentHistory?
                .OrderByDescending(h => h.AssignedAt)
                .Select(MapToAssignmentHistoryDto)
                .ToList() ?? [];
        }

        return dto;
    }

    private ComplaintSummaryDto MapToComplaintSummaryDto(Complaint complaint)
    {
        var isOverdue = complaint.Status is not ("Closed" or "Resolved")
            && complaint.ExpectedResolutionDate.HasValue
            && DateTime.UtcNow > complaint.ExpectedResolutionDate;

        return new ComplaintSummaryDto
        {
            ComplaintId = complaint.ComplaintId,
            ComplaintNumber = complaint.ComplaintNumber,
            Subject = complaint.Subject,
            CategoryName = complaint.Category?.Name ?? string.Empty,
            CategoryIcon = complaint.Category?.Icon,
            CategoryColorCode = complaint.Category?.ColorCode,
            Urgency = complaint.Urgency,
            Priority = complaint.Priority,
            Status = complaint.Status,
            SubStatus = complaint.SubStatus,
            RaisedByName = complaint.RaisedByUser?.FullName ?? string.Empty,
            RaisedAt = complaint.RaisedAt,
            AssignedToName = complaint.AssignedToUser?.FullName,
            ExpectedResolutionDate = complaint.ExpectedResolutionDate,
            IsEscalated = complaint.IsEscalated,
            SlaBreach = complaint.SlaBreach,
            AttachmentCount = complaint.Attachments?.Count ?? 0,
            CommentCount = complaint.Comments?.Count(c => !c.IsDeleted) ?? 0,
            AgeFormatted = FormatAge(complaint.RaisedAt),
            IsOverdue = isOverdue
        };
    }

    private static ComplaintAttachmentDto MapToAttachmentDto(ComplaintAttachment attachment)
    {
        return new ComplaintAttachmentDto
        {
            AttachmentId = attachment.AttachmentId,
            ComplaintId = attachment.ComplaintId,
            FileName = attachment.FileName,
            OriginalFileName = attachment.OriginalFileName,
            ContentType = attachment.ContentType,
            FileType = attachment.FileType,
            FileSize = attachment.FileSize,
            FileSizeFormatted = FormatFileSize(attachment.FileSize),
            BlobUrl = attachment.BlobUrl,
            ThumbnailUrl = attachment.ThumbnailUrl,
            Description = attachment.Description,
            DisplayOrder = attachment.DisplayOrder,
            IsInitialAttachment = attachment.IsInitialAttachment,
            CommentId = attachment.CommentId,
            UploadedAt = attachment.UploadedAt,
            UploadedBy = attachment.UploadedBy,
            UploadedByName = attachment.UploadedByUser?.FullName
        };
    }

    private ComplaintCommentDto MapToCommentDto(ComplaintComment comment, ICollection<ComplaintComment> allComments)
    {
        return new ComplaintCommentDto
        {
            CommentId = comment.CommentId,
            ComplaintId = comment.ComplaintId,
            ParentCommentId = comment.ParentCommentId,
            Content = comment.Content,
            CommentType = comment.CommentType,
            IsInternal = comment.IsInternal,
            IsVisibleToRaiser = comment.IsVisibleToRaiser,
            IsSystemGenerated = comment.IsSystemGenerated,
            CreatedAt = comment.CreatedAt,
            CreatedBy = comment.CreatedBy,
            CreatedByName = comment.CreatedByUser?.FullName,
            UpdatedAt = comment.UpdatedAt,
            IsEdited = comment.UpdatedAt.HasValue,
            Attachments = comment.Attachments?.Select(MapToAttachmentDto).ToList() ?? [],
            Replies = allComments
                .Where(c => c.ParentCommentId == comment.CommentId && !c.IsDeleted)
                .Select(c => MapToCommentDto(c, allComments))
                .ToList()
        };
    }

    private static ComplaintStatusHistoryDto MapToStatusHistoryDto(ComplaintStatusHistory history)
    {
        return new ComplaintStatusHistoryDto
        {
            HistoryId = history.HistoryId,
            OldStatus = history.OldStatus,
            NewStatus = history.NewStatus,
            OldSubStatus = history.OldSubStatus,
            NewSubStatus = history.NewSubStatus,
            Reason = history.Reason,
            TimeInOldStatusMinutes = history.TimeInOldStatusMinutes,
            TimeInOldStatusFormatted = FormatTimeSpan(history.TimeInOldStatusMinutes),
            ChangedAt = history.ChangedAt,
            ChangedBy = history.ChangedBy,
            ChangedByName = history.ChangedByUser?.FullName ?? string.Empty
        };
    }

    private static ComplaintAssignmentHistoryDto MapToAssignmentHistoryDto(ComplaintAssignmentHistory history)
    {
        return new ComplaintAssignmentHistoryDto
        {
            HistoryId = history.HistoryId,
            AssignmentType = history.AssignmentType,
            OldAssigneeId = history.OldAssigneeId,
            OldAssigneeName = history.OldAssignee?.FullName,
            NewAssigneeId = history.NewAssigneeId,
            NewAssigneeName = history.NewAssignee?.FullName,
            OldVendorId = history.OldVendorId,
            OldVendorName = history.OldVendor?.Name,
            NewVendorId = history.NewVendorId,
            NewVendorName = history.NewVendor?.Name,
            Reason = history.Reason,
            Notes = history.Notes,
            ScheduledVisitDate = history.ScheduledVisitDate,
            NotificationSent = history.NotificationSent,
            AssignedAt = history.AssignedAt,
            AssignedBy = history.AssignedBy,
            AssignedByName = history.AssignedByUser?.FullName ?? string.Empty
        };
    }

    private async Task<ComplaintCommentDto?> GetCommentDtoAsync(Guid commentId)
    {
        var comment = await _context.Set<ComplaintComment>()
            .Include(c => c.CreatedByUser)
            .Include(c => c.Attachments).ThenInclude(a => a.UploadedByUser)
            .FirstOrDefaultAsync(c => c.CommentId == commentId);

        if (comment == null)
            return null;

        return MapToCommentDto(comment, []);
    }

    private async Task<ComplaintCategoryDto?> GetCategoryDtoAsync(Guid categoryId)
    {
        var category = await _context.ComplaintCategories
            .Include(c => c.ParentCategory)
            .Include(c => c.DefaultAssignee)
            .Include(c => c.SubCategories.Where(s => s.IsActive))
            .Include(c => c.Complaints)
            .FirstOrDefaultAsync(c => c.CategoryId == categoryId);

        if (category == null)
            return null;

        return new ComplaintCategoryDto
        {
            CategoryId = category.CategoryId,
            SocietyId = category.SocietyId,
            ParentCategoryId = category.ParentCategoryId,
            ParentCategoryName = category.ParentCategory?.Name,
            Name = category.Name,
            Description = category.Description,
            Icon = category.Icon,
            ColorCode = category.ColorCode,
            DefaultPriority = category.DefaultPriority,
            SlaHours = category.SlaHours,
            DefaultAssigneeId = category.DefaultAssigneeId,
            DefaultAssigneeName = category.DefaultAssignee?.FullName,
            AutoAssign = category.AutoAssign,
            DisplayOrder = category.DisplayOrder,
            IsActive = category.IsActive,
            ComplaintCount = category.Complaints.Count,
            OpenComplaintCount = category.Complaints.Count(c => c.Status is "Open" or "InProgress"),
            CreatedAt = category.CreatedAt,
            SubCategories = category.SubCategories
                .OrderBy(s => s.DisplayOrder)
                .Select(s => new ComplaintCategoryDto
                {
                    CategoryId = s.CategoryId,
                    SocietyId = s.SocietyId,
                    ParentCategoryId = s.ParentCategoryId,
                    Name = s.Name,
                    Description = s.Description,
                    Icon = s.Icon,
                    ColorCode = s.ColorCode,
                    DefaultPriority = s.DefaultPriority,
                    SlaHours = s.SlaHours,
                    AutoAssign = s.AutoAssign,
                    DisplayOrder = s.DisplayOrder,
                    IsActive = s.IsActive,
                    CreatedAt = s.CreatedAt
                })
                .ToList()
        };
    }

    #endregion

    #region Enhanced Comments with Mentions and Reactions

    public async Task<EnhancedCommentDto?> AddCommentWithMentionsAsync(
        Guid complaintId, AddCommentWithMentionsDto dto, Guid userId)
    {
        var complaint = await _context.Complaints
            .Include(c => c.RaisedByUser)
            .FirstOrDefaultAsync(c => c.ComplaintId == complaintId);

        if (complaint == null)
            return null;

        var comment = new ComplaintComment
        {
            CommentId = Guid.NewGuid(),
            ComplaintId = complaintId,
            ParentCommentId = dto.ParentCommentId,
            Content = dto.Content,
            CommentType = dto.IsInternal ? "Note" : "Comment",
            IsInternal = dto.IsInternal,
            IsVisibleToRaiser = !dto.IsInternal,
            IsSystemGenerated = false,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = userId
        };

        _context.ComplaintComments.Add(comment);

        // Process mentions
        if (dto.MentionedUserIds?.Count > 0)
        {
            foreach (var mentionedUserId in dto.MentionedUserIds.Distinct())
            {
                var mention = new ComplaintCommentMention
                {
                    MentionId = Guid.NewGuid(),
                    CommentId = comment.CommentId,
                    MentionedUserId = mentionedUserId,
                    NotificationSent = false,
                    IsRead = false,
                    CreatedAt = DateTime.UtcNow
                };
                _context.ComplaintCommentMentions.Add(mention);
            }
        }

        // Update reply count on parent comment
        if (dto.ParentCommentId.HasValue)
        {
            var parentComment = await _context.ComplaintComments
                .FirstOrDefaultAsync(c => c.CommentId == dto.ParentCommentId.Value);
            if (parentComment != null)
            {
                parentComment.ReplyCount++;
            }
        }

        // Log activity
        await LogActivityAsync(complaintId, "Commented", "Comment", 
            dto.IsInternal ? "Internal note added" : "Comment added",
            dto.Content.Length > 100 ? dto.Content[..100] + "..." : dto.Content,
            relatedEntityType: "Comment", relatedEntityId: comment.CommentId,
            isVisibleToRaiser: !dto.IsInternal, userId: userId);

        await _context.SaveChangesAsync();

        return await GetEnhancedCommentDtoAsync(comment.CommentId, userId);
    }

    public async Task<CommentThreadDto> GetCommentThreadAsync(
        Guid complaintId, Guid userId, int page = 1, int pageSize = 20)
    {
        var complaint = await _context.Complaints
            .FirstOrDefaultAsync(c => c.ComplaintId == complaintId);

        if (complaint == null)
            return new CommentThreadDto { ComplaintId = complaintId };

        var isRaiser = complaint.RaisedBy == userId;
        var isStaff = await IsStaffOrAdminAsync(userId);

        var commentsQuery = _context.ComplaintComments
            .Where(c => c.ComplaintId == complaintId && !c.IsDeleted);

        // Filter internal comments for non-staff
        if (!isStaff)
        {
            commentsQuery = commentsQuery.Where(c => !c.IsInternal);
        }

        // Also filter by visibility for raisers
        if (isRaiser && !isStaff)
        {
            commentsQuery = commentsQuery.Where(c => c.IsVisibleToRaiser);
        }

        var totalComments = await commentsQuery.CountAsync();
        var totalRootComments = await commentsQuery.CountAsync(c => c.ParentCommentId == null);

        // Get root comments with pagination
        var rootComments = await commentsQuery
            .Where(c => c.ParentCommentId == null)
            .Include(c => c.CreatedByUser)
            .Include(c => c.Mentions).ThenInclude(m => m.MentionedUser)
            .Include(c => c.Reactions)
            .Include(c => c.Attachments)
            .OrderByDescending(c => c.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        // Get unread count for this user
        var unreadCount = await _context.ComplaintCommentMentions
            .CountAsync(m => m.Comment!.ComplaintId == complaintId && 
                            m.MentionedUserId == userId && 
                            !m.IsRead);

        var commentDtos = new List<EnhancedCommentDto>();
        foreach (var comment in rootComments)
        {
            var dto = await MapToEnhancedCommentDtoAsync(comment, userId, loadReplies: true);
            commentDtos.Add(dto);
        }

        return new CommentThreadDto
        {
            ComplaintId = complaintId,
            ComplaintNumber = complaint.ComplaintNumber,
            TotalComments = totalComments,
            TotalRootComments = totalRootComments,
            UnreadCount = unreadCount,
            Comments = commentDtos,
            HasMore = page * pageSize < totalRootComments,
            Page = page,
            PageSize = pageSize
        };
    }

    public async Task<bool> AddReactionAsync(Guid commentId, AddReactionDto dto, Guid userId)
    {
        var comment = await _context.ComplaintComments
            .FirstOrDefaultAsync(c => c.CommentId == commentId && !c.IsDeleted);

        if (comment == null)
            return false;

        // Check if user already reacted with this type
        var existingReaction = await _context.ComplaintCommentReactions
            .FirstOrDefaultAsync(r => r.CommentId == commentId && 
                                     r.UserId == userId && 
                                     r.ReactionType == dto.ReactionType);

        if (existingReaction != null)
            return true; // Already reacted

        var reaction = new ComplaintCommentReaction
        {
            ReactionId = Guid.NewGuid(),
            CommentId = commentId,
            UserId = userId,
            ReactionType = dto.ReactionType,
            CreatedAt = DateTime.UtcNow
        };

        _context.ComplaintCommentReactions.Add(reaction);
        comment.ReactionCount++;
        await _context.SaveChangesAsync();

        return true;
    }

    public async Task<bool> RemoveReactionAsync(Guid commentId, string reactionType, Guid userId)
    {
        var reaction = await _context.ComplaintCommentReactions
            .FirstOrDefaultAsync(r => r.CommentId == commentId && 
                                     r.UserId == userId && 
                                     r.ReactionType == reactionType);

        if (reaction == null)
            return false;

        var comment = await _context.ComplaintComments
            .FirstOrDefaultAsync(c => c.CommentId == commentId);

        if (comment != null)
        {
            comment.ReactionCount = Math.Max(0, comment.ReactionCount - 1);
        }

        _context.ComplaintCommentReactions.Remove(reaction);
        await _context.SaveChangesAsync();

        return true;
    }

    public async Task<MarkCommentsReadResponseDto> MarkCommentsReadAsync(
        Guid complaintId, MarkCommentsReadDto dto, Guid userId)
    {
        var markedCount = 0;

        if (dto.CommentIds?.Count > 0)
        {
            // Mark specific comments as read
            var commentIds = dto.CommentIds;
            var unreadMentions = await _context.ComplaintCommentMentions
                .Where(m => commentIds.Contains(m.CommentId) && 
                           m.MentionedUserId == userId && 
                           !m.IsRead)
                .ToListAsync();

            foreach (var mention in unreadMentions)
            {
                mention.IsRead = true;
                mention.ReadAt = DateTime.UtcNow;
                markedCount++;
            }

            // Also mark read status for comment visibility tracking
            var existingReadStatuses = await _context.ComplaintCommentReadStatuses
                .Where(rs => commentIds.Contains(rs.CommentId) && rs.UserId == userId)
                .Select(rs => rs.CommentId)
                .ToListAsync();

            var newReadStatuses = commentIds
                .Except(existingReadStatuses)
                .Select(commentId => new ComplaintCommentReadStatus
                {
                    ReadStatusId = Guid.NewGuid(),
                    CommentId = commentId,
                    UserId = userId,
                    ReadAt = DateTime.UtcNow
                });

            _context.ComplaintCommentReadStatuses.AddRange(newReadStatuses);
        }
        else
        {
            // Mark all comments in complaint as read
            var unreadMentions = await _context.ComplaintCommentMentions
                .Where(m => m.Comment!.ComplaintId == complaintId && 
                           m.MentionedUserId == userId && 
                           !m.IsRead)
                .ToListAsync();

            foreach (var mention in unreadMentions)
            {
                mention.IsRead = true;
                mention.ReadAt = DateTime.UtcNow;
                markedCount++;
            }

            // Get all comment IDs in the complaint
            var allCommentIds = await _context.ComplaintComments
                .Where(c => c.ComplaintId == complaintId && !c.IsDeleted)
                .Select(c => c.CommentId)
                .ToListAsync();

            var existingReadStatuses = await _context.ComplaintCommentReadStatuses
                .Where(rs => rs.Comment!.ComplaintId == complaintId && rs.UserId == userId)
                .Select(rs => rs.CommentId)
                .ToListAsync();

            var newReadStatuses = allCommentIds
                .Except(existingReadStatuses)
                .Select(commentId => new ComplaintCommentReadStatus
                {
                    ReadStatusId = Guid.NewGuid(),
                    CommentId = commentId,
                    UserId = userId,
                    ReadAt = DateTime.UtcNow
                });

            _context.ComplaintCommentReadStatuses.AddRange(newReadStatuses);
        }

        await _context.SaveChangesAsync();

        return new MarkCommentsReadResponseDto
        {
            Success = true,
            MarkedReadCount = markedCount,
            Message = markedCount > 0 
                ? $"Marked {markedCount} comment(s) as read"
                : "All comments were already read"
        };
    }

    public async Task<List<MentionableUserDto>> GetMentionableUsersAsync(Guid complaintId, string? searchTerm)
    {
        var complaint = await _context.Complaints
            .Include(c => c.RaisedByUser)
            .Include(c => c.AssignedToUser)
            .FirstOrDefaultAsync(c => c.ComplaintId == complaintId);

        if (complaint == null)
            return [];

        // Get users who can be mentioned: raiser, assignees, staff who commented, admins
        var mentionableUserIds = new HashSet<Guid>();

        // Add raiser
        mentionableUserIds.Add(complaint.RaisedBy);

        // Add assignee
        if (complaint.AssignedTo.HasValue)
            mentionableUserIds.Add(complaint.AssignedTo.Value);

        // Add users who have commented
        var commentedUserIds = await _context.ComplaintComments
            .Where(c => c.ComplaintId == complaintId && !c.IsDeleted)
            .Select(c => c.CreatedBy)
            .Distinct()
            .ToListAsync();

        foreach (var id in commentedUserIds)
            mentionableUserIds.Add(id);

        // Add admins/staff from the society
        var adminUserIds = await _context.UserRoles
            .Where(ur => ur.Role!.Name == "Admin" || ur.Role.Name == "Staff" || ur.Role.Name == "Manager")
            .Where(ur => ur.User!.SocietyId == complaint.SocietyId)
            .Select(ur => ur.UserId)
            .ToListAsync();

        foreach (var id in adminUserIds)
            mentionableUserIds.Add(id);

        var query = _context.Users
            .Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
            .Where(u => mentionableUserIds.Contains(u.UserId) && u.Status == 1);

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var term = searchTerm.ToLower();
            query = query.Where(u => 
                u.FullName.ToLower().Contains(term) || 
                (u.Email != null && u.Email.ToLower().Contains(term)));
        }

        var users = await query.Take(10).ToListAsync();

        return users.Select(u => new MentionableUserDto
        {
            UserId = u.UserId,
            Name = u.FullName,
            Email = u.Email,
            Role = u.UserRoles.FirstOrDefault()?.Role?.Name,
            DisplayLabel = $"{u.FullName} ({u.UserRoles.FirstOrDefault()?.Role?.Name ?? "User"})"
        }).ToList();
    }

    public async Task<UnreadMentionsDto> GetUnreadMentionsAsync(Guid userId)
    {
        var unreadMentions = await _context.ComplaintCommentMentions
            .Where(m => m.MentionedUserId == userId && !m.IsRead)
            .Include(m => m.Comment!)
                .ThenInclude(c => c.Complaint)
            .Include(m => m.Comment!)
                .ThenInclude(c => c.CreatedByUser)
            .OrderByDescending(m => m.CreatedAt)
            .Take(50)
            .ToListAsync();

        return new UnreadMentionsDto
        {
            TotalUnread = unreadMentions.Count,
            Mentions = unreadMentions.Select(m => new UnreadMentionDto
            {
                MentionId = m.MentionId,
                CommentId = m.CommentId,
                ComplaintId = m.Comment!.ComplaintId,
                ComplaintNumber = m.Comment.Complaint?.ComplaintNumber ?? string.Empty,
                ComplaintSubject = m.Comment.Complaint?.Subject ?? string.Empty,
                CommentContent = m.Comment.Content.Length > 100 
                    ? m.Comment.Content[..100] + "..." 
                    : m.Comment.Content,
                MentionedBy = m.Comment.CreatedBy,
                MentionedByName = m.Comment.CreatedByUser?.FullName ?? string.Empty,
                CreatedAt = m.CreatedAt,
                TimeAgo = GetTimeAgo(m.CreatedAt)
            }).ToList()
        };
    }

    private async Task<EnhancedCommentDto?> GetEnhancedCommentDtoAsync(Guid commentId, Guid currentUserId)
    {
        var comment = await _context.ComplaintComments
            .Include(c => c.CreatedByUser)
            .Include(c => c.Mentions).ThenInclude(m => m.MentionedUser)
            .Include(c => c.Reactions)
            .Include(c => c.Attachments)
            .FirstOrDefaultAsync(c => c.CommentId == commentId);

        if (comment == null)
            return null;

        return await MapToEnhancedCommentDtoAsync(comment, currentUserId, loadReplies: false);
    }

    private async Task<EnhancedCommentDto> MapToEnhancedCommentDtoAsync(
        ComplaintComment comment, Guid currentUserId, bool loadReplies = false)
    {
        var dto = new EnhancedCommentDto
        {
            CommentId = comment.CommentId,
            ComplaintId = comment.ComplaintId,
            ParentCommentId = comment.ParentCommentId,
            Content = comment.Content,
            CommentType = comment.CommentType,
            IsInternal = comment.IsInternal,
            IsVisibleToRaiser = comment.IsVisibleToRaiser,
            IsSystemGenerated = comment.IsSystemGenerated,
            CreatedAt = comment.CreatedAt,
            CreatedBy = comment.CreatedBy,
            CreatedByName = comment.CreatedByUser?.FullName ?? string.Empty,
            CreatedByRole = await GetUserRoleAsync(comment.CreatedBy),
            UpdatedAt = comment.UpdatedAt,
            IsEdited = comment.UpdatedAt.HasValue,
            ReplyCount = comment.ReplyCount,
            ReactionCount = comment.ReactionCount,
            TimeAgo = GetTimeAgo(comment.CreatedAt),
            Mentions = comment.Mentions.Select(m => new CommentMentionDto
            {
                MentionId = m.MentionId,
                MentionedUserId = m.MentionedUserId,
                MentionedUserName = m.MentionedUser?.FullName ?? string.Empty,
                IsRead = m.IsRead,
                ReadAt = m.ReadAt
            }).ToList(),
            ReactionsSummary = comment.Reactions
                .GroupBy(r => r.ReactionType)
                .Select(g => new ReactionSummaryDto
                {
                    ReactionType = g.Key,
                    Count = g.Count(),
                    CurrentUserReacted = g.Any(r => r.UserId == currentUserId)
                }).ToList(),
            Attachments = comment.Attachments.Select(a => new ComplaintAttachmentDto
            {
                AttachmentId = a.AttachmentId,
                ComplaintId = a.ComplaintId,
                FileName = a.FileName,
                OriginalFileName = a.OriginalFileName,
                ContentType = a.ContentType,
                FileType = a.FileType,
                FileSize = a.FileSize,
                FileSizeFormatted = FormatFileSize(a.FileSize),
                BlobUrl = a.BlobUrl,
                ThumbnailUrl = a.ThumbnailUrl,
                Description = a.Description,
                UploadedAt = a.UploadedAt,
                UploadedBy = a.UploadedBy,
                UploadedByName = a.UploadedByUser?.FullName
            }).ToList()
        };

        // Check if current user has read this comment
        dto.IsReadByCurrentUser = await _context.ComplaintCommentReadStatuses
            .AnyAsync(rs => rs.CommentId == comment.CommentId && rs.UserId == currentUserId);

        // Load replies if requested
        if (loadReplies && comment.ReplyCount > 0)
        {
            var replies = await _context.ComplaintComments
                .Where(c => c.ParentCommentId == comment.CommentId && !c.IsDeleted)
                .Include(c => c.CreatedByUser)
                .Include(c => c.Mentions).ThenInclude(m => m.MentionedUser)
                .Include(c => c.Reactions)
                .Include(c => c.Attachments)
                .OrderBy(c => c.CreatedAt)
                .ToListAsync();

            foreach (var reply in replies)
            {
                var replyDto = await MapToEnhancedCommentDtoAsync(reply, currentUserId, loadReplies: true);
                dto.Replies.Add(replyDto);
            }
        }

        return dto;
    }

    #endregion

    #region Activity Log

    public async Task<ActivityLogSearchResultDto> GetActivityLogsAsync(
        ActivityLogSearchDto searchDto, Guid userId)
    {
        var query = _context.ComplaintActivityLogs
            .Include(a => a.CreatedByUser)
            .Include(a => a.Complaint)
            .AsQueryable();

        // Apply filters
        if (searchDto.ComplaintId.HasValue)
            query = query.Where(a => a.ComplaintId == searchDto.ComplaintId.Value);

        if (searchDto.SocietyId.HasValue)
            query = query.Where(a => a.Complaint!.SocietyId == searchDto.SocietyId.Value);

        if (!string.IsNullOrWhiteSpace(searchDto.ActivityType))
            query = query.Where(a => a.ActivityType == searchDto.ActivityType);

        if (!string.IsNullOrWhiteSpace(searchDto.Category))
            query = query.Where(a => a.Category == searchDto.Category);

        if (searchDto.UserId.HasValue)
            query = query.Where(a => a.CreatedBy == searchDto.UserId.Value);

        if (searchDto.FromDate.HasValue)
            query = query.Where(a => a.CreatedAt >= searchDto.FromDate.Value);

        if (searchDto.ToDate.HasValue)
            query = query.Where(a => a.CreatedAt <= searchDto.ToDate.Value);

        if (searchDto.IsSystemGenerated.HasValue)
            query = query.Where(a => a.IsSystemGenerated == searchDto.IsSystemGenerated.Value);

        if (!string.IsNullOrWhiteSpace(searchDto.Importance))
            query = query.Where(a => a.Importance == searchDto.Importance);

        // Check visibility for non-staff
        var isStaff = await IsStaffOrAdminAsync(userId);
        if (!isStaff)
        {
            query = query.Where(a => a.IsVisibleToRaiser);
        }

        var totalCount = await query.CountAsync();

        // Apply sorting and pagination
        query = searchDto.SortDescending
            ? query.OrderByDescending(a => a.CreatedAt)
            : query.OrderBy(a => a.CreatedAt);

        var items = await query
            .Skip((searchDto.Page - 1) * searchDto.PageSize)
            .Take(searchDto.PageSize)
            .ToListAsync();

        return new ActivityLogSearchResultDto
        {
            Items = items.Select(MapToActivityLogDto).ToList(),
            TotalCount = totalCount,
            PageNumber = searchDto.Page,
            PageSize = searchDto.PageSize,
            TotalPages = (int)Math.Ceiling((double)totalCount / searchDto.PageSize)
        };
    }

    public async Task<ActivityFeedDto> GetActivityFeedAsync(Guid complaintId, Guid userId, int maxItems = 50)
    {
        var complaint = await _context.Complaints
            .FirstOrDefaultAsync(c => c.ComplaintId == complaintId);

        if (complaint == null)
            return new ActivityFeedDto { ComplaintId = complaintId };

        var isStaff = await IsStaffOrAdminAsync(userId);

        var activities = await _context.ComplaintActivityLogs
            .Include(a => a.CreatedByUser)
            .Where(a => a.ComplaintId == complaintId)
            .Where(a => isStaff || a.IsVisibleToRaiser)
            .OrderByDescending(a => a.CreatedAt)
            .Take(maxItems)
            .ToListAsync();

        // Group by date for timeline view
        var timeline = activities
            .GroupBy(a => a.CreatedAt.Date)
            .Select(g => new ActivityTimelineDto
            {
                Date = g.Key,
                Activities = g.Select(MapToActivityLogDto).ToList()
            })
            .OrderByDescending(t => t.Date)
            .ToList();

        return new ActivityFeedDto
        {
            ComplaintId = complaintId,
            ComplaintNumber = complaint.ComplaintNumber,
            Subject = complaint.Subject,
            Timeline = timeline,
            TotalActivities = activities.Count,
            HasMore = activities.Count >= maxItems
        };
    }

    private async Task LogActivityAsync(
        Guid complaintId,
        string activityType,
        string category,
        string title,
        string? description = null,
        string? fieldName = null,
        string? oldValue = null,
        string? newValue = null,
        string? relatedEntityType = null,
        Guid? relatedEntityId = null,
        string? metadata = null,
        bool isVisibleToRaiser = true,
        bool isSystemGenerated = false,
        string importance = "Normal",
        Guid? userId = null)
    {
        var activityLog = new ComplaintActivityLog
        {
            ActivityLogId = Guid.NewGuid(),
            ComplaintId = complaintId,
            ActivityType = activityType,
            Category = category,
            Title = title,
            Description = description,
            FieldName = fieldName,
            OldValue = oldValue,
            NewValue = newValue,
            RelatedEntityType = relatedEntityType,
            RelatedEntityId = relatedEntityId,
            Metadata = metadata,
            IsVisibleToRaiser = isVisibleToRaiser,
            IsSystemGenerated = isSystemGenerated,
            Importance = importance,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = userId ?? Guid.Empty
        };

        _context.ComplaintActivityLogs.Add(activityLog);
        await _context.SaveChangesAsync();
    }

    private ComplaintActivityLogDto MapToActivityLogDto(ComplaintActivityLog log)
    {
        return new ComplaintActivityLogDto
        {
            ActivityLogId = log.ActivityLogId,
            ComplaintId = log.ComplaintId,
            ComplaintNumber = log.Complaint?.ComplaintNumber ?? string.Empty,
            ActivityType = log.ActivityType,
            Category = log.Category,
            Title = log.Title,
            Description = log.Description,
            FieldName = log.FieldName,
            OldValue = log.OldValue,
            NewValue = log.NewValue,
            RelatedEntityType = log.RelatedEntityType,
            RelatedEntityId = log.RelatedEntityId,
            Metadata = log.Metadata,
            IsVisibleToRaiser = log.IsVisibleToRaiser,
            IsSystemGenerated = log.IsSystemGenerated,
            Importance = log.Importance,
            CreatedAt = log.CreatedAt,
            CreatedBy = log.CreatedBy,
            CreatedByName = log.CreatedByUser?.FullName ?? "System",
            TimeAgo = GetTimeAgo(log.CreatedAt)
        };
    }

    private static string GetTimeAgo(DateTime dateTime)
    {
        var timeSpan = DateTime.UtcNow - dateTime;

        if (timeSpan.TotalMinutes < 1)
            return "Just now";
        if (timeSpan.TotalMinutes < 60)
            return $"{(int)timeSpan.TotalMinutes}m ago";
        if (timeSpan.TotalHours < 24)
            return $"{(int)timeSpan.TotalHours}h ago";
        if (timeSpan.TotalDays < 7)
            return $"{(int)timeSpan.TotalDays}d ago";
        if (timeSpan.TotalDays < 30)
            return $"{(int)(timeSpan.TotalDays / 7)}w ago";
        if (timeSpan.TotalDays < 365)
            return $"{(int)(timeSpan.TotalDays / 30)}mo ago";

        return $"{(int)(timeSpan.TotalDays / 365)}y ago";
    }

    private async Task<string?> GetUserRoleAsync(Guid userId)
    {
        var userRole = await _context.UserRoles
            .Include(ur => ur.Role)
            .FirstOrDefaultAsync(ur => ur.UserId == userId);

        return userRole?.Role?.Name;
    }

    private async Task<bool> IsStaffOrAdminAsync(Guid userId)
    {
        return await _context.UserRoles
            .Include(ur => ur.Role)
            .AnyAsync(ur => ur.UserId == userId && 
                           (ur.Role!.Name == "Admin" || ur.Role.Name == "Staff" || ur.Role.Name == "Manager"));
    }

    #endregion
}
