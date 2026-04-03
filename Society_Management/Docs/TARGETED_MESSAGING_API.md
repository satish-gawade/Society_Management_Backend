# Targeted Messaging API Documentation

## Overview

The Targeted Messaging API enables sending wing/block-specific notifications via Azure Notification Hubs. It provides granular audience targeting, multi-channel delivery (Push, SMS, Email, WhatsApp), message scheduling, and comprehensive delivery tracking.

## Key Features

- **Scope-Based Targeting**: Society, Building, Wing, Floor, Units, or specific Users
- **Multi-Channel Delivery**: Push notifications, SMS, Email, WhatsApp
- **User Type Filtering**: Owners, Tenants, Staff, All
- **Message Scheduling**: Send immediately or schedule for later
- **Delivery Tracking**: Real-time status, read receipts, click tracking
- **Message Templates**: Reusable templates with placeholders
- **Acknowledgment System**: Require confirmation from recipients
- **Statistics & Analytics**: Delivery rates, engagement metrics

## Base URLs

- **Admin Messages**: `/api/societies/{societyId}/targetedmessaging`
- **User Inbox**: `/api/usermessages`

---

## Message Endpoints

### Send Targeted Message

Send a message to a targeted audience.

**POST** `/api/societies/{societyId}/targetedmessaging/messages`

**Request Body:**
```json
{
  "title": "Water Supply Interruption",
  "body": "There will be a water supply interruption on Saturday 9AM-1PM for tank cleaning.",
  "category": "Maintenance",
  "priority": "High",
  "targetScope": "Wing",
  "targetBuildingIds": [],
  "targetWingIds": ["a1b2c3d4-..."],
  "targetFloors": [],
  "targetUnitIds": [],
  "targetUserIds": [],
  "userTypeFilter": "All",
  "channels": "Push,SMS",
  "deepLink": "/maintenance/notices/123",
  "imageUrl": "https://storage.../water-notice.jpg",
  "dataPayload": {
    "noticeId": "123",
    "type": "maintenance"
  },
  "scheduledAt": null,
  "expiresAt": "2024-12-20T18:00:00Z",
  "allowReply": false,
  "requireAcknowledgment": true,
  "templateId": null,
  "templatePlaceholders": null,
  "saveAsDraft": false
}
```

**Target Scope Values:**
| Scope | Required Fields | Description |
|-------|-----------------|-------------|
| `Society` | - | All members of the society |
| `Building` | `targetBuildingIds` | Specific building(s) |
| `Wing` | `targetWingIds` | Specific wing(s) |
| `Floor` | `targetBuildingIds`, `targetFloors` | Specific floor(s) in building(s) |
| `Units` | `targetUnitIds` | Specific unit(s) |
| `Users` | `targetUserIds` | Specific user(s) |

**User Type Filter Values:**
- `All` - All users matching scope
- `Owners` - Only unit owners
- `Tenants` - Only tenants
- `Staff` - Only staff members

**Channel Values:**
- `Push` - Push notification (requires FCM token)
- `SMS` - Text message (requires mobile number)
- `Email` - Email (requires email address)
- `WhatsApp` - WhatsApp message

**Response:**
```json
{
  "success": true,
  "message": "Message sent successfully",
  "messageId": "f1e2d3c4-...",
  "messageNumber": "TM-2024-0042",
  "status": "Sent",
  "targetCount": 156,
  "scheduledAt": null,
  "sentAt": "2024-12-15T10:30:00Z",
  "audiencePreview": {
    "totalUsers": 156,
    "totalUnits": 48,
    "usersWithPush": 142,
    "usersWithSms": 156,
    "usersWithEmail": 134,
    "targetDescription": "Wing(s): A, B (All)",
    "notificationTags": ["wing_a1b2c3d4", "wing_e5f6g7h8"],
    "byBuilding": { "Tower A": 78, "Tower B": 78 },
    "byWing": { "Wing A": 78, "Wing B": 78 },
    "byUserType": { "Owner": 96, "Tenant": 60 }
  },
  "warnings": []
}
```

---

### Preview Audience

Preview target audience before sending.

**POST** `/api/societies/{societyId}/targetedmessaging/messages/preview-audience`

**Request Body:**
```json
{
  "targetScope": "Building",
  "targetBuildingIds": ["b1c2d3e4-..."],
  "targetWingIds": [],
  "targetFloors": [],
  "targetUnitIds": [],
  "targetUserIds": [],
  "userTypeFilter": "Owners",
  "includeDetails": true
}
```

**Response:**
```json
{
  "totalUsers": 45,
  "totalUnits": 45,
  "usersWithPush": 42,
  "usersWithSms": 45,
  "usersWithEmail": 40,
  "targetDescription": "Building(s): Tower A (Owners)",
  "notificationTags": ["building_b1c2d3e4"],
  "byBuilding": { "Tower A": 45 },
  "byWing": { "Wing A": 23, "Wing B": 22 },
  "byUserType": { "Owner": 45 },
  "members": [
    {
      "userId": "u1a2b3c4-...",
      "fullName": "Rahul Sharma",
      "unitNumber": "A-101",
      "buildingName": "Tower A",
      "wingName": "Wing A",
      "userType": "Owner",
      "hasPushToken": true,
      "hasMobile": true,
      "hasEmail": true
    }
  ]
}
```

---

### Get Message Details

**GET** `/api/societies/{societyId}/targetedmessaging/messages/{messageId}`

**Response:**
```json
{
  "messageId": "f1e2d3c4-...",
  "messageNumber": "TM-2024-0042",
  "title": "Water Supply Interruption",
  "body": "There will be a water supply interruption...",
  "category": "Maintenance",
  "priority": "High",
  "targetScope": "Wing",
  "targetDescription": "Wing(s): A, B",
  "channels": "Push,SMS",
  "deepLink": "/maintenance/notices/123",
  "imageUrl": "https://storage.../water-notice.jpg",
  "scheduledAt": null,
  "sentAt": "2024-12-15T10:30:00Z",
  "status": "Sent",
  "targetCount": 156,
  "deliveredCount": 152,
  "failedCount": 4,
  "readCount": 98,
  "clickCount": 45,
  "deliveryRate": 97.4,
  "readRate": 64.5,
  "allowReply": false,
  "requireAcknowledgment": true,
  "acknowledgedCount": 87,
  "expiresAt": "2024-12-20T18:00:00Z",
  "createdByName": "Admin User",
  "createdAt": "2024-12-15T10:28:00Z"
}
```

---

### Search Messages

**GET** `/api/societies/{societyId}/targetedmessaging/messages`

**Query Parameters:**
| Parameter | Type | Description |
|-----------|------|-------------|
| `status` | string | Draft, Scheduled, Sending, Sent, Failed, Cancelled |
| `category` | string | Message category |
| `priority` | string | Low, Normal, High, Urgent |
| `targetScope` | string | Society, Building, Wing, Floor, Units, Users |
| `fromDate` | datetime | Start date |
| `toDate` | datetime | End date |
| `searchTerm` | string | Search in title/body |
| `createdBy` | guid | Filter by creator |
| `sortBy` | string | CreatedAt, Title, SentAt, TargetCount |
| `sortDirection` | string | asc, desc |
| `page` | int | Page number (default: 1) |
| `pageSize` | int | Items per page (default: 20) |

**Response:**
```json
{
  "messages": [
    {
      "messageId": "f1e2d3c4-...",
      "messageNumber": "TM-2024-0042",
      "title": "Water Supply Interruption",
      "category": "Maintenance",
      "priority": "High",
      "targetScope": "Wing",
      "targetDescription": "Wing(s): A, B",
      "channels": "Push,SMS",
      "status": "Sent",
      "targetCount": 156,
      "deliveredCount": 152,
      "deliveryRate": 97.4,
      "scheduledAt": null,
      "sentAt": "2024-12-15T10:30:00Z",
      "createdAt": "2024-12-15T10:28:00Z"
    }
  ],
  "totalCount": 125,
  "page": 1,
  "pageSize": 20,
  "totalPages": 7,
  "hasNextPage": true,
  "hasPreviousPage": false
}
```

---

### Cancel Message

Cancel a scheduled or pending message.

**POST** `/api/societies/{societyId}/targetedmessaging/messages/{messageId}/cancel`

**Request Body:**
```json
{
  "reason": "Notice no longer applicable"
}
```

**Response:**
```json
{
  "success": true,
  "message": "Message cancelled successfully",
  "messageId": "f1e2d3c4-...",
  "previousStatus": "Scheduled",
  "currentStatus": "Cancelled"
}
```

---

### Resend Failed Deliveries

**POST** `/api/societies/{societyId}/targetedmessaging/messages/{messageId}/resend-failed`

**Request Body:**
```json
{
  "deliveryIds": ["d1e2f3g4-...", "h5i6j7k8-..."],
  "resendAll": false
}
```

**Response:**
```json
{
  "success": true,
  "message": "Resending 15 deliveries",
  "totalFailed": 18,
  "resending": 15,
  "skipped": 3
}
```

---

## Delivery Tracking Endpoints

### Get Delivery Status

**GET** `/api/societies/{societyId}/targetedmessaging/messages/{messageId}/delivery-status`

**Response:**
```json
{
  "messageId": "f1e2d3c4-...",
  "messageNumber": "TM-2024-0042",
  "status": "Sent",
  "totalTargets": 312,
  "pending": 0,
  "sent": 308,
  "delivered": 302,
  "failed": 4,
  "read": 198,
  "clicked": 89,
  "acknowledged": 175,
  "deliveryRate": 96.8,
  "readRate": 65.6,
  "clickRate": 29.5,
  "byChannel": {
    "Push": {
      "channel": "Push",
      "total": 156,
      "sent": 154,
      "delivered": 152,
      "failed": 2,
      "deliveryRate": 97.4
    },
    "SMS": {
      "channel": "SMS",
      "total": 156,
      "sent": 154,
      "delivered": 150,
      "failed": 2,
      "deliveryRate": 96.2
    }
  },
  "recentFailures": [
    {
      "deliveryId": "d1e2f3g4-...",
      "userId": "u1a2b3c4-...",
      "userName": "John Doe",
      "channel": "Push",
      "errorMessage": "Invalid FCM token",
      "retryCount": 3,
      "failedAt": "2024-12-15T10:31:00Z"
    }
  ]
}
```

---

### Get Delivery Records

**GET** `/api/societies/{societyId}/targetedmessaging/messages/{messageId}/deliveries`

**Query Parameters:**
| Parameter | Type | Description |
|-----------|------|-------------|
| `status` | string | Pending, Sent, Delivered, Failed, Read |
| `channel` | string | Push, SMS, Email, WhatsApp |
| `userId` | guid | Filter by user |
| `page` | int | Page number |
| `pageSize` | int | Items per page |

**Response:**
```json
{
  "records": [
    {
      "deliveryId": "d1e2f3g4-...",
      "userId": "u1a2b3c4-...",
      "userName": "Rahul Sharma",
      "unitNumber": "A-101",
      "channel": "Push",
      "status": "Read",
      "platform": "Android",
      "sentAt": "2024-12-15T10:30:15Z",
      "deliveredAt": "2024-12-15T10:30:18Z",
      "readAt": "2024-12-15T10:45:00Z",
      "clickedAt": "2024-12-15T10:45:05Z",
      "acknowledgedAt": "2024-12-15T10:45:10Z",
      "errorMessage": null
    }
  ],
  "totalCount": 312,
  "page": 1,
  "pageSize": 50,
  "totalPages": 7
}
```

---

## Template Endpoints

### Create Template

**POST** `/api/societies/{societyId}/targetedmessaging/templates`

**Request Body:**
```json
{
  "name": "Maintenance Notice",
  "description": "Template for maintenance-related notices",
  "category": "Maintenance",
  "titleTemplate": "{MaintenanceType} Notice",
  "bodyTemplate": "Dear Resident,\n\nThis is to inform you about {MaintenanceType} scheduled for {Date} from {StartTime} to {EndTime}.\n\n{Details}\n\nThank you for your cooperation.",
  "defaultPriority": "Normal",
  "defaultChannels": "Push,Email",
  "deepLinkTemplate": "/maintenance/{MaintenanceId}",
  "placeholders": ["MaintenanceType", "Date", "StartTime", "EndTime", "Details", "MaintenanceId"]
}
```

**Response:**
```json
{
  "templateId": "t1a2b3c4-...",
  "name": "Maintenance Notice",
  "description": "Template for maintenance-related notices",
  "category": "Maintenance",
  "titleTemplate": "{MaintenanceType} Notice",
  "bodyTemplate": "Dear Resident,\n\nThis is to inform you...",
  "defaultPriority": "Normal",
  "defaultChannels": "Push,Email",
  "deepLinkTemplate": "/maintenance/{MaintenanceId}",
  "placeholders": ["MaintenanceType", "Date", "StartTime", "EndTime", "Details", "MaintenanceId"],
  "isSystem": false,
  "isActive": true,
  "usageCount": 0,
  "createdAt": "2024-12-15T10:00:00Z"
}
```

---

### Get Templates

**GET** `/api/societies/{societyId}/targetedmessaging/templates`

**Query Parameters:**
| Parameter | Type | Description |
|-----------|------|-------------|
| `category` | string | Filter by category |

**Response:**
```json
[
  {
    "templateId": "t1a2b3c4-...",
    "name": "Maintenance Notice",
    "category": "Maintenance",
    "titleTemplate": "{MaintenanceType} Notice",
    "isSystem": false,
    "isActive": true,
    "usageCount": 15
  }
]
```

---

### Preview Template

**POST** `/api/societies/{societyId}/targetedmessaging/templates/preview`

**Request Body:**
```json
{
  "templateId": "t1a2b3c4-...",
  "placeholderValues": {
    "MaintenanceType": "Water Supply",
    "Date": "December 16, 2024",
    "StartTime": "9:00 AM",
    "EndTime": "1:00 PM",
    "Details": "Tank cleaning and inspection",
    "MaintenanceId": "m123"
  }
}
```

**Response:**
```json
{
  "title": "Water Supply Notice",
  "body": "Dear Resident,\n\nThis is to inform you about Water Supply scheduled for December 16, 2024 from 9:00 AM to 1:00 PM.\n\nTank cleaning and inspection\n\nThank you for your cooperation.",
  "deepLink": "/maintenance/m123",
  "missingPlaceholders": []
}
```

---

## User Inbox Endpoints

### Get User Inbox

**GET** `/api/usermessages/inbox`

**Query Parameters:**
| Parameter | Type | Description |
|-----------|------|-------------|
| `category` | string | Filter by category |
| `unreadOnly` | bool | Only unread messages |
| `requiresAcknowledgment` | bool | Only messages requiring ack |
| `page` | int | Page number |
| `pageSize` | int | Items per page |

**Response:**
```json
{
  "messages": [
    {
      "messageId": "f1e2d3c4-...",
      "deliveryId": "d1e2f3g4-...",
      "messageNumber": "TM-2024-0042",
      "title": "Water Supply Interruption",
      "body": "There will be a water supply interruption...",
      "category": "Maintenance",
      "priority": "High",
      "imageUrl": null,
      "deepLink": "/maintenance/notices/123",
      "isRead": false,
      "requiresAcknowledgment": true,
      "isAcknowledged": false,
      "readAt": null,
      "acknowledgedAt": null,
      "receivedAt": "2024-12-15T10:30:00Z",
      "expiresAt": "2024-12-20T18:00:00Z",
      "senderName": "Admin User"
    }
  ],
  "totalCount": 25,
  "unreadCount": 8,
  "pendingAcknowledgmentCount": 3,
  "page": 1,
  "pageSize": 20,
  "totalPages": 2
}
```

---

### Mark Message as Read

**POST** `/api/usermessages/read`

**Request Body:**
```json
{
  "messageId": "f1e2d3c4-...",
  "platform": "Android"
}
```

**Response:**
```json
{
  "success": true
}
```

---

### Acknowledge Message

**POST** `/api/usermessages/acknowledge`

**Request Body:**
```json
{
  "messageId": "f1e2d3c4-..."
}
```

**Response:**
```json
{
  "success": true
}
```

---

### Track Message Click

**POST** `/api/usermessages/click`

**Request Body:**
```json
{
  "messageId": "f1e2d3c4-...",
  "action": "view_details"
}
```

**Response:**
```json
{
  "success": true
}
```

---

## Statistics Endpoint

### Get Messaging Statistics

**GET** `/api/societies/{societyId}/targetedmessaging/statistics`

**Query Parameters:**
| Parameter | Type | Description |
|-----------|------|-------------|
| `fromDate` | datetime | Start date (default: 30 days ago) |
| `toDate` | datetime | End date (default: today) |

**Response:**
```json
{
  "societyId": "s1a2b3c4-...",
  "fromDate": "2024-11-15T00:00:00Z",
  "toDate": "2024-12-15T00:00:00Z",
  "totalMessages": 85,
  "totalSent": 15420,
  "totalDelivered": 14890,
  "totalFailed": 530,
  "totalRead": 9850,
  "overallDeliveryRate": 96.6,
  "overallReadRate": 66.2,
  "byCategory": {
    "General": 25,
    "Maintenance": 30,
    "Emergency": 5,
    "Payment": 15,
    "Event": 10
  },
  "byPriority": {
    "Normal": 60,
    "High": 20,
    "Urgent": 5
  },
  "byScope": {
    "Society": 20,
    "Building": 35,
    "Wing": 25,
    "Units": 5
  },
  "byStatus": {
    "Sent": 80,
    "Scheduled": 3,
    "Draft": 2
  },
  "byChannel": {
    "Push": {
      "channel": "Push",
      "totalSent": 7710,
      "delivered": 7520,
      "failed": 190,
      "read": 5200,
      "deliveryRate": 97.5,
      "readRate": 69.1
    },
    "SMS": {
      "channel": "SMS",
      "totalSent": 7710,
      "delivered": 7370,
      "failed": 340,
      "read": 4650,
      "deliveryRate": 95.6,
      "readRate": 63.1
    }
  },
  "dailyStats": [
    {
      "date": "2024-12-14T00:00:00Z",
      "messagesSent": 580,
      "delivered": 562,
      "failed": 18,
      "read": 380
    }
  ],
  "topMessages": [
    {
      "messageId": "f1e2d3c4-...",
      "messageNumber": "TM-2024-0040",
      "title": "Annual General Meeting",
      "category": "Event",
      "targetCount": 312,
      "deliveredCount": 308,
      "readCount": 285,
      "readRate": 92.5,
      "sentAt": "2024-12-10T09:00:00Z"
    }
  ]
}
```

---

## Message Categories

| Category | Use Case |
|----------|----------|
| `General` | General announcements |
| `Maintenance` | Maintenance notices, schedules |
| `Emergency` | Emergency alerts, urgent notices |
| `Reminder` | Payment reminders, due dates |
| `Payment` | Payment confirmations, receipts |
| `Event` | Society events, meetings |
| `Security` | Security alerts, visitor info |
| `Alert` | Important alerts |

---

## Message Priorities

| Priority | Description | Notification Behavior |
|----------|-------------|----------------------|
| `Low` | Non-urgent information | Normal notification |
| `Normal` | Standard messages | Normal notification |
| `High` | Important messages | High priority push |
| `Urgent` | Critical alerts | High priority, sound |

---

## Message Status Lifecycle

```
Draft → Scheduled → Sending → Sent → (deliveries tracked)
         ↓
      Cancelled
         
Sending → Failed (if all deliveries fail)
```

---

## Notification Tags

Tags are automatically generated based on target scope:

| Scope | Tag Format |
|-------|------------|
| Society | `society_{societyId}` |
| Building | `building_{buildingId}` |
| Wing | `wing_{wingId}` |
| Floor | `floor_{buildingId}_{floorNumber}` |
| Unit | `unit_{unitId}` |
| User | `user_{userId}` |

---

## Error Responses

**400 Bad Request:**
```json
{
  "success": false,
  "message": "No users found matching the target criteria",
  "warnings": []
}
```

**404 Not Found:**
```json
{
  "message": "Message not found"
}
```

---

## Best Practices

1. **Always preview audience** before sending important messages
2. **Use templates** for consistent messaging
3. **Schedule messages** during appropriate hours
4. **Set expiry dates** for time-sensitive information
5. **Monitor delivery rates** and resend failed deliveries
6. **Use acknowledgment** for critical notices requiring confirmation
7. **Choose appropriate channels** based on message urgency
8. **Segment audience** appropriately for relevance

---

## Integration with Notification Hubs

The service uses Azure Notification Hubs for push notification delivery:

- **Tag-based routing**: Messages routed using scope-based tags
- **Platform support**: Android (FCM), iOS (APNs)
- **Template notifications**: Platform-specific formatting
- **Telemetry**: Delivery feedback and metrics
