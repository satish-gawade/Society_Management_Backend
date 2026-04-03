# Emergency Alerts API Documentation

## Overview

The Emergency Alerts API provides high-priority broadcast capabilities for critical communications that bypass quiet hours. It supports multi-channel delivery (Push, SMS, Email), resident response tracking, followup management, and comprehensive statistics.

## Key Features

- **High-Priority Broadcast**: Notifications sent immediately regardless of quiet hours
- **Multi-Channel Delivery**: Push, SMS, Email, WhatsApp
- **Severity Levels**: Advisory, Warning, Critical, Evacuation
- **Scope-Based Targeting**: Society, Building, Wing, Floor
- **Response Collection**: Safe, NeedHelp, Evacuated, Acknowledged
- **Followup Tracking**: Track residents needing assistance
- **Alert Updates**: Post updates for ongoing emergencies
- **All-Clear Notifications**: Notify when emergency is resolved
- **Auto-Expire**: Automatic alert expiration
- **Alert Repeats**: Repeat notifications to non-responders

## Base URLs

- **Admin Endpoints**: `/api/societies/{societyId}/emergencyalerts`
- **User Endpoints**: `/api/useremergency`

---

## Emergency Types

| Type | Icon | Description |
|------|------|-------------|
| `Fire` | 🔥 | Fire emergency |
| `Medical` | 🏥 | Medical emergency |
| `Security` | 🔒 | Security alert |
| `NaturalDisaster` | 🌊 | Natural disaster |
| `Infrastructure` | 🏗️ | Infrastructure issue |
| `GasLeak` | 💨 | Gas leak |
| `WaterSupply` | 💧 | Water supply issue |
| `PowerOutage` | ⚡ | Power outage |
| `Elevator` | 🛗 | Elevator emergency |
| `IntruderAlert` | 👤 | Intruder alert |
| `Other` | ⚠️ | Other emergency |

## Severity Levels

| Severity | Color | Description |
|----------|-------|-------------|
| `Advisory` | Blue | Information, low urgency |
| `Warning` | Yellow | Moderate urgency |
| `Critical` | Red | High urgency, immediate action |
| `Evacuation` | Purple | Evacuate immediately |

---

## Admin Endpoints

### Issue Emergency Alert

**POST** `/api/societies/{societyId}/emergencyalerts`

**Request Body:**
```json
{
  "emergencyType": "Fire",
  "severity": "Critical",
  "title": "Fire on 5th Floor - Building A",
  "message": "A fire has been reported on the 5th floor of Building A. All residents are advised to evacuate immediately using the stairways. Do not use elevators.",
  "instructions": "1. Leave immediately via nearest stairway\n2. Do not use elevators\n3. Gather at assembly point in parking lot\n4. Wait for all-clear signal",
  "targetScope": "Building",
  "targetBuildingIds": ["b1c2d3e4-..."],
  "targetWingIds": [],
  "targetFloors": [],
  "affectedArea": "Building A, 5th Floor",
  "channels": "Push,SMS,Email",
  "bypassQuietHours": true,
  "requireAcknowledgment": true,
  "enableResponse": true,
  "emergencyContact": "Fire Department",
  "emergencyPhone": "101",
  "autoExpireHours": 24,
  "repeatIntervalMinutes": 15
}
```

**Response:**
```json
{
  "success": true,
  "message": "Emergency alert issued successfully",
  "alertId": "a1b2c3d4-...",
  "alertNumber": "EA-2024-0015",
  "status": "Active",
  "severity": "Critical",
  "targetCount": 156,
  "deliveredCount": 152,
  "issuedAt": "2024-12-15T14:30:00Z",
  "affectedArea": "Building A, 5th Floor",
  "channelsUsed": ["Push", "SMS", "Email"],
  "warnings": ["Only 152/156 notifications delivered"]
}
```

---

### Get Alert Details

**GET** `/api/societies/{societyId}/emergencyalerts/{alertId}`

**Response:**
```json
{
  "alertId": "a1b2c3d4-...",
  "alertNumber": "EA-2024-0015",
  "emergencyType": "Fire",
  "emergencyTypeDisplay": "🔥 Fire",
  "severity": "Critical",
  "severityDisplay": "Critical",
  "title": "Fire on 5th Floor - Building A",
  "message": "A fire has been reported...",
  "instructions": "1. Leave immediately...",
  "targetScope": "Building",
  "affectedArea": "Building A, 5th Floor",
  "channels": "Push,SMS,Email",
  "status": "Active",
  "imageUrl": null,
  "emergencyContact": "Fire Department",
  "emergencyPhone": "101",
  "targetCount": 156,
  "deliveredCount": 152,
  "acknowledgedCount": 98,
  "safeCount": 85,
  "needHelpCount": 3,
  "evacuatedCount": 45,
  "noResponseCount": 23,
  "acknowledgmentRate": 83.3,
  "responseRate": 85.3,
  "issuedAt": "2024-12-15T14:30:00Z",
  "resolvedAt": null,
  "resolutionNotes": null,
  "allClearSent": false,
  "allClearAt": null,
  "autoExpireHours": 24,
  "repeatIntervalMinutes": 15,
  "repeatCount": 2,
  "issuedByName": "Security Admin",
  "createdAt": "2024-12-15T14:30:00Z",
  "updates": [
    {
      "updateId": "u1a2b3c4-...",
      "sequence": 1,
      "updateType": "Update",
      "newSeverity": null,
      "title": "Fire contained",
      "message": "Fire department is on site. Fire has been contained to one room.",
      "notifiedCount": 150,
      "createdByName": "Security Admin",
      "createdAt": "2024-12-15T14:45:00Z"
    }
  ]
}
```

---

### Search Alerts

**GET** `/api/societies/{societyId}/emergencyalerts`

**Query Parameters:**
| Parameter | Type | Description |
|-----------|------|-------------|
| `status` | string | Active, Resolved, Cancelled, Expired |
| `emergencyType` | string | Filter by type |
| `severity` | string | Advisory, Warning, Critical, Evacuation |
| `fromDate` | datetime | Start date |
| `toDate` | datetime | End date |
| `activeOnly` | bool | Only active alerts |
| `sortBy` | string | IssuedAt, Severity, EmergencyType, Status |
| `sortDirection` | string | asc, desc |
| `page` | int | Page number |
| `pageSize` | int | Items per page |

**Response:**
```json
{
  "alerts": [
    {
      "alertId": "a1b2c3d4-...",
      "alertNumber": "EA-2024-0015",
      "emergencyType": "Fire",
      "severity": "Critical",
      "title": "Fire on 5th Floor - Building A",
      "targetScope": "Building",
      "affectedArea": "Building A, 5th Floor",
      "status": "Active",
      "targetCount": 156,
      "acknowledgedCount": 133,
      "needHelpCount": 3,
      "issuedAt": "2024-12-15T14:30:00Z",
      "resolvedAt": null
    }
  ],
  "totalCount": 25,
  "page": 1,
  "pageSize": 20,
  "totalPages": 2,
  "activeAlerts": 1,
  "criticalAlerts": 1
}
```

---

### Get Active Alerts

**GET** `/api/societies/{societyId}/emergencyalerts/active`

Returns only currently active alerts.

---

### Post Alert Update

Post an update for an ongoing emergency.

**POST** `/api/societies/{societyId}/emergencyalerts/{alertId}/updates`

**Request Body:**
```json
{
  "updateType": "Update",
  "newSeverity": null,
  "title": "Fire contained",
  "message": "Fire department is on site. Fire has been contained to one room. Continue to stay at assembly point.",
  "notifyAll": true
}
```

**Update Types:**
- `Update`: General update
- `Escalation`: Situation worsening (include `newSeverity`)
- `Deescalation`: Situation improving (include `newSeverity`)

**Response:**
```json
{
  "success": true,
  "message": "Update posted successfully",
  "updateId": "u1a2b3c4-...",
  "sequence": 2,
  "notifiedCount": 150
}
```

---

### Resolve Alert

**POST** `/api/societies/{societyId}/emergencyalerts/{alertId}/resolve`

**Request Body:**
```json
{
  "resolutionType": "Resolved",
  "notes": "Fire extinguished. All areas inspected and safe.",
  "sendAllClear": true,
  "allClearMessage": "The fire has been extinguished and the building is now safe. You may return to your units. Thank you for your cooperation."
}
```

**Resolution Types:**
- `Resolved`: Emergency resolved normally
- `Cancelled`: Alert was issued in error

**Response:**
```json
{
  "success": true,
  "message": "Alert resolved",
  "status": "Resolved",
  "resolvedAt": "2024-12-15T15:30:00Z",
  "allClearSent": true,
  "allClearNotifiedCount": 152
}
```

---

## Response Management

### Get Responses

**GET** `/api/societies/{societyId}/emergencyalerts/{alertId}/responses`

**Query Parameters:**
| Parameter | Type | Description |
|-----------|------|-------------|
| `responseType` | string | Safe, NeedHelp, Evacuated, Acknowledged |
| `needsAssistance` | bool | Filter by assistance needed |
| `followupRequired` | bool | Filter by followup status |
| `followupCompleted` | bool | Filter completed followups |
| `page` | int | Page number |
| `pageSize` | int | Items per page |

**Response:**
```json
{
  "responses": [
    {
      "responseId": "r1a2b3c4-...",
      "alertId": "a1b2c3d4-...",
      "userId": "u1a2b3c4-...",
      "userName": "Rahul Sharma",
      "unitNumber": "A-501",
      "buildingName": "Tower A",
      "responseType": "NeedHelp",
      "message": "Elderly person needs assistance evacuating",
      "location": "Unit A-501",
      "peopleCount": 3,
      "needsAssistance": true,
      "assistanceNeeded": "Mobility assistance for elderly",
      "platform": "Android",
      "respondedAt": "2024-12-15T14:35:00Z",
      "followupRequired": true,
      "followupCompleted": false,
      "followupNotes": null
    }
  ],
  "totalCount": 133,
  "page": 1,
  "pageSize": 50,
  "summary": {
    "totalResponses": 133,
    "safe": 85,
    "needHelp": 3,
    "evacuated": 45,
    "notAffected": 0,
    "acknowledged": 0,
    "needsAssistance": 5,
    "pendingFollowup": 3
  }
}
```

---

### Get Need-Help Responses

**GET** `/api/societies/{societyId}/emergencyalerts/{alertId}/responses/need-help`

Returns only responses where residents need help.

---

### Get Pending Followups

**GET** `/api/societies/{societyId}/emergencyalerts/{alertId}/responses/pending-followup`

Returns responses that require followup.

---

### Complete Followup

**POST** `/api/societies/{societyId}/emergencyalerts/{alertId}/responses/complete-followup`

**Request Body:**
```json
{
  "responseId": "r1a2b3c4-...",
  "notes": "Security escorted elderly resident to assembly point"
}
```

---

## Emergency Contacts

### Create Contact

**POST** `/api/societies/{societyId}/emergencyalerts/contacts`

**Request Body:**
```json
{
  "contactType": "Fire",
  "name": "City Fire Department",
  "phone": "101",
  "alternatePhone": "022-22345678",
  "address": "123 Fire Station Road",
  "notes": "Available 24/7",
  "displayOrder": 1
}
```

### Get Contacts

**GET** `/api/societies/{societyId}/emergencyalerts/contacts`

**Response:**
```json
[
  {
    "contactId": "c1a2b3c4-...",
    "contactType": "Fire",
    "contactTypeDisplay": "🔥 Fire Department",
    "name": "City Fire Department",
    "phone": "101",
    "alternatePhone": "022-22345678",
    "address": "123 Fire Station Road",
    "notes": "Available 24/7",
    "displayOrder": 1,
    "isActive": true
  },
  {
    "contactId": "c2b3c4d5-...",
    "contactType": "Ambulance",
    "contactTypeDisplay": "🚑 Ambulance",
    "name": "Emergency Medical Services",
    "phone": "108",
    "displayOrder": 2,
    "isActive": true
  }
]
```

---

## Dashboard & Statistics

### Get Dashboard

**GET** `/api/societies/{societyId}/emergencyalerts/dashboard`

**Response:**
```json
{
  "societyId": "s1a2b3c4-...",
  "activeAlerts": [...],
  "totalActiveAlerts": 1,
  "criticalAlerts": 1,
  "pendingResponses": 23,
  "needHelpCount": 3,
  "pendingFollowups": 3,
  "emergencyContacts": [...],
  "recentActivity": [
    {
      "alertId": "a1b2c3d4-...",
      "alertNumber": "EA-2024-0015",
      "activityType": "Response",
      "description": "Rahul Sharma responded: Safe",
      "userName": "Rahul Sharma",
      "timestamp": "2024-12-15T14:40:00Z"
    }
  ]
}
```

### Get Statistics

**GET** `/api/societies/{societyId}/emergencyalerts/statistics`

**Query Parameters:**
| Parameter | Type | Description |
|-----------|------|-------------|
| `fromDate` | datetime | Start date (default: 12 months ago) |
| `toDate` | datetime | End date (default: today) |

**Response:**
```json
{
  "societyId": "s1a2b3c4-...",
  "fromDate": "2024-01-01T00:00:00Z",
  "toDate": "2024-12-15T00:00:00Z",
  "totalAlerts": 25,
  "activeAlerts": 1,
  "resolvedAlerts": 22,
  "cancelledAlerts": 2,
  "averageResolutionTimeMinutes": 45.5,
  "averageResponseRate": 85.3,
  "averageAcknowledgmentRate": 78.2,
  "byEmergencyType": {
    "Fire": 5,
    "Medical": 8,
    "Security": 6,
    "PowerOutage": 4,
    "Other": 2
  },
  "bySeverity": {
    "Advisory": 5,
    "Warning": 12,
    "Critical": 6,
    "Evacuation": 2
  },
  "byStatus": {
    "Active": 1,
    "Resolved": 22,
    "Cancelled": 2
  },
  "monthlyStats": [
    {
      "year": 2024,
      "month": 12,
      "monthName": "Dec 2024",
      "totalAlerts": 3,
      "criticalAlerts": 1,
      "averageResponseTimeMinutes": 38
    }
  ],
  "recentAlerts": [...]
}
```

---

## User Endpoints

### Get Active Alerts for User

**GET** `/api/useremergency/alerts?societyId={societyId}`

**Response:**
```json
{
  "alerts": [
    {
      "alertId": "a1b2c3d4-...",
      "alertNumber": "EA-2024-0015",
      "emergencyType": "Fire",
      "emergencyTypeDisplay": "🔥 Fire",
      "severity": "Critical",
      "severityColor": "#dc3545",
      "title": "Fire on 5th Floor - Building A",
      "message": "A fire has been reported...",
      "instructions": "1. Leave immediately...",
      "affectedArea": "Building A, 5th Floor",
      "imageUrl": null,
      "emergencyContact": "Fire Department",
      "emergencyPhone": "101",
      "status": "Active",
      "requireAcknowledgment": true,
      "enableResponse": true,
      "hasResponded": false,
      "myResponse": null,
      "myResponseAt": null,
      "issuedAt": "2024-12-15T14:30:00Z",
      "resolvedAt": null,
      "allClearSent": false,
      "updates": [...]
    }
  ],
  "totalActive": 1,
  "requiringResponse": 1
}
```

---

### Submit Response

**POST** `/api/useremergency/respond`

**Request Body:**
```json
{
  "alertId": "a1b2c3d4-...",
  "responseType": "Safe",
  "message": "All family members accounted for",
  "location": "Assembly point - Parking Lot",
  "peopleCount": 4,
  "needsAssistance": false,
  "assistanceNeeded": null,
  "platform": "Android"
}
```

**Response Types:**
| Type | Description |
|------|-------------|
| `Acknowledged` | Confirmed receipt |
| `Safe` | User is safe |
| `NeedHelp` | User needs assistance |
| `Evacuated` | User has evacuated |
| `NotAffected` | User is not affected |

**Response:**
```json
{
  "success": true,
  "message": "Response submitted successfully",
  "responseId": "r1a2b3c4-...",
  "responseType": "Safe",
  "respondedAt": "2024-12-15T14:40:00Z",
  "followupRequired": false
}
```

---

### Quick Acknowledge

**POST** `/api/useremergency/alerts/{alertId}/acknowledge`

Quick acknowledgment without additional details.

---

### Mark Safe

**POST** `/api/useremergency/alerts/{alertId}/mark-safe?peopleCount=4`

Quick safe response with optional people count.

---

### Request Help

**POST** `/api/useremergency/alerts/{alertId}/need-help`

**Request Body:**
```json
{
  "message": "Elderly person cannot walk down stairs",
  "location": "Unit A-501",
  "peopleCount": 3,
  "assistanceNeeded": "Mobility assistance for elderly person"
}
```

---

### Get Emergency Contacts

**GET** `/api/useremergency/contacts?societyId={societyId}`

Returns emergency contacts for quick access.

---

## Alert Lifecycle

```
Issue Alert → Active → [Updates] → Resolved/Cancelled
                ↓
           Auto-Expire (if configured)
```

**Status Transitions:**
- `Active`: Alert is current and active
- `Resolved`: Emergency resolved, all-clear sent
- `Cancelled`: Alert was issued in error
- `Expired`: Auto-expired after configured hours

---

## Notification Behavior

### Channel Priority
1. **Push Notification**: Immediate, high-priority
2. **SMS**: Critical delivery, backup for push
3. **Email**: Full details with instructions
4. **WhatsApp**: (Future)

### Quiet Hours Bypass
Emergency alerts bypass quiet hours by default. Set `bypassQuietHours: true` (default).

### Alert Repeats
For critical alerts, set `repeatIntervalMinutes` to re-notify non-responders periodically.

---

## Best Practices

1. **Use appropriate severity**: Reserve "Evacuation" for life-threatening situations
2. **Provide clear instructions**: Include specific actions residents should take
3. **Set emergency contacts**: Pre-configure all emergency numbers
4. **Monitor responses**: Track "NeedHelp" responses immediately
5. **Post updates**: Keep residents informed during ongoing emergencies
6. **Send all-clear**: Always resolve alerts properly
7. **Complete followups**: Ensure all assistance requests are addressed
8. **Review statistics**: Analyze response rates to improve preparedness
