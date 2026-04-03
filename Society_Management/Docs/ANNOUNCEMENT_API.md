# Communication & Notifications - Announcements API Documentation

## Overview

The Announcements module provides society-wide communication capabilities including rich text content, document attachments stored in Azure Blob Storage, scheduled publishing, and targeted audience selection. Residents can view, react, comment, and acknowledge announcements.

## Features

### 1. Create Announcement
- Rich text content (HTML supported)
- Cover image upload
- Document attachments (PDF, DOC, XLSX, etc.)
- Audience targeting (All, Owners, Tenants, Committee, Building, Wing, Custom)
- Scheduled publishing
- Push notification, SMS, and email options
- Tagging for categorization

### 2. Attachment Management
- Upload documents to Azure Blob Storage
- Multiple file formats supported
- Download tracking
- Thumbnail generation for images

### 3. Scheduled Publishing
- Save as draft for later editing
- Schedule for future publish date/time
- Automatic expiry and archiving

### 4. Audience Selection
- **All**: All society members
- **Owners**: Only unit owners
- **Tenants**: Only tenants
- **Committee**: Committee members and admins
- **Building**: Specific building residents
- **Wing**: Specific wing residents
- **Custom**: Hand-picked users or units

### 5. Interactions
- Read tracking with duration
- Acknowledgment (for important announcements)
- Reactions (Like, Love, Celebrate, Support, Insightful)
- Comments with threading (replies)

### 6. Statistics & Analytics
- View counts and unique viewers
- Reaction breakdown by type
- Acknowledgment tracking with pending list
- Average read time

## Database Schema

### Announcement
Main announcement entity.

| Column | Type | Description |
|--------|------|-------------|
| AnnouncementId | Guid | Primary key |
| SocietyId | Guid | Society reference |
| Title | string(300) | Announcement title |
| Content | string | Rich text content (HTML) |
| Summary | string(500) | Plain text summary for notifications |
| AnnouncementType | string(50) | General, Maintenance, Emergency, Event, Meeting, Notice, Alert |
| Priority | string(20) | Low, Normal, High, Urgent |
| Status | string(20) | Draft, Scheduled, Published, Archived, Cancelled |
| TargetAudience | string(50) | All, Owners, Tenants, Committee, Building, Wing, Custom |
| TargetBuildingId | Guid? | Target building (if Building audience) |
| TargetWingId | Guid? | Target wing (if Wing audience) |
| CustomTargetUsersJson | string | JSON array of user IDs (if Custom) |
| CustomTargetUnitsJson | string | JSON array of unit IDs (if Custom) |
| ScheduledPublishAt | DateTime? | Scheduled publish time |
| PublishedAt | DateTime? | Actual publish time |
| ExpiresAt | DateTime? | Auto-archive date |
| CoverImageUrl | string(1000) | Cover image URL |
| AllowComments | bool | Enable comments |
| AllowReactions | bool | Enable reactions |
| RequireAcknowledgment | bool | Require read acknowledgment |
| IsPinned | bool | Pin to top of feed |
| SendPushNotification | bool | Send push on publish |
| SendSms | bool | Send SMS on publish |
| SendEmail | bool | Send email on publish |
| ViewCount | int | Total view count |
| ReactionCount | int | Total reactions |
| CommentCount | int | Total comments |
| AcknowledgmentCount | int | Total acknowledgments |
| TagsJson | string | JSON array of tags |

### AnnouncementAttachment
File attachments for announcements.

| Column | Type | Description |
|--------|------|-------------|
| AttachmentId | Guid | Primary key |
| AnnouncementId | Guid | Announcement reference |
| FileName | string(255) | Original file name |
| FileExtension | string(20) | File extension |
| ContentType | string(100) | MIME type |
| FileSizeBytes | long | File size in bytes |
| FileUrl | string(1000) | Blob storage URL |
| ThumbnailUrl | string(1000) | Thumbnail URL |
| DownloadCount | int | Download count |

### AnnouncementReadReceipt
Read and acknowledgment tracking.

| Column | Type | Description |
|--------|------|-------------|
| ReadReceiptId | Guid | Primary key |
| AnnouncementId | Guid | Announcement reference |
| UserId | Guid | User who read |
| ReadAt | DateTime | First read time |
| Acknowledged | bool | User acknowledged |
| AcknowledgedAt | DateTime? | Acknowledgment time |
| ReadDurationSeconds | int? | Time spent reading |

### AnnouncementReaction
User reactions.

| Column | Type | Description |
|--------|------|-------------|
| ReactionId | Guid | Primary key |
| AnnouncementId | Guid | Announcement reference |
| UserId | Guid | User who reacted |
| ReactionType | string(30) | Like, Love, Celebrate, Support, Insightful |
| ReactedAt | DateTime | Reaction time |

### AnnouncementComment
User comments with threading.

| Column | Type | Description |
|--------|------|-------------|
| CommentId | Guid | Primary key |
| AnnouncementId | Guid | Announcement reference |
| UserId | Guid | User who commented |
| ParentCommentId | Guid? | Parent comment (for replies) |
| Content | string(2000) | Comment content |
| LikeCount | int | Likes on comment |
| ReplyCount | int | Reply count |

## API Endpoints

### CRUD Operations

#### POST /api/announcements
Create a new announcement.

**Request:**
```json
{
  "title": "Society Annual Meeting",
  "content": "<h1>Annual General Meeting</h1><p>Dear residents, we invite you to attend the annual general meeting...</p>",
  "summary": "Annual meeting scheduled for Jan 20th at 6 PM",
  "announcementType": "Meeting",
  "priority": "High",
  "targetAudience": "All",
  "scheduledPublishAt": "2024-01-18T10:00:00Z",
  "expiresAt": "2024-01-25T23:59:59Z",
  "allowComments": true,
  "allowReactions": true,
  "requireAcknowledgment": true,
  "isPinned": true,
  "pinnedUntil": "2024-01-20T18:00:00Z",
  "sendPushNotification": true,
  "sendSms": false,
  "sendEmail": true,
  "tags": ["meeting", "annual", "important"],
  "saveAsDraft": false,
  "publishImmediately": false
}
```

**Response:**
```json
{
  "success": true,
  "message": "Announcement scheduled successfully",
  "announcementId": "guid",
  "announcementNumber": "ANN-2024-0001",
  "status": "Scheduled",
  "scheduledPublishAt": "2024-01-18T10:00:00Z"
}
```

#### PUT /api/announcements/{id}
Update a draft or scheduled announcement.

#### GET /api/announcements/{id}
Get announcement details.

**Response:**
```json
{
  "announcementId": "guid",
  "announcementNumber": "ANN-2024-0001",
  "title": "Society Annual Meeting",
  "content": "<h1>Annual General Meeting</h1>...",
  "summary": "Annual meeting scheduled for Jan 20th at 6 PM",
  "announcementType": "Meeting",
  "priority": "High",
  "status": "Published",
  "targetAudience": "All",
  "publishedAt": "2024-01-18T10:00:00Z",
  "coverImageUrl": "https://storage.blob.core.windows.net/...",
  "viewCount": 150,
  "reactionCount": 45,
  "commentCount": 12,
  "acknowledgmentCount": 120,
  "attachments": [
    {
      "attachmentId": "guid",
      "fileName": "meeting-agenda.pdf",
      "fileSizeFormatted": "2.5 MB",
      "fileUrl": "https://storage.blob.core.windows.net/..."
    }
  ],
  "hasRead": true,
  "readAt": "2024-01-18T12:30:00Z",
  "hasAcknowledged": true,
  "userReaction": "Like"
}
```

#### GET /api/announcements
List announcements with filtering.

**Query Parameters:**
| Parameter | Type | Description |
|-----------|------|-------------|
| status | string | Draft, Scheduled, Published, Archived |
| announcementType | string | General, Maintenance, Emergency, etc. |
| priority | string | Low, Normal, High, Urgent |
| targetAudience | string | All, Owners, Tenants, etc. |
| searchTerm | string | Search in title/content |
| tag | string | Filter by tag |
| fromDate | DateTime | Date range start |
| toDate | DateTime | Date range end |
| isPinned | bool | Filter pinned only |
| unreadOnly | bool | Filter unread only |
| page | int | Page number |
| pageSize | int | Items per page |

#### DELETE /api/announcements/{id}
Soft delete an announcement.

### Publishing

#### POST /api/announcements/{id}/publish
Publish a draft or scheduled announcement.

**Request:**
```json
{
  "publishNow": true,
  "sendPushNotification": true,
  "sendSms": false,
  "sendEmail": true
}
```

#### POST /api/announcements/{id}/archive
Archive an announcement.

#### POST /api/announcements/{id}/unarchive
Restore an archived announcement.

### Attachments

#### POST /api/announcements/{id}/attachments
Upload attachment.

**Request:**
```json
{
  "fileBase64": "base64-encoded-file-content",
  "fileName": "meeting-agenda.pdf",
  "contentType": "application/pdf",
  "description": "Meeting agenda document"
}
```

**Response:**
```json
{
  "success": true,
  "attachmentId": "guid",
  "fileUrl": "https://storage.blob.core.windows.net/...",
  "fileSizeBytes": 2560000
}
```

#### GET /api/announcements/{id}/attachments
List attachments.

#### DELETE /api/announcements/attachments/{attachmentId}
Remove attachment.

### Interactions

#### POST /api/announcements/{id}/read
Mark announcement as read.

#### POST /api/announcements/{id}/acknowledge
Acknowledge an announcement.

#### POST /api/announcements/{id}/react
React to announcement.

**Request:**
```json
{
  "reactionType": "Like"
}
```

#### DELETE /api/announcements/{id}/react
Remove reaction.

### Comments

#### POST /api/announcements/{id}/comments
Add comment.

**Request:**
```json
{
  "content": "Thank you for organizing this!",
  "parentCommentId": null
}
```

#### GET /api/announcements/{id}/comments
Get comments with replies.

#### DELETE /api/announcements/comments/{commentId}
Delete comment.

### Statistics

#### GET /api/announcements/{id}/statistics
Get announcement statistics.

**Response:**
```json
{
  "announcementId": "guid",
  "title": "Society Annual Meeting",
  "totalTargetAudience": 200,
  "viewCount": 150,
  "viewPercentage": 75.0,
  "uniqueViewers": 145,
  "reactionCount": 45,
  "reactionsByType": {
    "Like": 30,
    "Love": 10,
    "Celebrate": 5
  },
  "commentCount": 12,
  "acknowledgmentCount": 120,
  "acknowledgmentPercentage": 60.0,
  "averageReadTimeSeconds": 45.5,
  "pendingAcknowledgers": [
    {
      "userId": "guid",
      "userName": "John Doe",
      "unitNumber": "A-101",
      "mobile": "9876543210"
    }
  ]
}
```

#### GET /api/announcements/dashboard
Get society announcement dashboard.

#### GET /api/announcements/feed
Get personalized feed for current user.

### Reference Data

#### GET /api/announcements/types
Get announcement types.

#### GET /api/announcements/priorities
Get priority levels.

#### GET /api/announcements/audiences
Get audience options.

#### GET /api/announcements/reactions
Get reaction types.

## Announcement Flow

```
[Create Announcement]
       ↓
   [Save Draft]
       ↓
   [Edit/Review]
       ↓
   [Add Attachments]
       ↓
┌──────────────────────────┐
│  Publishing Options      │
├──────────────────────────┤
│ ○ Publish Immediately    │
│ ○ Schedule for Later     │
│ ○ Keep as Draft          │
└──────────────────────────┘
       ↓
   [Set Audience]
       ↓
   [Configure Notifications]
       ↓
   [Publish]
       ↓
┌──────────────────────────┐
│  Send Notifications      │
├──────────────────────────┤
│ ✓ Push Notification      │
│ ○ SMS (High/Urgent only) │
│ ○ Email                  │
└──────────────────────────┘
       ↓
   [Track Views/Reactions]
       ↓
   [Collect Acknowledgments]
       ↓
   [Auto-Archive on Expiry]
```

## Notification Flow

```
[Announcement Published]
       ↓
[Get Target Audience Users]
       ↓
┌─────────────────────────────┐
│   Build Notification        │
│   Title: 📢 {Title}         │
│   Body: {Summary}           │
│   Image: {CoverImage}       │
│   Deep Link: /announcements │
└─────────────────────────────┘
       ↓
[Send Push Notifications]
   (All devices)
       ↓
[Send SMS]
   (Urgent/High priority)
       ↓
[Send Email]
   (If enabled)
       ↓
[Log Notifications]
```

## Announcement Types

| Type | Description | Default Priority |
|------|-------------|-----------------|
| General | General announcements | Normal |
| Maintenance | Maintenance schedules | Normal |
| Emergency | Emergency alerts | Urgent |
| Event | Society events | Normal |
| Meeting | Meeting notices | High |
| Notice | Official notices | Normal |
| Alert | Important alerts | High |

## Priority Levels

| Priority | Notification Behavior |
|----------|----------------------|
| Low | Push only if enabled |
| Normal | Push notification |
| High | Push + SMS (if mobile available) |
| Urgent | Push + SMS + Pinned |

## Audience Targeting

| Audience | Description |
|----------|-------------|
| All | All active society members |
| Owners | Users who are primary owners of units |
| Tenants | Users who are current tenants |
| Committee | Committee members and admins |
| Building | All users in specific building |
| Wing | All users in specific wing |
| Custom | Specific users or unit members |

## Best Practices

1. **Use Rich Text Wisely**: Keep content readable and not too long
2. **Set Expiry Dates**: Auto-archive old announcements to keep feed clean
3. **Use Tags**: Makes searching and filtering easier
4. **Pin Important Items**: Pin urgent announcements but remove pin after event
5. **Require Acknowledgment**: For critical announcements needing confirmation
6. **Schedule Appropriately**: Don't publish announcements at odd hours
7. **Use Appropriate Priority**: Reserve Urgent for true emergencies
8. **Add Attachments**: Attach detailed documents instead of long content

## Error Codes

| Code | Message |
|------|---------|
| 400 | Invalid request / Validation failed |
| 401 | Unauthorized |
| 403 | Not authorized for this operation |
| 404 | Announcement not found |

## Integration Notes

1. **Admin App**: Create, edit, publish, and manage announcements
2. **Resident App**: View feed, react, comment, acknowledge
3. **Push Notifications**: Firebase Cloud Messaging integration
4. **Blob Storage**: Azure Blob Storage for attachments
5. **Background Jobs**: Scheduled publishing, auto-archive on expiry
