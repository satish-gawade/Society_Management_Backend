# Offline Sync API Documentation

## Overview

The Offline Sync API enables security personnel mobile apps to operate offline and synchronize batched operations (visitor logs, deliveries, complaints, media) when connectivity is restored. The API maps temporary client IDs to server IDs and returns an acknowledgment map.

## Key Features

- **Batch Operation Processing**: Process up to 100 operations per request
- **Media Upload Support**: Upload photos/signatures as base64 in the same request
- **ID Mapping**: Map client temporary IDs to server-generated IDs
- **Duplicate Detection**: Skip already-processed operations using payload hashing
- **Conflict Resolution**: Detect and resolve sync conflicts
- **Delta Sync**: Request only server changes since last sync
- **Device Registration**: Track and manage sync-enabled devices

## Configuration

No additional configuration required. Uses existing blob storage settings for media uploads.

## API Endpoints

### Process Sync Batch

**POST /api/Sync**

Process batched offline operations and return ID mappings.

**Request:**
```json
{
  "deviceId": "unique-device-identifier",
  "deviceType": "Android",
  "appVersion": "1.0.0",
  "lastSyncTimestamp": "2024-01-15T08:00:00Z",
  "societyId": "guid",
  "operations": [
    {
      "tempId": "local-001",
      "entityType": "Visitor",
      "operationType": "Create",
      "sequenceNumber": 1,
      "clientTimestamp": "2024-01-15T10:30:00Z",
      "data": {
        "unitId": "guid",
        "name": "John Doe",
        "mobile": "9876543210",
        "purpose": "Guest",
        "hasVehicle": true,
        "vehicleNumber": "MH01AB1234",
        "entryTime": "2024-01-15T10:30:00Z",
        "entryGate": "Main Gate",
        "photoTempId": "media-001"
      },
      "mediaTempIds": ["media-001"]
    },
    {
      "tempId": "local-002",
      "entityType": "VisitorCheckout",
      "operationType": "Update",
      "sequenceNumber": 2,
      "clientTimestamp": "2024-01-15T11:45:00Z",
      "serverId": "visitor-guid",
      "data": {
        "visitorId": "visitor-guid",
        "exitTime": "2024-01-15T11:45:00Z",
        "exitGate": "Main Gate"
      }
    },
    {
      "tempId": "local-003",
      "entityType": "Delivery",
      "operationType": "Create",
      "sequenceNumber": 3,
      "clientTimestamp": "2024-01-15T12:00:00Z",
      "data": {
        "unitId": "guid",
        "courierCompany": "FedEx",
        "courierPersonName": "Mike",
        "awbNumber": "FDX123456",
        "deliveryType": "Parcel",
        "packageCount": 2,
        "entryTime": "2024-01-15T12:00:00Z",
        "packagePhotoTempId": "media-002"
      }
    }
  ],
  "mediaUploads": [
    {
      "tempMediaId": "media-001",
      "operationTempId": "local-001",
      "mediaType": "Photo",
      "fieldName": "PhotoUrl",
      "fileName": "visitor_photo.jpg",
      "contentType": "image/jpeg",
      "base64Content": "/9j/4AAQSkZJRg..."
    },
    {
      "tempMediaId": "media-002",
      "operationTempId": "local-003",
      "mediaType": "Photo",
      "fieldName": "PackagePhotoUrl",
      "fileName": "package_photo.jpg",
      "contentType": "image/jpeg",
      "base64Content": "/9j/4AAQSkZJRg..."
    }
  ],
  "requestServerChanges": true,
  "requestedEntityTypes": ["Visitor", "Delivery"]
}
```

**Response (200 OK):**
```json
{
  "sessionId": "guid",
  "status": "Completed",
  "serverTimestamp": "2024-01-15T12:05:00Z",
  "totalOperations": 3,
  "successCount": 3,
  "failedCount": 0,
  "skippedCount": 0,
  "conflictCount": 0,
  "processingDurationMs": 450,
  "idMappings": {
    "local-001": {
      "tempId": "local-001",
      "serverId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "entityType": "Visitor",
      "status": "Success"
    },
    "local-002": {
      "tempId": "local-002",
      "serverId": "visitor-guid",
      "entityType": "VisitorCheckout",
      "status": "Success"
    },
    "local-003": {
      "tempId": "local-003",
      "serverId": "7a85f64-5717-4562-b3fc-2c963f66afa7",
      "entityType": "Delivery",
      "status": "Success"
    }
  },
  "mediaMappings": {
    "media-001": {
      "tempMediaId": "media-001",
      "serverUrl": "https://storage.blob.core.windows.net/sync-media/guid/media-001.jpg",
      "status": "Success"
    },
    "media-002": {
      "tempMediaId": "media-002",
      "serverUrl": "https://storage.blob.core.windows.net/sync-media/guid/media-002.jpg",
      "status": "Success"
    }
  },
  "operationResults": [
    {
      "tempId": "local-001",
      "serverId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "entityType": "Visitor",
      "operationType": "Create",
      "status": "Success",
      "processingDurationMs": 120
    },
    {
      "tempId": "local-002",
      "serverId": "visitor-guid",
      "entityType": "VisitorCheckout",
      "operationType": "Update",
      "status": "Success",
      "processingDurationMs": 80
    },
    {
      "tempId": "local-003",
      "serverId": "7a85f64-5717-4562-b3fc-2c963f66afa7",
      "entityType": "Delivery",
      "operationType": "Create",
      "status": "Success",
      "processingDurationMs": 150
    }
  ],
  "serverChanges": {
    "sinceTimestamp": "2024-01-15T08:00:00Z",
    "untilTimestamp": "2024-01-15T12:05:00Z",
    "totalChanges": 5,
    "changes": [
      {
        "entityId": "guid",
        "entityType": "Visitor",
        "changeType": "Created",
        "changedAt": "2024-01-15T09:00:00Z",
        "data": { "...": "..." }
      }
    ],
    "hasMore": false
  }
}
```

### Register Device

**POST /api/Sync/device/register**

Register a device for offline sync.

**Request:**
```json
{
  "deviceIdentifier": "unique-device-uuid",
  "deviceType": "Android",
  "deviceName": "Samsung Galaxy S21",
  "osVersion": "Android 13",
  "appVersion": "1.0.0",
  "pushToken": "fcm-token-here",
  "societyId": "guid"
}
```

**Response:**
```json
{
  "deviceId": "guid",
  "deviceIdentifier": "unique-device-uuid",
  "isNewDevice": true,
  "lastSyncAt": null,
  "message": "Device registered successfully"
}
```

### Get Sync Status

**GET /api/Sync/status?deviceIdentifier={deviceId}**

Check sync status for a device.

**Response:**
```json
{
  "deviceId": "guid",
  "lastSyncAt": "2024-01-15T08:00:00Z",
  "pendingServerChanges": 15,
  "requiresFullSync": false,
  "serverTime": "2024-01-15T12:00:00Z",
  "supportedEntityTypes": ["Visitor", "Delivery", "Complaint", "VisitorCheckout", "DeliveryStatus"],
  "minAppVersion": "1.0.0",
  "appUpdateRequired": false
}
```

### Get Server Changes (Delta Sync)

**GET /api/Sync/changes?societyId={guid}&sinceTimestamp={datetime}&maxResults=100**

Get server changes since last sync for delta synchronization.

**Response:**
```json
{
  "sinceTimestamp": "2024-01-15T08:00:00Z",
  "untilTimestamp": "2024-01-15T12:00:00Z",
  "totalChanges": 25,
  "changes": [
    {
      "entityId": "guid",
      "entityType": "Visitor",
      "changeType": "Updated",
      "changedAt": "2024-01-15T10:00:00Z",
      "data": {
        "visitorId": "guid",
        "status": "CheckedOut",
        "exitTime": "2024-01-15T09:45:00Z"
      }
    }
  ],
  "hasMore": false,
  "continuationToken": null
}
```

### Update Push Token

**PATCH /api/Sync/device/{deviceId}/push-token**

Update device push notification token.

**Request Body:**
```
"new-fcm-token-string"
```

**Response:**
```json
{
  "message": "Push token updated"
}
```

### Get Unresolved Conflicts

**GET /api/Sync/conflicts**

Get conflicts requiring manual resolution.

**Response:**
```json
[
  {
    "conflictId": "guid",
    "tempId": "local-005",
    "serverId": "visitor-guid",
    "entityType": "Visitor",
    "conflictType": "ModifiedOnServer",
    "description": "The record was modified by another user",
    "clientData": { "name": "John" },
    "serverData": { "name": "Johnny" },
    "suggestedResolutions": ["ClientWins", "ServerWins", "Merged"]
  }
]
```

### Resolve Conflict

**POST /api/Sync/conflicts/resolve**

Resolve a sync conflict.

**Request:**
```json
{
  "conflictId": "guid",
  "resolution": "ServerWins",
  "mergedData": null
}
```

**Response:**
```json
{
  "conflictId": "guid",
  "status": "Resolved",
  "entityId": "visitor-guid"
}
```

### Get Sync Sessions (Admin)

**GET /api/Sync/sessions?societyId={guid}&status=Completed&page=1&pageSize=20**

Get sync session history (admin only).

**Response:**
```json
{
  "sessions": [
    {
      "sessionId": "guid",
      "deviceId": "guid",
      "deviceType": "Android",
      "appVersion": "1.0.0",
      "userId": "guid",
      "userName": "Security Guard 1",
      "status": "Completed",
      "totalOperations": 15,
      "successfulOperations": 15,
      "failedOperations": 0,
      "dataSizeBytes": 125000,
      "dataSizeFormatted": "122.07 KB",
      "processingDurationMs": 850,
      "createdAt": "2024-01-15T10:00:00Z",
      "processingCompletedAt": "2024-01-15T10:00:01Z"
    }
  ],
  "totalCount": 150,
  "page": 1,
  "pageSize": 20,
  "totalPages": 8,
  "statistics": {
    "totalSessions": 150,
    "totalOperations": 2500,
    "successfulOperations": 2480,
    "failedOperations": 20,
    "successRate": 99.2,
    "totalDataBytes": 15000000,
    "activeDevices": 5,
    "unresolvedConflicts": 2
  }
}
```

### Health Check

**GET /api/Sync/health**

Check sync service health (no auth required).

**Response:**
```json
{
  "status": "healthy",
  "serverTime": "2024-01-15T12:00:00Z",
  "supportedEntityTypes": ["Visitor", "VisitorCheckout", "Delivery", "DeliveryStatus", "Complaint"],
  "maxBatchSize": 100,
  "maxMediaSizeMB": 50,
  "apiVersion": "1.0"
}
```

## Supported Entity Types

| Entity Type | Operation Types | Description |
|------------|-----------------|-------------|
| Visitor | Create | Log visitor entry |
| VisitorCheckout | Update | Record visitor exit |
| Delivery | Create | Log delivery/parcel entry |
| DeliveryStatus | Update | Update delivery status (collected, rejected, etc.) |
| Complaint | Create | Report facility issues |

## Operation Statuses

| Status | Description |
|--------|-------------|
| Success | Operation processed successfully |
| Failed | Operation failed (check errorMessage) |
| Skipped | Duplicate operation (already processed) |
| Conflict | Conflict detected (needs resolution) |

## Conflict Types

| Type | Description |
|------|-------------|
| VersionMismatch | Record was modified since last sync |
| AlreadyExists | Record with same identifier exists |
| DeletedOnServer | Record was deleted on server |
| ModifiedOnServer | Record modified by another user |

## Error Codes

| Code | Description |
|------|-------------|
| DUPLICATE | Operation already processed |
| PROCESSING_ERROR | General processing error |
| ENTITY_NOT_FOUND | Referenced entity not found |
| VALIDATION_ERROR | Data validation failed |
| MEDIA_UPLOAD_FAILED | Media upload failed |

## Best Practices

### Client Implementation

1. **Assign Unique Temp IDs**: Use UUIDs for temporary IDs to avoid collisions
2. **Order Operations**: Set correct sequence numbers for dependent operations
3. **Batch Efficiently**: Group related operations in single batches
4. **Handle Failures**: Retry failed operations with exponential backoff
5. **Store Mappings**: Persist ID mappings locally for future updates

### Media Handling

1. **Compress Images**: Compress before base64 encoding
2. **Limit Size**: Keep individual media under 5MB
3. **Reference Correctly**: Link media temp IDs to operations
4. **Verify Upload**: Check media mapping status in response

### Conflict Resolution

1. **Review Conflicts**: Show conflicts to user for review
2. **Auto-resolve**: For non-critical data, auto-resolve with ServerWins
3. **Merge Data**: For complex conflicts, merge field-by-field

### Delta Sync

1. **Track Timestamp**: Store server timestamp for next sync
2. **Limit Results**: Use maxResults to paginate large changesets
3. **Handle hasMore**: Continue fetching if hasMore is true

## Offline Flow

```
┌─────────────────────────────────────────────────────────────┐
│                     OFFLINE MODE                             │
├─────────────────────────────────────────────────────────────┤
│  1. Security app captures visitor/delivery data              │
│  2. Assigns temporary IDs (temp-001, temp-002, etc.)         │
│  3. Captures photos with temp media IDs                      │
│  4. Stores operations in local SQLite database               │
│  5. Queues operations with sequence numbers                  │
└─────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────┐
│                   CONNECTIVITY RESTORED                      │
├─────────────────────────────────────────────────────────────┤
│  1. Check sync status: GET /api/Sync/status                  │
│  2. Batch operations from queue                              │
│  3. Include media as base64 in request                       │
│  4. POST /api/Sync with batch                                │
└─────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────┐
│                    PROCESS RESPONSE                          │
├─────────────────────────────────────────────────────────────┤
│  1. Update local records with server IDs                     │
│  2. Replace temp media URLs with server URLs                 │
│  3. Mark synced operations as complete                       │
│  4. Handle conflicts if any                                  │
│  5. Store server timestamp for next sync                     │
│  6. Request server changes for local updates                 │
└─────────────────────────────────────────────────────────────┘
```

## Authorization

| Endpoint | Required Policy |
|----------|-----------------|
| POST /api/Sync | SecurityPersonnel |
| POST /api/Sync/device/register | SecurityPersonnel |
| GET /api/Sync/status | SecurityPersonnel |
| GET /api/Sync/changes | SecurityPersonnel |
| PATCH /api/Sync/device/{id}/push-token | SecurityPersonnel |
| GET /api/Sync/conflicts | SecurityPersonnel |
| POST /api/Sync/conflicts/resolve | SecurityPersonnel |
| GET /api/Sync/sessions | AdminRoles |
| GET /api/Sync/sessions/{id} | AdminRoles |
| GET /api/Sync/health | Anonymous |

## Limits

| Limit | Value |
|-------|-------|
| Max operations per batch | 100 |
| Max request size | 50 MB |
| Max media size per file | 10 MB |
| Max server changes per request | 500 |
| Duplicate detection window | 24 hours |
| Full sync required after | 7 days |

## Enhanced Conflict Resolution

The offline sync system provides comprehensive conflict resolution capabilities to ensure data integrity during synchronization.

### Conflict Resolution Strategies

| Strategy | Description | Use Case |
|----------|-------------|----------|
| LastWriteWins | Uses timestamp to determine winner | Non-critical data |
| ClientWins | Client data always takes precedence | Offline-first priority |
| ServerWins | Server data always takes precedence | Server-authoritative data |
| FieldLevelMerge | Merges individual fields based on authority | Complex entities |
| ManualReview | Requires explicit resolution | Critical conflicts |

### Field Authority Rules

Different fields have different merge authority:

**Server Authority Fields** (always use server value):
- VisitorId, DeliveryId, ComplaintId (system IDs)
- PassNumber, TrackingNumber, ComplaintNumber (generated)
- CreatedAt, CreatedBy (audit)
- Status, AssignedTo (workflow)

**Client Authority Fields** (prefer client value):
- PhotoUrl, SignatureUrl (captured media)
- SecurityRemarks, Notes (security officer input)
- Description, Location (original capture)

### Get Extended Conflict Info

**GET /api/Sync/conflicts/extended**

Get detailed conflict information including field-level analysis.

**Response:**
```json
[
  {
    "conflictId": "guid",
    "tempId": "local-005",
    "serverId": "visitor-guid",
    "entityType": "Visitor",
    "conflictType": "ModifiedOnServer",
    "description": "The record was modified by another user",
    "recommendedStrategy": "FieldLevelMerge",
    "conflictingFields": [
      {
        "fieldName": "Name",
        "clientValue": "John Doe",
        "serverValue": "Johnny Doe",
        "authority": "None",
        "suggestedResolution": "ClientWins"
      },
      {
        "fieldName": "Notes",
        "clientValue": "Updated notes",
        "serverValue": "Original notes",
        "authority": "Client",
        "suggestedResolution": "ClientWins"
      }
    ],
    "session": {
      "sessionId": "guid",
      "deviceType": "Android",
      "appVersion": "1.0.0",
      "syncedAt": "2024-01-15T10:00:00Z"
    },
    "occurredAt": "2024-01-15T10:05:00Z"
  }
]
```

### Resolve with Strategy

**POST /api/Sync/conflicts/resolve-with-strategy**

Resolve a conflict using a specific strategy with optional field-level control.

**Request:**
```json
{
  "conflictId": "guid",
  "strategy": "FieldLevelMerge",
  "fieldResolutions": [
    {
      "fieldName": "Name",
      "choice": "UseClient"
    },
    {
      "fieldName": "Notes",
      "choice": "CustomValue",
      "customValue": "Merged: Updated notes (from client)"
    }
  ]
}
```

### Batch Resolve Conflicts

**POST /api/Sync/conflicts/batch-resolve**

Efficiently resolve multiple conflicts at once.

**Request:**
```json
{
  "resolutions": [
    {
      "conflictId": "guid1",
      "strategy": "ServerWins"
    },
    {
      "conflictId": "guid2",
      "strategy": "ClientWins"
    }
  ],
  "applyUniformStrategy": false
}
```

**Response:**
```json
{
  "totalRequested": 2,
  "successCount": 2,
  "failedCount": 0,
  "results": [
    {
      "conflictId": "guid1",
      "status": "Resolved",
      "entityId": "visitor-guid1"
    },
    {
      "conflictId": "guid2",
      "status": "Resolved",
      "entityId": "visitor-guid2"
    }
  ],
  "processedAt": "2024-01-15T12:00:00Z"
}
```

### Preview Merge Result

**POST /api/Sync/conflicts/merge-preview**

Preview what merged data would look like before committing.

**Request:**
```json
{
  "entityType": "Visitor",
  "clientData": {
    "name": "John Doe",
    "mobile": "9876543210",
    "notes": "Client notes"
  },
  "serverData": {
    "name": "John D.",
    "mobile": "9876543210",
    "notes": "Server notes"
  },
  "strategy": "FieldLevelMerge"
}
```

**Response:**
```json
{
  "strategy": "FieldLevelMerge",
  "mergedData": {
    "name": "John Doe",
    "mobile": "9876543210",
    "notes": "Client notes"
  },
  "fieldsFromClient": ["name", "notes"],
  "fieldsFromServer": ["mobile"],
  "conflictingFields": [
    {
      "fieldName": "name",
      "clientValue": "John Doe",
      "serverValue": "John D.",
      "suggestedResolution": "ClientWins"
    }
  ],
  "requiresManualReview": false
}
```

## Duplicate Detection

### Check for Duplicates

**POST /api/Sync/duplicate-check**

Proactively check if an operation would create a duplicate before syncing.

**Request:**
```json
{
  "entityType": "Visitor",
  "data": {
    "mobile": "9876543210",
    "unitId": "guid",
    "entryTime": "2024-01-15T10:30:00Z"
  },
  "since": "2024-01-14T00:00:00Z"
}
```

**Response:**
```json
{
  "isDuplicate": false,
  "isPotentialDuplicate": true,
  "confidence": 0.85,
  "matchedFields": ["Mobile", "UnitId", "EntryTime"],
  "recommendedAction": "ReviewOrMerge",
  "potentialMatches": [
    {
      "entityId": "guid",
      "entityType": "Visitor",
      "confidence": 0.85,
      "matchedFields": ["Mobile", "UnitId"],
      "summary": "Visitor John (9876543210) at Unit A-101",
      "createdAt": "2024-01-15T10:25:00Z"
    }
  ]
}
```

### Duplicate Detection Strategies

| Strategy | Description | Confidence |
|----------|-------------|------------|
| PayloadHash | SHA256 hash match of entire payload | 100% |
| TempIdRetry | Same temp ID within time window | 95% |
| BusinessKey | Match on key fields (mobile+unit+time) | 85-95% |

## Sequence Validation

### Validate Operation Sequence

**POST /api/Sync/sequence-validate**

Validate that operations are in correct order before processing.

**Request:**
```json
{
  "operations": [
    {
      "tempId": "local-002",
      "entityType": "VisitorCheckout",
      "sequenceNumber": 1,
      "clientTimestamp": "2024-01-15T11:45:00Z"
    },
    {
      "tempId": "local-001",
      "entityType": "Visitor",
      "sequenceNumber": 2,
      "clientTimestamp": "2024-01-15T10:30:00Z"
    }
  ]
}
```

**Response:**
```json
{
  "isValid": false,
  "hasSequenceConflicts": true,
  "canAutoReorder": true,
  "issues": [
    {
      "issueType": "SequenceConflict",
      "description": "Checkout must come after check-in",
      "affectedTempIds": ["local-002", "local-001"],
      "recommendation": "Reorder by timestamp",
      "canAutoResolve": true
    }
  ],
  "reorderedOperations": [
    {
      "tempId": "local-001",
      "entityType": "Visitor",
      "sequenceNumber": 1
    },
    {
      "tempId": "local-002",
      "entityType": "VisitorCheckout",
      "sequenceNumber": 2
    }
  ],
  "message": "Sequence conflicts detected but can be auto-resolved"
}
```

## Conflict Analysis (Admin)

### Get Conflict Analysis

**GET /api/Sync/conflicts/analysis?startDate=2024-01-01&endDate=2024-01-31**

Get insights into conflict patterns and resolution effectiveness.

**Response:**
```json
{
  "startDate": "2024-01-01T00:00:00Z",
  "endDate": "2024-01-31T23:59:59Z",
  "totalConflicts": 45,
  "resolvedConflicts": 42,
  "pendingConflicts": 3,
  "resolutionRate": 93.3,
  "averageResolutionTimeHours": 2.5,
  "byConflictType": {
    "ModifiedOnServer": 25,
    "VersionMismatch": 15,
    "AlreadyExists": 5
  },
  "byEntityType": {
    "Visitor": 30,
    "Delivery": 10,
    "Complaint": 5
  },
  "byResolutionStrategy": {
    "FieldLevelMerge": 20,
    "ClientWins": 15,
    "ServerWins": 7
  },
  "dailyTrend": [
    { "date": "2024-01-15", "totalConflicts": 5, "resolved": 4, "pending": 1 }
  ],
  "patterns": [
    {
      "patternType": "PeakHourConflicts",
      "description": "High conflicts at 9:00 (12 conflicts)",
      "occurrences": 12,
      "severity": "Medium",
      "recommendation": "Consider increasing sync frequency during peak hours"
    }
  ],
  "recommendations": [
    "High rate of version mismatches suggests sync frequency should be increased",
    "Consider enabling auto-resolution for common conflict types"
  ]
}
```

## Idempotency

### Check Idempotency

**POST /api/Sync/idempotency-check**

Check if an operation with a given key was already processed (for safe retries).

**Request:**
```json
{
  "idempotencyKey": "sha256-hash-of-payload",
  "entityType": "Visitor"
}
```

**Response:**
```json
{
  "alreadyProcessed": true,
  "existingEntityId": "visitor-guid",
  "processedAt": "2024-01-15T10:30:00Z",
  "message": "Operation already processed"
}
```

## Updated Authorization

| Endpoint | Required Policy |
|----------|-----------------|
| POST /api/Sync | SecurityPersonnel |
| POST /api/Sync/device/register | SecurityPersonnel |
| GET /api/Sync/status | SecurityPersonnel |
| GET /api/Sync/changes | SecurityPersonnel |
| PATCH /api/Sync/device/{id}/push-token | SecurityPersonnel |
| GET /api/Sync/conflicts | SecurityPersonnel |
| GET /api/Sync/conflicts/extended | SecurityPersonnel |
| POST /api/Sync/conflicts/resolve | SecurityPersonnel |
| POST /api/Sync/conflicts/resolve-with-strategy | SecurityPersonnel |
| POST /api/Sync/conflicts/batch-resolve | SecurityPersonnel |
| POST /api/Sync/conflicts/merge-preview | SecurityPersonnel |
| POST /api/Sync/duplicate-check | SecurityPersonnel |
| POST /api/Sync/sequence-validate | SecurityPersonnel |
| POST /api/Sync/idempotency-check | SecurityPersonnel |
| POST /api/Sync/media/chunked/initiate | SecurityPersonnel |
| POST /api/Sync/media/chunked/upload | SecurityPersonnel |
| POST /api/Sync/media/chunked/complete | SecurityPersonnel |
| GET /api/Sync/media/chunked/{uploadId}/status | SecurityPersonnel |
| POST /api/Sync/media/chunked/{uploadId}/resume | SecurityPersonnel |
| POST /api/Sync/media/chunked/{uploadId}/cancel | SecurityPersonnel |
| POST /api/Sync/media/chunked/associate | SecurityPersonnel |
| GET /api/Sync/media/chunked | SecurityPersonnel |
| GET /api/Sync/conflicts/analysis | AdminRoles |
| GET /api/Sync/sessions | AdminRoles |
| GET /api/Sync/sessions/{id} | AdminRoles |
| GET /api/Sync/health | Anonymous |

## Chunked Media Upload

For large files (photos, videos) or unreliable network conditions, use the chunked upload API for reliable, resumable uploads.

### Features

- **Resumable**: Resume interrupted uploads by sending only missing chunks
- **Integrity Verification**: MD5 hash per chunk, SHA256 for final file
- **Server-side Association**: Link uploaded media to entities after completion
- **Expiry Management**: Uploads expire after 24 hours if not completed
- **Progress Tracking**: Real-time progress and status

### Limits

| Limit | Value |
|-------|-------|
| Max file size | 500 MB |
| Chunk size | 64 KB - 5 MB |
| Default chunk size | 1 MB |
| Upload expiry | 24 hours |
| Request size per chunk | 10 MB |

### Initiate Chunked Upload

**POST /api/Sync/media/chunked/initiate**

Start a new chunked upload session.

**Request:**
```json
{
  "deviceId": "unique-device-identifier",
  "tempMediaId": "local-media-001",
  "fileName": "visitor_photo.jpg",
  "contentType": "image/jpeg",
  "mediaType": "Photo",
  "totalSizeBytes": 5242880,
  "chunkSizeBytes": 1048576,
  "expectedFileHash": "a3f2e8c9d4b1a5f6...",
  "societyId": "guid",
  "entityType": "Visitor",
  "entityId": "visitor-guid",
  "fieldName": "PhotoUrl"
}
```

**Response:**
```json
{
  "uploadId": "guid",
  "tempMediaId": "local-media-001",
  "totalChunks": 5,
  "chunkSizeBytes": 1048576,
  "expiresAt": "2024-01-16T12:00:00Z",
  "status": "Initialized",
  "message": "Upload initialized. Send 5 chunks of 1048576 bytes each."
}
```

### Upload Chunk

**POST /api/Sync/media/chunked/upload**

Upload a single chunk. Chunks can be uploaded in any order.

**Request:**
```json
{
  "uploadId": "guid",
  "chunkNumber": 1,
  "chunkHash": "d41d8cd98f00b204...",
  "chunkData": "base64-encoded-chunk-data",
  "isRetry": false
}
```

**Response:**
```json
{
  "uploadId": "guid",
  "chunkNumber": 1,
  "status": "Received",
  "chunksReceived": 1,
  "totalChunks": 5,
  "bytesUploaded": 1048576,
  "totalBytes": 5242880,
  "progressPercent": 20.0,
  "isComplete": false,
  "missingChunks": [2, 3, 4, 5]
}
```

### Complete Upload

**POST /api/Sync/media/chunked/complete**

Assemble chunks and finalize the upload.

**Request:**
```json
{
  "uploadId": "guid",
  "finalFileHash": "a3f2e8c9d4b1a5f6...",
  "autoAssociate": true
}
```

**Response:**
```json
{
  "uploadId": "guid",
  "tempMediaId": "local-media-001",
  "serverUrl": "https://storage.blob.core.windows.net/sync-media/...",
  "status": "Completed",
  "fileHash": "a3f2e8c9d4b1a5f6...",
  "hashVerified": true,
  "fileSizeBytes": 5242880,
  "isAssociated": true,
  "entityId": "visitor-guid",
  "processingDurationMs": 1250
}
```

### Get Upload Status

**GET /api/Sync/media/chunked/{uploadId}/status**

Check upload progress and chunk status.

**Response:**
```json
{
  "uploadId": "guid",
  "tempMediaId": "local-media-001",
  "fileName": "visitor_photo.jpg",
  "status": "InProgress",
  "totalSizeBytes": 5242880,
  "bytesUploaded": 3145728,
  "totalChunks": 5,
  "chunksReceived": 3,
  "progressPercent": 60.0,
  "receivedChunks": [1, 2, 3],
  "missingChunks": [4, 5],
  "expiresAt": "2024-01-16T12:00:00Z",
  "lastActivityAt": "2024-01-15T12:30:00Z",
  "createdAt": "2024-01-15T12:00:00Z"
}
```

### Resume Upload

**POST /api/Sync/media/chunked/{uploadId}/resume**

Resume an interrupted upload and extend expiry.

**Response:**
```json
{
  "uploadId": "guid",
  "status": "Resumable",
  "chunkSizeBytes": 1048576,
  "totalChunks": 5,
  "missingChunks": [4, 5],
  "receivedChunks": [1, 2, 3],
  "newExpiresAt": "2024-01-17T12:00:00Z",
  "message": "Resume upload. Missing 2 chunks."
}
```

### Cancel Upload

**POST /api/Sync/media/chunked/{uploadId}/cancel**

Cancel an upload and cleanup temporary chunks.

**Request (optional):**
```json
{
  "uploadId": "guid",
  "reason": "User cancelled"
}
```

**Response:**
```json
{
  "uploadId": "guid",
  "status": "Cancelled",
  "message": "Upload cancelled successfully"
}
```

### Associate Media

**POST /api/Sync/media/chunked/associate**

Link a completed upload to an entity.

**Request:**
```json
{
  "uploadId": "guid",
  "entityType": "Visitor",
  "entityId": "visitor-guid",
  "fieldName": "PhotoUrl"
}
```

**Response:**
```json
{
  "uploadId": "guid",
  "associationId": "guid",
  "status": "Associated",
  "serverUrl": "https://storage.blob.core.windows.net/...",
  "entityType": "Visitor",
  "entityId": "visitor-guid"
}
```

### List Uploads

**GET /api/Sync/media/chunked?deviceId=xxx&status=InProgress&page=1&pageSize=20**

List user's uploads with filtering.

**Response:**
```json
{
  "uploads": [
    {
      "uploadId": "guid",
      "tempMediaId": "local-media-001",
      "fileName": "visitor_photo.jpg",
      "mediaType": "Photo",
      "status": "InProgress",
      "totalSizeBytes": 5242880,
      "bytesUploaded": 3145728,
      "progressPercent": 60.0,
      "createdAt": "2024-01-15T12:00:00Z",
      "expiresAt": "2024-01-16T12:00:00Z"
    }
  ],
  "totalCount": 1,
  "page": 1,
  "pageSize": 20,
  "totalPages": 1
}
```

### Chunked Upload Flow

```
┌─────────────────────────────────────────────────────────────┐
│                     1. INITIATE UPLOAD                       │
├─────────────────────────────────────────────────────────────┤
│  POST /api/Sync/media/chunked/initiate                       │
│  - Provide file metadata (name, size, type)                  │
│  - Receive upload ID and chunk configuration                 │
└─────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────┐
│                     2. UPLOAD CHUNKS                         │
├─────────────────────────────────────────────────────────────┤
│  POST /api/Sync/media/chunked/upload (for each chunk)        │
│  - Send chunk number + base64 data                           │
│  - Include MD5 hash for verification                         │
│  - Upload in any order, retry failed chunks                  │
│  - Track progress via response                               │
└─────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────┐
│                  3. COMPLETE UPLOAD                          │
├─────────────────────────────────────────────────────────────┤
│  POST /api/Sync/media/chunked/complete                       │
│  - Server assembles chunks                                   │
│  - Verifies SHA256 hash                                      │
│  - Stores final file                                         │
│  - Auto-associates with entity if configured                 │
└─────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────┐
│              4. ASSOCIATE (if not auto)                      │
├─────────────────────────────────────────────────────────────┤
│  POST /api/Sync/media/chunked/associate                      │
│  - Link uploaded media to Visitor/Delivery/Complaint         │
│  - Updates entity's photo URL field                          │
└─────────────────────────────────────────────────────────────┘
```

### Error Handling

| Status | Description | Action |
|--------|-------------|--------|
| NotFound | Upload doesn't exist | Re-initiate upload |
| Expired | Upload exceeded 24-hour limit | Re-initiate upload |
| InvalidChunk | Chunk number out of range | Check totalChunks |
| SizeMismatch | Chunk size doesn't match | Re-send chunk |
| HashMismatch | Chunk/file hash verification failed | Re-send chunk/file |
| MissingChunks | Not all chunks uploaded | Upload missing chunks |
| AlreadyCompleted | Upload already finished | Use serverUrl |

### Best Practices

1. **Calculate file hash** before starting upload for integrity verification
2. **Use chunk hashes** (MD5) to detect corruption early
3. **Track progress** and save state for resume capability
4. **Handle retries** with exponential backoff
5. **Clean up** cancelled uploads to free resources
6. **Use appropriate chunk size** based on network conditions:
   - Poor network: 256 KB - 512 KB
   - Normal network: 1 MB (default)
   - Fast network: 2 MB - 5 MB

---

## Sync Error Handling & Retry

The Sync API includes robust error handling with automatic retry policies and dead-letter queue management for failed operations.

### Configuration

Configure retry behavior in `appsettings.json`:

```json
{
  "SyncRetrySettings": {
    "MaxRetryAttempts": 5,
    "InitialRetryDelaySeconds": 30,
    "MaxRetryDelaySeconds": 3600,
    "RetryBackoffMultiplier": 2.0,
    "RetryJitterPercent": 20,
    "DeadLetterAfterMaxRetries": true,
    "EnableServiceBusDeadLetter": false,
    "ServiceBusConnectionString": "",
    "DeadLetterQueueName": "sync-dead-letter",
    "RetryQueueName": "sync-retry",
    "ProcessingBatchSize": 50,
    "RetryProcessingIntervalSeconds": 60,
    "CleanupRetainDays": 30,
    "RetryableErrorCodes": [
      "NETWORK_ERROR",
      "TIMEOUT",
      "SERVICE_UNAVAILABLE",
      "RATE_LIMITED",
      "TRANSIENT_ERROR"
    ],
    "NonRetryableErrorCodes": [
      "VALIDATION_ERROR",
      "DUPLICATE",
      "ENTITY_NOT_FOUND",
      "PERMISSION_DENIED",
      "INVALID_DATA"
    ]
  }
}
```

### Error Classification

Operations are classified as retryable or non-retryable based on error codes:

| Retryable Errors | Non-Retryable Errors |
|-----------------|---------------------|
| NETWORK_ERROR | VALIDATION_ERROR |
| TIMEOUT | DUPLICATE |
| SERVICE_UNAVAILABLE | ENTITY_NOT_FOUND |
| RATE_LIMITED | PERMISSION_DENIED |
| TRANSIENT_ERROR | INVALID_DATA |

### Retry Policy

The retry system uses **exponential backoff with jitter**:

```
delay = min(initialDelay * multiplier^retryCount, maxDelay) ± jitter
```

Example with default settings:
- Retry 1: ~30 seconds
- Retry 2: ~60 seconds
- Retry 3: ~120 seconds
- Retry 4: ~240 seconds
- Retry 5: ~480 seconds

After max retries, operations are moved to the dead-letter queue.

### API Endpoints

#### Get Retry Queue Items

**GET /api/Sync/retries**

Query retry queue with filtering.

**Query Parameters:**
- `societyId` (optional): Filter by society
- `userId` (optional): Filter by user
- `deviceId` (optional): Filter by device
- `entityType` (optional): Filter by entity type (Visitor, Delivery, Complaint)
- `errorCode` (optional): Filter by error code
- `status` (optional): Pending, Processing, Succeeded, Failed, DeadLettered
- `createdAfter` (optional): Filter by creation date
- `createdBefore` (optional): Filter by creation date
- `page` (default: 1): Page number
- `pageSize` (default: 20): Items per page

**Response:**
```json
{
  "items": [
    {
      "retryId": "guid",
      "originalOperationId": "guid",
      "tempId": "local-001",
      "entityType": "Visitor",
      "operationType": "Create",
      "errorCode": "NETWORK_ERROR",
      "errorMessage": "Connection timed out",
      "retryCount": 2,
      "maxRetries": 5,
      "status": "Pending",
      "nextRetryAt": "2024-01-15T14:30:00Z",
      "lastRetryAt": "2024-01-15T14:00:00Z",
      "createdAt": "2024-01-15T13:30:00Z"
    }
  ],
  "totalCount": 1,
  "page": 1,
  "pageSize": 20,
  "totalPages": 1,
  "statistics": {
    "pendingCount": 5,
    "processingCount": 2,
    "succeededCount": 150,
    "failedCount": 3,
    "deadLetteredCount": 1,
    "oldestPendingAt": "2024-01-15T10:00:00Z",
    "nextScheduledRetry": "2024-01-15T14:30:00Z",
    "byErrorCode": {
      "NETWORK_ERROR": 4,
      "TIMEOUT": 1
    },
    "byEntityType": {
      "Visitor": 3,
      "Delivery": 2
    }
  }
}
```

#### Get Retry Item Details

**GET /api/Sync/retries/{retryId}**

Get detailed information about a retry item including full payload and retry history.

**Response:**
```json
{
  "retryId": "guid",
  "originalOperationId": "guid",
  "sessionId": "guid",
  "userId": "guid",
  "societyId": "guid",
  "deviceId": "device-001",
  "tempId": "local-001",
  "serverId": null,
  "entityType": "Visitor",
  "operationType": "Create",
  "errorCode": "NETWORK_ERROR",
  "errorMessage": "Connection timed out",
  "exceptionType": "System.TimeoutException",
  "stackTrace": "...",
  "retryCount": 2,
  "maxRetries": 5,
  "status": "Pending",
  "priority": 1,
  "nextRetryAt": "2024-01-15T14:30:00Z",
  "lastRetryAt": "2024-01-15T14:00:00Z",
  "createdAt": "2024-01-15T13:30:00Z",
  "successedAt": null,
  "resultServerId": null,
  "payload": {
    "name": "John Doe",
    "mobile": "9876543210"
  },
  "retryHistory": [
    {
      "attemptNumber": 0,
      "attemptedAt": "2024-01-15T13:30:00Z",
      "result": "Initial Failure",
      "errorCode": "NETWORK_ERROR",
      "errorMessage": "Connection timed out",
      "durationMs": 0
    },
    {
      "attemptNumber": 1,
      "attemptedAt": "2024-01-15T14:00:00Z",
      "result": "Failed",
      "errorCode": "NETWORK_ERROR",
      "errorMessage": "Connection timed out",
      "durationMs": 5000
    }
  ]
}
```

#### Manual Retry

**POST /api/Sync/retries/manual**

Manually trigger retry for specific items or matching filter.

**Request (by IDs):**
```json
{
  "retryIds": ["guid1", "guid2"],
  "resetRetryCount": false,
  "processImmediately": true
}
```

**Request (by filter):**
```json
{
  "filter": {
    "societyId": "guid",
    "entityType": "Visitor",
    "errorCode": "NETWORK_ERROR"
  },
  "resetRetryCount": true,
  "processImmediately": true
}
```

**Response:**
```json
{
  "totalQueued": 5,
  "successCount": 3,
  "failedCount": 2,
  "skippedCount": 0,
  "results": [
    {
      "retryId": "guid",
      "tempId": "local-001",
      "status": "Succeeded",
      "resultServerId": "visitor-guid"
    },
    {
      "retryId": "guid",
      "tempId": "local-002",
      "status": "Failed",
      "errorCode": "NETWORK_ERROR",
      "errorMessage": "Still unavailable"
    }
  ],
  "processedAt": "2024-01-15T15:00:00Z",
  "processingDurationMs": 1250
}
```

#### Get Dead-Letter Items

**GET /api/Sync/dead-letter**

Query dead-letter queue for permanently failed operations.

**Query Parameters:**
- `societyId`, `entityType`, `reason`, `status`
- `createdAfter`, `createdBefore`
- `page`, `pageSize`

**Response:**
```json
{
  "items": [
    {
      "deadLetterId": "guid",
      "originalOperationId": "guid",
      "tempId": "local-003",
      "entityType": "Visitor",
      "operationType": "Create",
      "reason": "MaxRetriesExceeded",
      "lastErrorCode": "NETWORK_ERROR",
      "lastErrorMessage": "Connection timed out after 5 attempts",
      "totalRetries": 5,
      "status": "Pending",
      "createdAt": "2024-01-15T18:00:00Z"
    }
  ],
  "totalCount": 1,
  "statistics": {
    "totalCount": 10,
    "pendingReviewCount": 5,
    "requeuedCount": 3,
    "discardedCount": 2,
    "byReason": {
      "MaxRetriesExceeded": 8,
      "NonRetryableError": 2
    },
    "byEntityType": {
      "Visitor": 6,
      "Delivery": 4
    }
  }
}
```

#### Requeue Dead-Letter Items

**POST /api/Sync/dead-letter/requeue**

Move dead-letter items back to retry queue for another attempt.

**Request:**
```json
{
  "deadLetterIds": ["guid1", "guid2"],
  "resetRetryCount": true,
  "newMaxRetries": 3,
  "processImmediately": false
}
```

**Response:**
```json
{
  "totalRequested": 2,
  "requeuedCount": 2,
  "failedCount": 0,
  "results": [
    {
      "deadLetterId": "guid1",
      "newRetryId": "new-retry-guid",
      "status": "Requeued"
    }
  ],
  "processedAt": "2024-01-15T19:00:00Z"
}
```

#### Discard Dead-Letter Items

**POST /api/Sync/dead-letter/discard**

Permanently discard dead-letter items (mark as reviewed and dismissed).

**Request:**
```json
{
  "deadLetterIds": ["guid1", "guid2"],
  "reason": "Obsolete data - visitor already checked in manually"
}
```

**Response:**
```json
{
  "totalRequested": 2,
  "discardedCount": 2,
  "failedCount": 0,
  "processedAt": "2024-01-15T19:00:00Z"
}
```

#### Get Error Statistics

**GET /api/Sync/errors/statistics**

Get aggregated error statistics for sync operations.

**Query Parameters:**
- `societyId` (optional)
- `startDate` (optional, default: 30 days ago)
- `endDate` (optional, default: now)
- `entityType` (optional)
- `errorCode` (optional)
- `includeHourly` (optional): Include hourly breakdown

**Response:**
```json
{
  "startDate": "2024-01-01T00:00:00Z",
  "endDate": "2024-01-15T23:59:59Z",
  "societyId": null,
  "totalErrors": 150,
  "totalRetried": 150,
  "totalSucceeded": 142,
  "totalDeadLettered": 8,
  "successRate": 94.7,
  "avgRetriesBeforeSuccess": 1.8,
  "byErrorCode": {
    "NETWORK_ERROR": {
      "errorCode": "NETWORK_ERROR",
      "totalCount": 100,
      "succeededCount": 95,
      "deadLetteredCount": 5,
      "successRate": 95.0,
      "avgRetries": 1.5,
      "isRetryable": true
    },
    "TIMEOUT": {
      "errorCode": "TIMEOUT",
      "totalCount": 50,
      "succeededCount": 47,
      "deadLetteredCount": 3,
      "successRate": 94.0,
      "avgRetries": 2.1,
      "isRetryable": true
    }
  },
  "byEntityType": {
    "Visitor": 80,
    "Delivery": 50,
    "Complaint": 20
  },
  "dailyTrend": [
    {
      "date": "2024-01-15T00:00:00Z",
      "totalErrors": 10,
      "retried": 10,
      "succeeded": 9,
      "deadLettered": 1
    }
  ]
}
```

#### Get Sync Health

**GET /api/Sync/errors/health**

Get health status of sync service including retry and dead-letter queues.

**Response:**
```json
{
  "isHealthy": true,
  "checkedAt": "2024-01-15T20:00:00Z",
  "retryQueue": {
    "isHealthy": true,
    "pendingCount": 5,
    "stuckCount": 0,
    "oldestPending": "2024-01-15T19:30:00Z",
    "avgProcessingTimeMs": 250,
    "successRateLast24h": 95.5
  },
  "deadLetterQueue": {
    "isHealthy": true,
    "totalCount": 10,
    "unreviewedCount": 5,
    "oldestUnreviewed": "2024-01-14T10:00:00Z"
  },
  "serviceBus": null,
  "warnings": [],
  "errors": []
}
```

#### Check Retryable Error

**GET /api/Sync/errors/retryable/{errorCode}**

Check if an error code is configured as retryable.

**Response:**
```json
{
  "errorCode": "NETWORK_ERROR",
  "isRetryable": true,
  "message": "This error type will be automatically retried"
}
```

### Service Bus Integration (Optional)

To enable Azure Service Bus for dead-letter message forwarding:

1. Add the `Azure.Messaging.ServiceBus` NuGet package
2. Implement `IServiceBusDeadLetterSender` interface
3. Configure in `appsettings.json`:
```json
{
  "SyncRetrySettings": {
    "EnableServiceBusDeadLetter": true,
    "ServiceBusConnectionString": "Endpoint=sb://...",
    "DeadLetterQueueName": "sync-dead-letter"
  }
}
```

### Background Services

Two background services handle retry processing:

1. **SyncRetryProcessingService**: Processes pending retry items on a configurable interval
2. **SyncRetryCleanupService**: Cleans up old succeeded/discarded records

### Error Handling Flow

```
┌─────────────────────────────────────────────────────────────┐
│                     SYNC OPERATION                          │
└─────────────────────────────────────────────────────────────┘
                               │
                          ❌ Failed
                               │
                               ▼
┌─────────────────────────────────────────────────────────────┐
│                  IS RETRYABLE ERROR?                        │
├─────────────────────────────────────────────────────────────┤
│  Check against RetryableErrorCodes/NonRetryableErrorCodes   │
└─────────────────────────────────────────────────────────────┘
                    │                          │
                    │ Yes                      │ No
                    ▼                          ▼
┌──────────────────────────────┐   ┌──────────────────────────┐
│      ADD TO RETRY QUEUE      │   │   DEAD-LETTER DIRECTLY   │
├──────────────────────────────┤   │  (NonRetryableError)     │
│ - Calculate next retry time   │   └──────────────────────────┘
│ - Use exponential backoff     │
│ - Add jitter to prevent      │
│   thundering herd            │
└──────────────────────────────┘
                    │
                    ▼
┌─────────────────────────────────────────────────────────────┐
│              BACKGROUND RETRY PROCESSING                     │
├─────────────────────────────────────────────────────────────┤
│  Every 60 seconds (configurable):                            │
│  - Query pending items where NextRetryAt <= now              │
│  - Process in batches (default: 50)                          │
│  - Update statistics                                         │
└─────────────────────────────────────────────────────────────┘
                    │
            ┌───────┴───────┐
            │               │
        ✅ Success      ❌ Failed
            │               │
            ▼               ▼
┌───────────────────┐  ┌──────────────────────────────────────┐
│ MARK SUCCEEDED    │  │     MAX RETRIES EXCEEDED?            │
│ - Record server ID│  ├──────────────────────────────────────┤
│ - Update stats    │  │ Yes → Move to Dead-Letter Queue      │
└───────────────────┘  │ No  → Schedule next retry            │
                       └──────────────────────────────────────┘
```

### Best Practices

1. **Monitor dead-letter queue** regularly for patterns indicating systemic issues
2. **Configure appropriate retry counts** based on operation criticality
3. **Use error statistics** to identify and fix recurring problems
4. **Set up alerts** for high dead-letter counts or stuck items
5. **Review and process** dead-letter items promptly
6. **Tune backoff settings** based on typical failure recovery times
