# Comments & Activity Log API Documentation

## Overview

The Comments & Activity Log feature provides comprehensive collaboration and auditing capabilities for the Complaint & Helpdesk (CHM) module. This includes threaded comments with @mentions, reactions, read status tracking, and a complete activity audit trail for every complaint.

## Features

### 1. Threaded Comments
- Nested reply structure for conversations
- Parent-child comment relationships
- Pagination support for large threads

### 2. @Mentions
- Tag users in comments with @username syntax
- Mention notifications for tagged users
- Auto-suggest mentionable users
- Track unread mentions

### 3. Reactions
- React to comments with emojis
- Supported reactions: Like, Helpful, ThumbsUp, ThumbsDown, Heart, Celebrate
- Aggregate reaction counts per comment

### 4. Read Status Tracking
- Track which comments users have read
- Mark individual or all comments as read
- Unread mention notifications

### 5. Activity Log (Audit Trail)
- Comprehensive logging of all complaint activities
- Timeline-grouped activity feed
- Visibility controls (public vs internal)
- Searchable and filterable

## Database Schema

### New Entities

#### ComplaintActivityLog
Tracks all activities on complaints for audit trail.

| Column | Type | Description |
|--------|------|-------------|
| ActivityLogId | Guid | Primary key |
| ComplaintId | Guid | Reference to complaint |
| ActivityType | string(50) | Type of activity (Created, StatusChanged, Commented, etc.) |
| Category | string(30) | Activity category (Complaint, Status, Comment, etc.) |
| Title | string(200) | Human-readable activity title |
| Description | string(2000) | Detailed description |
| FieldName | string(100) | Changed field name (for updates) |
| OldValue | string(1000) | Previous value |
| NewValue | string(1000) | New value |
| RelatedEntityType | string(50) | Related entity type (Comment, Attachment, etc.) |
| RelatedEntityId | Guid? | Related entity ID |
| Metadata | string(4000) | Additional JSON metadata |
| IpAddress | string(50) | Client IP address |
| UserAgent | string(500) | Client user agent |
| IsVisibleToRaiser | bool | Visible to complaint raiser |
| IsSystemGenerated | bool | System-generated activity |
| Importance | string(20) | Low, Normal, High, Critical |
| CreatedAt | DateTime | Activity timestamp |
| CreatedBy | Guid | User who performed the action |

#### ComplaintCommentMention
Tracks @mentions in comments.

| Column | Type | Description |
|--------|------|-------------|
| MentionId | Guid | Primary key |
| CommentId | Guid | Reference to comment |
| MentionedUserId | Guid | User being mentioned |
| StartPosition | int | Position in comment text |
| Length | int | Length of mention text |
| NotificationSent | bool | Whether notification was sent |
| IsRead | bool | Whether user read the comment |
| ReadAt | DateTime? | When user read the comment |
| CreatedAt | DateTime | Mention creation time |

#### ComplaintCommentReaction
Stores comment reactions.

| Column | Type | Description |
|--------|------|-------------|
| ReactionId | Guid | Primary key |
| CommentId | Guid | Reference to comment |
| UserId | Guid | User who reacted |
| ReactionType | string(30) | Like, Helpful, ThumbsUp, etc. |
| CreatedAt | DateTime | Reaction timestamp |

#### ComplaintCommentReadStatus
Tracks comment read status per user.

| Column | Type | Description |
|--------|------|-------------|
| ReadStatusId | Guid | Primary key |
| CommentId | Guid | Reference to comment |
| UserId | Guid | User who read |
| ReadAt | DateTime | Read timestamp |

### Enhanced ComplaintComment
Additional fields on existing entity:

| Column | Type | Description |
|--------|------|-------------|
| ReactionCount | int | Number of reactions |
| ReplyCount | int | Number of replies |

## API Endpoints

### Enhanced Comments

#### POST /api/complaints/{id}/comments/with-mentions
Add a comment with @mention support.

**Request Body:**
```json
{
  "content": "Looking into this issue @john.smith. Can you provide more details?",
  "parentCommentId": null,
  "isInternal": false,
  "mentionedUserIds": ["3fa85f64-5717-4562-b3fc-2c963f66afa6"],
  "attachments": []
}
```

**Response:**
```json
{
  "commentId": "guid",
  "complaintId": "guid",
  "parentCommentId": null,
  "content": "Looking into this issue @john.smith. Can you provide more details?",
  "commentType": "Comment",
  "isInternal": false,
  "isVisibleToRaiser": true,
  "isSystemGenerated": false,
  "createdAt": "2024-01-15T10:30:00Z",
  "createdBy": "guid",
  "createdByName": "Admin User",
  "createdByRole": "Admin",
  "replyCount": 0,
  "reactionCount": 0,
  "timeAgo": "Just now",
  "mentions": [
    {
      "mentionId": "guid",
      "mentionedUserId": "guid",
      "mentionedUserName": "John Smith",
      "mentionedUserRole": "Resident",
      "isRead": false,
      "readAt": null
    }
  ],
  "reactionsSummary": [],
  "attachments": [],
  "replies": [],
  "isReadByCurrentUser": true
}
```

#### GET /api/complaints/{id}/comments/thread
Get threaded comments with pagination.

**Query Parameters:**
- `page` (int, default: 1): Page number
- `pageSize` (int, default: 20): Page size

**Response:**
```json
{
  "complaintId": "guid",
  "complaintNumber": "CHD-2024-00001",
  "totalComments": 25,
  "totalRootComments": 10,
  "unreadCount": 3,
  "comments": [
    {
      "commentId": "guid",
      "content": "Comment content...",
      "createdByName": "John Smith",
      "timeAgo": "2h ago",
      "replyCount": 2,
      "reactionCount": 5,
      "mentions": [...],
      "reactionsSummary": [
        {
          "reactionType": "Like",
          "count": 3,
          "currentUserReacted": true
        },
        {
          "reactionType": "Helpful",
          "count": 2,
          "currentUserReacted": false
        }
      ],
      "replies": [
        {
          "commentId": "guid",
          "content": "Reply content...",
          ...
        }
      ]
    }
  ],
  "hasMore": true,
  "page": 1,
  "pageSize": 20
}
```

#### POST /api/complaints/comments/{commentId}/reactions
Add a reaction to a comment.

**Request Body:**
```json
{
  "reactionType": "Like"
}
```

**Supported Reaction Types:**
- `Like` - 👍
- `Helpful` - 💡
- `ThumbsUp` - 👆
- `ThumbsDown` - 👎
- `Heart` - ❤️
- `Celebrate` - 🎉

#### DELETE /api/complaints/comments/{commentId}/reactions/{reactionType}
Remove a reaction from a comment.

#### POST /api/complaints/{id}/comments/mark-read
Mark comments as read.

**Request Body:**
```json
{
  "commentIds": ["guid1", "guid2"]  // Empty to mark all
}
```

**Response:**
```json
{
  "success": true,
  "markedReadCount": 5,
  "message": "Marked 5 comment(s) as read"
}
```

#### GET /api/complaints/{id}/mentionable-users
Get users that can be @mentioned.

**Query Parameters:**
- `searchTerm` (string, optional): Filter by name or email

**Response:**
```json
[
  {
    "userId": "guid",
    "name": "John Smith",
    "email": "john.smith@example.com",
    "role": "Resident",
    "displayLabel": "John Smith (Resident)"
  }
]
```

#### GET /api/complaints/mentions/unread
Get unread mentions for current user.

**Response:**
```json
{
  "totalUnread": 3,
  "mentions": [
    {
      "mentionId": "guid",
      "commentId": "guid",
      "complaintId": "guid",
      "complaintNumber": "CHD-2024-00001",
      "complaintSubject": "Water leakage issue",
      "commentContent": "Hi @current.user, can you look into this?",
      "mentionedBy": "guid",
      "mentionedByName": "Admin User",
      "createdAt": "2024-01-15T10:30:00Z",
      "timeAgo": "30m ago"
    }
  ]
}
```

### Activity Log

#### GET /api/complaints/activity-logs
Search and filter activity logs.

**Query Parameters:**
- `complaintId` (Guid, optional): Filter by complaint
- `societyId` (Guid, optional): Filter by society
- `activityType` (string, optional): Filter by activity type
- `category` (string, optional): Filter by category
- `userId` (Guid, optional): Filter by user
- `fromDate` (DateTime, optional): Start date
- `toDate` (DateTime, optional): End date
- `isSystemGenerated` (bool, optional): System-generated only
- `importance` (string, optional): Filter by importance
- `page` (int, default: 1): Page number
- `pageSize` (int, default: 50): Page size
- `sortDescending` (bool, default: true): Sort order

**Response:**
```json
{
  "items": [
    {
      "activityLogId": "guid",
      "complaintId": "guid",
      "complaintNumber": "CHD-2024-00001",
      "activityType": "StatusChanged",
      "category": "Status",
      "title": "Status changed to InProgress",
      "description": "Complaint status updated from Open to InProgress",
      "fieldName": "Status",
      "oldValue": "Open",
      "newValue": "InProgress",
      "relatedEntityType": null,
      "relatedEntityId": null,
      "isVisibleToRaiser": true,
      "isSystemGenerated": false,
      "importance": "Normal",
      "createdAt": "2024-01-15T10:30:00Z",
      "createdBy": "guid",
      "createdByName": "Admin User",
      "timeAgo": "2h ago"
    }
  ],
  "totalCount": 150,
  "pageNumber": 1,
  "pageSize": 50,
  "totalPages": 3
}
```

#### GET /api/complaints/{id}/activity-feed
Get timeline-grouped activity feed for a complaint.

**Query Parameters:**
- `maxItems` (int, default: 50): Maximum items to return

**Response:**
```json
{
  "complaintId": "guid",
  "complaintNumber": "CHD-2024-00001",
  "subject": "Water leakage in bathroom",
  "timeline": [
    {
      "date": "2024-01-15",
      "activities": [
        {
          "activityLogId": "guid",
          "activityType": "Commented",
          "title": "Comment added",
          "description": "Resolution confirmed by technician...",
          "createdByName": "Tech User",
          "timeAgo": "2h ago"
        },
        {
          "activityLogId": "guid",
          "activityType": "StatusChanged",
          "title": "Status changed to Resolved",
          "description": "Issue has been fixed",
          "createdByName": "Admin User",
          "timeAgo": "3h ago"
        }
      ]
    },
    {
      "date": "2024-01-14",
      "activities": [...]
    }
  ],
  "totalActivities": 25,
  "hasMore": false
}
```

### Reference Endpoints

#### GET /api/complaints/activity-types
Get available activity types.

**Response:**
```json
{
  "activityTypes": [
    { "code": "Created", "category": "Complaint", "description": "Complaint was created" },
    { "code": "Updated", "category": "Complaint", "description": "Complaint details were updated" },
    { "code": "StatusChanged", "category": "Status", "description": "Status was changed" },
    { "code": "Assigned", "category": "Assignment", "description": "Complaint was assigned" },
    { "code": "Reassigned", "category": "Assignment", "description": "Complaint was reassigned" },
    { "code": "Unassigned", "category": "Assignment", "description": "Complaint was unassigned" },
    { "code": "Commented", "category": "Comment", "description": "A comment was added" },
    { "code": "CommentEdited", "category": "Comment", "description": "A comment was edited" },
    { "code": "CommentDeleted", "category": "Comment", "description": "A comment was deleted" },
    { "code": "AttachmentAdded", "category": "Attachment", "description": "An attachment was added" },
    { "code": "AttachmentDeleted", "category": "Attachment", "description": "An attachment was deleted" },
    { "code": "Escalated", "category": "SLA", "description": "Complaint was escalated" },
    { "code": "SlaWarning", "category": "SLA", "description": "SLA warning was triggered" },
    { "code": "SlaBreach", "category": "SLA", "description": "SLA was breached" },
    { "code": "Resolved", "category": "Status", "description": "Complaint was resolved" },
    { "code": "Closed", "category": "Status", "description": "Complaint was closed" },
    { "code": "Reopened", "category": "Status", "description": "Complaint was reopened" },
    { "code": "Rated", "category": "Feedback", "description": "Complaint was rated by raiser" },
    { "code": "AutoClosed", "category": "System", "description": "Complaint was auto-closed" },
    { "code": "Mentioned", "category": "Comment", "description": "User was mentioned in a comment" }
  ]
}
```

#### GET /api/complaints/reaction-types
Get available reaction types.

**Response:**
```json
{
  "reactionTypes": [
    { "code": "Like", "emoji": "👍", "description": "Like this comment" },
    { "code": "Helpful", "emoji": "💡", "description": "This comment is helpful" },
    { "code": "ThumbsUp", "emoji": "👆", "description": "Thumbs up" },
    { "code": "ThumbsDown", "emoji": "👎", "description": "Thumbs down" },
    { "code": "Heart", "emoji": "❤️", "description": "Love this comment" },
    { "code": "Celebrate", "emoji": "🎉", "description": "Celebrate" }
  ]
}
```

## Activity Types

| Type | Category | Description | Visibility |
|------|----------|-------------|------------|
| Created | Complaint | Complaint was created | Public |
| Updated | Complaint | Complaint details were updated | Public |
| StatusChanged | Status | Status was changed | Public |
| Assigned | Assignment | Complaint was assigned | Public |
| Reassigned | Assignment | Complaint was reassigned | Public |
| Unassigned | Assignment | Complaint was unassigned | Public |
| Commented | Comment | A comment was added | Depends on comment |
| CommentEdited | Comment | A comment was edited | Depends on comment |
| CommentDeleted | Comment | A comment was deleted | Internal |
| AttachmentAdded | Attachment | An attachment was added | Public |
| AttachmentDeleted | Attachment | An attachment was deleted | Internal |
| Escalated | SLA | Complaint was escalated | Public |
| SlaWarning | SLA | SLA warning was triggered | Internal |
| SlaBreach | SLA | SLA was breached | Internal |
| Resolved | Status | Complaint was resolved | Public |
| Closed | Status | Complaint was closed | Public |
| Reopened | Status | Complaint was reopened | Public |
| Rated | Feedback | Complaint was rated by raiser | Public |
| AutoClosed | System | Complaint was auto-closed | Public |
| Mentioned | Comment | User was mentioned in a comment | Public |
| FieldUpdated | Complaint | Specific field was updated | Public |
| PriorityChanged | Complaint | Priority was changed | Public |
| CategoryChanged | Complaint | Category was changed | Public |

## Visibility Rules

### Comments
- **Public comments**: Visible to all involved parties
- **Internal comments/notes**: Only visible to staff and admins
- `IsVisibleToRaiser` flag controls visibility to complaint raiser

### Activity Logs
- `IsVisibleToRaiser` flag determines public visibility
- Staff/Admin see all activities
- Raisers see only activities where `IsVisibleToRaiser = true`

## Use Cases

### 1. Team Collaboration
```
1. Staff adds comment mentioning technician
2. Technician receives notification
3. Technician replies with update
4. Other team members react with "Helpful"
5. All activity logged for audit
```

### 2. Customer Communication
```
1. Resident creates complaint
2. Staff assigns and comments
3. Resident replies with additional info
4. Staff resolves and comments
5. Resident confirms and rates
```

### 3. Audit Trail
```
1. Complaint status disputed
2. Admin reviews activity feed
3. All changes visible with timestamps
4. User attribution for accountability
5. IP/UserAgent for security
```

## Best Practices

1. **Mentions**: Use @mentions sparingly for important notifications
2. **Internal Notes**: Use internal comments for staff-only information
3. **Activity Log**: Review activity logs for compliance audits
4. **Read Status**: Encourage users to mark comments as read
5. **Reactions**: Use reactions for quick acknowledgment without cluttering with comments

## Error Codes

| Code | Message |
|------|---------|
| 400 | Invalid request body |
| 401 | Unauthorized |
| 403 | Access denied - visibility restrictions |
| 404 | Complaint/Comment not found |
| 422 | Invalid reaction type |

## Integration Notes

1. **Real-time Updates**: Integrate with SignalR for live comment updates
2. **Notifications**: Mentions trigger email/push notifications
3. **Search**: Activity logs are indexed for efficient searching
4. **Archival**: Old activity logs can be archived for compliance
