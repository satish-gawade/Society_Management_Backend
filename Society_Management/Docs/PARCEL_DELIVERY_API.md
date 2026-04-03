# Parcel & Delivery Management (PDM) API Documentation

## Overview

The Parcel & Delivery Management module provides comprehensive tracking of courier deliveries at residential society gates. Security guards log incoming parcels, track package movement, and manage handover to residents. Residents can pre-approve expected deliveries for faster processing.

## Features

### 1. Delivery Logging
- Security logs courier arrival with package details
- Capture package and courier photos
- Track entry and exit timestamps
- Generate unique tracking numbers
- COD (Cash on Delivery) tracking

### 2. Package Storage
- Store packages at security for later pickup
- Track storage location
- OTP verification for collection
- Collection proof capture

### 3. Pre-Approvals
- Residents pre-approve expected deliveries
- Auto-accept option for faster processing
- AWB number matching
- Time window specifications

### 4. Resident Notifications
- **Immediate push notifications** when parcel arrives
- SMS notifications with tracking details
- WhatsApp notifications (configurable)
- Accept/Reject delivery remotely
- Collection reminders
- Notification preferences per category
- Quiet hours support

### 5. Pickup Tracking
- **End-to-end delivery traceability**
- Status updates: Pending → AtGate → InTransit → Received/PickedUp/Delivered
- PUT /deliveries/{id}/status for status transitions
- Bulk status updates (up to 100 deliveries)
- Status validation with transition rules
- Complete timeline tracking with history
- Recipient information capture (name, mobile, relation)
- Proof photo upload for delivery confirmation
- Automatic notifications on status changes

### 6. Delivery History & Export
- **Comprehensive delivery history** with filtering and pagination
- Filter by unit, building, date range, status, courier, delivery type
- Search by tracking number, AWB, or description
- Export to CSV/XLSX formats
- Unit-level delivery history with analytics
- Delivery trends and analytics (daily/hourly distribution)
- Courier performance metrics
- COD tracking and summaries

### 7. Statistics & Reports
- Delivery counts by type, courier, status
- Peak delivery hours
- Top receiving units
- COD summary

## Database Schema

### Delivery
Main delivery record.

| Column | Type | Description |
|--------|------|-------------|
| DeliveryId | Guid | Primary key |
| SocietyId | Guid | Society reference |
| UnitId | Guid | Unit receiving delivery |
| TrackingNumber | string(50) | Unique tracking number (D20240115-0001) |
| CourierCompany | string(200) | Courier company name |
| CourierPersonName | string(150) | Delivery person name |
| CourierMobile | string(30) | Delivery person mobile |
| AwbNumber | string(100) | AWB/Consignment number |
| DeliveryType | string(50) | Parcel, Document, Food, Grocery, etc. |
| PackageDescription | string(500) | Package description |
| PackageCount | int | Number of packages |
| PackageSize | string(30) | Small, Medium, Large, ExtraLarge |
| IsCod | bool | Is Cash on Delivery |
| CodAmount | decimal? | COD amount |
| PackagePhotoUrl | string(1000) | Package photo URL |
| CourierPhotoUrl | string(1000) | Courier photo URL |
| VehicleType | string(30) | Courier vehicle type |
| VehicleNumber | string(30) | Vehicle registration |
| EntryTime | DateTime | Entry timestamp |
| ExitTime | DateTime? | Exit timestamp |
| Status | string(30) | AtGate, InTransit, Delivered, Returned, etc. |
| EntryGate | string(50) | Entry point |
| ExitGate | string(50) | Exit point |
| StoredAtSecurity | bool | Package stored at security |
| StorageLocation | string(100) | Storage location |
| CollectedBy | string(50) | Who collected (Resident, FamilyMember, etc.) |
| CollectorName | string(150) | Collector's name |
| CollectedAt | DateTime? | Collection timestamp |

### DeliveryPreApproval
Pre-approved expected deliveries.

| Column | Type | Description |
|--------|------|-------------|
| PreApprovalId | Guid | Primary key |
| UnitId | Guid | Unit reference |
| CourierCompany | string(200) | Expected courier |
| AwbNumber | string(100) | Expected AWB number |
| DeliveryType | string(50) | Delivery type |
| ExpectedDate | DateTime | Expected delivery date |
| ExpectedTimeFrom | TimeSpan? | Time window start |
| ExpectedTimeTo | TimeSpan? | Time window end |
| AutoAccept | bool | Auto-accept at gate |
| AllowSecurityCollection | bool | Allow security to store |
| Status | string(20) | Active, Used, Expired, Cancelled |

### DeliveryStatusHistory
Delivery status change history.

| Column | Type | Description |
|--------|------|-------------|
| HistoryId | Guid | Primary key |
| DeliveryId | Guid | Delivery reference |
| FromStatus | string(30) | Previous status |
| ToStatus | string(30) | New status |
| Reason | string(500) | Change reason |
| ChangedBy | Guid | User who changed |
| ChangedAt | DateTime | Change timestamp |

## API Endpoints

### Delivery Entry/Exit

#### POST /api/deliveries
Log a delivery at the gate.

**Request Body:**
```json
{
  "unitId": "guid",
  "courierCompany": "Amazon",
  "courierPersonName": "John Doe",
  "courierMobile": "9876543210",
  "awbNumber": "AWB123456789",
  "deliveryType": "Parcel",
  "packageDescription": "Electronics - Laptop",
  "packageCount": 1,
  "packageSize": "Large",
  "isCod": false,
  "codAmount": null,
  "packagePhotoBase64": "base64-image-data",
  "courierPhotoBase64": "base64-image-data",
  "vehicleType": "Bike",
  "vehicleNumber": "MH12AB1234",
  "entryGate": "Main Gate",
  "senderName": "Amazon Seller",
  "notifyResident": true,
  "preApprovalId": null
}
```

**Response:**
```json
{
  "success": true,
  "message": "Delivery logged successfully",
  "deliveryId": "guid",
  "trackingNumber": "D20240115-0001",
  "status": "AtGate",
  "entryTime": "2024-01-15T10:30:00Z",
  "unitNumber": "A-101",
  "buildingName": "Tower A",
  "residentName": "Amit Kumar",
  "residentNotified": true,
  "isPreApproved": false,
  "autoAccepted": false
}
```

#### PUT /api/deliveries/{id}/exit
Log delivery exit.

**Request Body:**
```json
{
  "exitGate": "Main Gate",
  "exitTime": null,
  "finalStatus": "Delivered",
  "securityRemarks": "Delivered to resident",
  "reason": null
}
```

**Response:**
```json
{
  "success": true,
  "message": "Delivery exit logged successfully",
  "deliveryId": "guid",
  "trackingNumber": "D20240115-0001",
  "courierCompany": "Amazon",
  "unitNumber": "A-101",
  "entryTime": "2024-01-15T10:30:00Z",
  "exitTime": "2024-01-15T10:45:00Z",
  "duration": "15m",
  "durationMinutes": 15,
  "status": "Delivered",
  "entryGate": "Main Gate",
  "exitGate": "Main Gate",
  "wasDelivered": true,
  "collectedBy": "Resident"
}
```

#### GET /api/deliveries/{id}
Get delivery details.

#### GET /api/deliveries
Search deliveries with filters.

**Query Parameters:**
- `trackingNumber` (string)
- `awbNumber` (string)
- `courierCompany` (string)
- `deliveryType` (string)
- `status` (string)
- `fromDate`, `toDate` (DateTime)
- `storedAtSecurity` (bool)
- `isCod` (bool)
- `searchText` (string)
- `page`, `pageSize` (int)
- `sortBy`, `sortDescending` (string, bool)

### Collection

#### PUT /api/deliveries/{id}/collect
Mark delivery as collected.

**Request Body:**
```json
{
  "collectedBy": "Resident",
  "collectorName": "Amit Kumar",
  "collectorRelation": "Owner",
  "collectorMobile": "9876543210",
  "collectionProofBase64": "base64-signature-image",
  "otp": "123456",
  "notes": "Collected in good condition"
}
```

#### PUT /api/deliveries/{id}/store
Store delivery at security.

**Request Body:**
```json
{
  "storageLocation": "Shelf A-1",
  "notes": "Large package - fragile",
  "sendCollectionOtp": true
}
```

### Pickup Tracking

#### PUT /api/deliveries/{id}/status
Update delivery status for end-to-end traceability.

**Request Body:**
```json
{
  "status": "PickedUp",
  "reason": "Resident collected from security",
  "notes": "Verified ID before handover",
  "location": "Security Office",
  "recipientName": "Amit Kumar",
  "recipientMobile": "9876543210",
  "recipientRelation": "Owner",
  "proofPhotoBase64": "base64-image-data",
  "otp": "123456",
  "notifyResident": true
}
```

**Response:**
```json
{
  "success": true,
  "message": "Status updated to PickedUp",
  "deliveryId": "guid",
  "trackingNumber": "D20240115-0001",
  "previousStatus": "StoredAtSecurity",
  "currentStatus": "PickedUp",
  "statusChangedAt": "2024-01-15T14:30:00Z",
  "unitNumber": "A-101",
  "courierCompany": "Amazon",
  "notificationSent": true,
  "warnings": []
}
```

#### PUT /api/deliveries/status/bulk
Bulk update delivery status.

**Request Body:**
```json
{
  "deliveryIds": ["guid1", "guid2", "guid3"],
  "status": "PickedUp",
  "reason": "Bulk collection by residents",
  "notifyResidents": true
}
```

**Response:**
```json
{
  "success": true,
  "message": "Updated 3/3 deliveries",
  "totalRequested": 3,
  "successCount": 3,
  "failedCount": 0,
  "results": [
    {
      "deliveryId": "guid1",
      "trackingNumber": "D20240115-0001",
      "success": true,
      "previousStatus": "StoredAtSecurity",
      "newStatus": "PickedUp"
    }
  ]
}
```

#### GET /api/deliveries/{id}/tracking
Get detailed tracking information with timeline.

**Response:**
```json
{
  "deliveryId": "guid",
  "trackingNumber": "D20240115-0001",
  "courierCompany": "Amazon",
  "awbNumber": "AWB123456789",
  "deliveryType": "Parcel",
  "unitNumber": "A-101",
  "buildingName": "Tower A",
  "currentStatus": "PickedUp",
  "statusDescription": "Package picked up from security",
  "entryTime": "2024-01-15T10:30:00Z",
  "exitTime": null,
  "collectedAt": "2024-01-15T14:30:00Z",
  "collectedBy": "Owner",
  "collectorName": "Amit Kumar",
  "storedAtSecurity": false,
  "storageLocation": null,
  "packageCount": 1,
  "isCod": false,
  "codAmount": null,
  "packagePhotoUrl": "https://storage.blob.core.windows.net/...",
  "timeline": [
    {
      "status": "AtGate",
      "description": "Package arrived at society gate",
      "timestamp": "2024-01-15T10:30:00Z",
      "performedBy": "Security Guard 1",
      "notes": "Courier: Amazon"
    },
    {
      "status": "StoredAtSecurity",
      "description": "Package stored at security office",
      "timestamp": "2024-01-15T10:35:00Z",
      "performedBy": "Security Guard 1",
      "notes": "Stored at Shelf A-1"
    },
    {
      "status": "PickedUp",
      "description": "Package picked up from security",
      "timestamp": "2024-01-15T14:30:00Z",
      "performedBy": "Security Guard 2",
      "notes": "Collected by owner Amit Kumar"
    }
  ]
}
```

#### GET /api/deliveries/track/{trackingNumber}
Track delivery by tracking number.

### Pre-approvals

#### POST /api/deliveries/units/{unitId}/pre-approvals
Create delivery pre-approval.

**Request Body:**
```json
{
  "courierCompany": "Amazon",
  "awbNumber": "AWB123456789",
  "deliveryType": "Parcel",
  "description": "Laptop - Dell XPS",
  "expectedDate": "2024-01-20",
  "expectedTimeFrom": "09:00",
  "expectedTimeTo": "18:00",
  "senderName": "Amazon Seller",
  "instructions": "Accept and store at security if not home",
  "autoAccept": true,
  "allowSecurityCollection": true
}
```

#### GET /api/deliveries/units/{unitId}/pre-approvals
Get pre-approvals for a unit.

#### DELETE /api/deliveries/pre-approvals/{preApprovalId}
Cancel a pre-approval.

### Notifications

#### POST /api/deliveries/{id}/notify
Send notification to resident.

**Request Body:**
```json
{
  "sendSms": true,
  "sendPush": true,
  "sendWhatsApp": false,
  "customMessage": "Your Amazon package has arrived at the gate"
}
```

#### PUT /api/deliveries/{id}/respond
Resident response to delivery notification.

**Request Body:**
```json
{
  "response": "Accepted",
  "instructions": "Please deliver to flat door",
  "rejectionReason": null,
  "allowSecurityCollection": true
}
```

### Statistics & Dashboard

#### GET /api/deliveries/statistics
Get delivery statistics.

**Query Parameters:**
- `fromDate` (DateTime)
- `toDate` (DateTime)

**Response:**
```json
{
  "societyId": "guid",
  "fromDate": "2024-01-01",
  "toDate": "2024-01-15",
  "totalDeliveries": 450,
  "todayDeliveries": 35,
  "pendingAtGate": 5,
  "storedAtSecurity": 12,
  "delivered": 400,
  "returned": 15,
  "rejected": 5,
  "byDeliveryType": {
    "Parcel": 280,
    "Food": 100,
    "Grocery": 50,
    "Document": 20
  },
  "byCourier": {
    "Amazon": 120,
    "Flipkart": 80,
    "Swiggy": 60,
    "Zomato": 40
  },
  "byStatus": {
    "Delivered": 400,
    "Returned": 15,
    "Rejected": 5
  },
  "codDeliveries": 25,
  "totalCodAmount": 45000.00,
  "averageDeliveryTimeMinutes": 12.5,
  "hourlyDistribution": [
    { "hour": 9, "timeRange": "09:00-09:59", "count": 45 },
    { "hour": 10, "timeRange": "10:00-10:59", "count": 60 }
  ],
  "topUnits": [
    { "unitId": "guid", "unitNumber": "A-101", "buildingName": "Tower A", "deliveryCount": 25 }
  ]
}
```

#### GET /api/deliveries/pending
Get deliveries pending at gate.

#### GET /api/deliveries/stored
Get deliveries stored at security.

#### GET /api/deliveries/{id}/history
Get delivery status history.

### Delivery History APIs

#### GET /api/deliveries/history
Get delivery history with filtering and pagination.

**Query Parameters:**

| Parameter | Type | Description |
|-----------|------|-------------|
| unitId | Guid | Filter by specific unit |
| buildingId | Guid | Filter by building |
| fromDate | DateTime | Start date (inclusive) |
| toDate | DateTime | End date (inclusive) |
| status | string | Filter by status |
| deliveryType | string | Filter by type |
| courierCompany | string | Filter by courier |
| searchTerm | string | Search tracking number, AWB, description |
| isCod | bool | Filter COD deliveries only |
| storedAtSecurity | bool | Filter stored deliveries only |
| sortBy | string | Sort field (EntryTime, ExitTime, CourierCompany, Status, UnitNumber) |
| sortDirection | string | asc or desc |
| page | int | Page number (default: 1) |
| pageSize | int | Items per page (max: 100, default: 20) |

**Response:**
```json
{
  "deliveries": [
    {
      "deliveryId": "guid",
      "trackingNumber": "D20240115-0001",
      "courierCompany": "Amazon",
      "awbNumber": "AMZ123456789",
      "deliveryType": "Parcel",
      "packageDescription": "Electronics - Laptop",
      "packageCount": 1,
      "status": "Delivered",
      "statusDescription": "Successfully delivered",
      "unitId": "guid",
      "unitNumber": "A-101",
      "buildingName": "Tower A",
      "residentName": "John Doe",
      "entryTime": "2024-01-15T10:30:00Z",
      "exitTime": "2024-01-15T10:45:00Z",
      "deliveryDurationMinutes": 15,
      "durationFormatted": "15m",
      "isCod": false,
      "storedAtSecurity": false,
      "collectedBy": "Resident",
      "collectorName": "John Doe",
      "securityGuardName": "Security Guard 1"
    }
  ],
  "totalCount": 150,
  "page": 1,
  "pageSize": 20,
  "totalPages": 8,
  "hasNextPage": true,
  "hasPreviousPage": false,
  "summary": {
    "totalDeliveries": 150,
    "delivered": 120,
    "returned": 15,
    "rejected": 5,
    "storedAtSecurity": 10,
    "codDeliveries": 25,
    "totalCodAmount": 45000.00,
    "averageDeliveryTimeMinutes": 18.5,
    "byStatus": { "Delivered": 120, "Returned": 15 },
    "byCourier": { "Amazon": 50, "Flipkart": 30 },
    "byDeliveryType": { "Parcel": 100, "Food": 30 }
  }
}
```

#### GET /api/deliveries/units/{unitId}/history
Get delivery history for a specific unit.

**Query Parameters:**
- `recentCount`: Number of recent deliveries to include (default: 10)

**Response:**
```json
{
  "unitId": "guid",
  "unitNumber": "A-101",
  "buildingName": "Tower A",
  "wingName": "Wing A",
  "residentName": "John Doe",
  "totalDeliveries": 85,
  "deliveredCount": 75,
  "returnedCount": 5,
  "rejectedCount": 2,
  "codCount": 15,
  "totalCodAmount": 25000.00,
  "averageDeliveryTimeMinutes": 16.5,
  "lastDeliveryDate": "2024-01-15T10:30:00Z",
  "mostFrequentCourier": "Amazon",
  "mostFrequentDeliveryType": "Parcel",
  "recentDeliveries": [...]
}
```

#### GET /api/deliveries/trends
Get delivery trends and analytics.

**Query Parameters:**
- `fromDate`: Start date (default: 30 days ago)
- `toDate`: End date (default: today)

**Response:**
```json
{
  "societyId": "guid",
  "fromDate": "2024-01-01",
  "toDate": "2024-01-31",
  "dailyTrends": [
    {
      "date": "2024-01-15",
      "dayOfWeek": "Monday",
      "totalDeliveries": 25,
      "delivered": 22,
      "returned": 2,
      "rejected": 1,
      "codDeliveries": 5,
      "codAmount": 5000.00
    }
  ],
  "hourlyTrends": [
    {
      "hour": 10,
      "timeRange": "10:00 - 11:00",
      "totalDeliveries": 45,
      "percentage": 15.5
    }
  ],
  "courierTrends": [
    {
      "courierCompany": "Amazon",
      "totalDeliveries": 150,
      "delivered": 140,
      "returned": 8,
      "successRate": 93.3,
      "averageDeliveryTimeMinutes": 15.5
    }
  ],
  "typeTrends": [
    {
      "deliveryType": "Parcel",
      "totalDeliveries": 200,
      "percentage": 65.5,
      "averageDeliveryTimeMinutes": 18.0
    }
  ],
  "averageDeliveriesPerDay": 10.5,
  "peakHour": 11,
  "peakDay": "Saturday",
  "successRate": 92.5,
  "codPercentage": 18.5
}
```

#### POST /api/deliveries/history/export
Export delivery history.

**Request:**
```json
{
  "format": "csv",
  "filter": {
    "fromDate": "2024-01-01",
    "toDate": "2024-01-31",
    "status": "Delivered"
  },
  "includeSummary": true,
  "columns": [
    "TrackingNumber",
    "CourierCompany",
    "UnitNumber",
    "EntryTime",
    "Status"
  ]
}
```

**Response:**
```json
{
  "success": true,
  "fileUrl": "https://storage.blob.core.windows.net/delivery-exports/delivery_history_20240115_143022.csv",
  "fileName": "delivery_history_20240115_143022.csv",
  "contentType": "text/csv",
  "fileSizeBytes": 25600,
  "recordCount": 150,
  "generatedAt": "2024-01-15T14:30:22Z",
  "expiresAt": "2024-01-16T14:30:22Z"
}
```

**Supported Export Formats:**
| Format | Content Type | Description |
|--------|--------------|-------------|
| csv | text/csv | Comma-separated values |
| xlsx | application/vnd.openxmlformats-officedocument.spreadsheetml.sheet | Excel spreadsheet |

**Available Export Columns:**
- TrackingNumber, CourierCompany, CourierPersonName, AwbNumber
- DeliveryType, PackageDescription, PackageCount, PackageSize
- Status, StatusDescription, UnitNumber, BuildingName, WingName
- ResidentName, ResidentMobile, EntryTime, ExitTime
- DurationFormatted, IsCod, CodAmount, StoredAtSecurity
- CollectedBy, CollectorName, CollectedAt, SecurityRemarks

### Reference Data

#### GET /api/deliveries/types
Get delivery types.

**Response:**
```json
{
  "deliveryTypes": [
    { "code": "Parcel", "name": "Parcel/Package", "description": "General packages" },
    { "code": "Document", "name": "Document", "description": "Documents and letters" },
    { "code": "Food", "name": "Food Delivery", "description": "Food orders" },
    { "code": "Grocery", "name": "Grocery", "description": "Grocery deliveries" },
    { "code": "Medicine", "name": "Medicine", "description": "Pharmacy deliveries" }
  ]
}
```

#### GET /api/deliveries/couriers
Get common courier companies.

#### GET /api/deliveries/statuses
Get delivery statuses.

#### GET /api/deliveries/package-sizes
Get package sizes.

#### GET /api/deliveries/collector-types
Get collector types.

## Delivery Status Flow

```
[Courier Arrives at Gate]
          ↓
[Security Logs Delivery]
   POST /api/deliveries
          ↓
    Status: AtGate
          ↓
   [Pre-Approved?]
    ↓         ↓
   Yes        No
    ↓         ↓
[Auto-Accept] [Notify Resident]
    ↓         ↓
    ↓    [Resident Response]
    ↓     ↓           ↓
    ↓  Accepted    Rejected
    ↓     ↓           ↓
    ↓     ↓      Status: Rejected
    ↓     ↓        (Return package)
    ↓     ↓
    └─────┘
          ↓
   Status: InTransit
          ↓
   [Delivery Outcome]
    ↓         ↓         ↓
Delivered  Stored   Returned
    ↓         ↓         ↓
[Collected] [At      [Courier
 by        Security]  leaves]
 Resident]     ↓         ↓
    ↓    [Later      Status:
    ↓    Collection] Returned
    ↓         ↓
    └─────────┘
          ↓
   Status: Delivered
          ↓
   [Log Exit]
   PUT /api/deliveries/{id}/exit
```

## Delivery Types

| Code | Name | Description |
|------|------|-------------|
| Parcel | Parcel/Package | General packages and boxes |
| Document | Document | Documents, letters, envelopes |
| Food | Food Delivery | Food orders (Swiggy, Zomato, etc.) |
| Grocery | Grocery | Grocery deliveries (BigBasket, Blinkit) |
| Medicine | Medicine | Pharmacy/Medical deliveries |
| Flower | Flower | Flower and gift deliveries |
| Furniture | Furniture | Large furniture items |
| Electronics | Electronics | Electronics and appliances |
| Other | Other | Other delivery types |

## Delivery Statuses

| Code | Name | Description |
|------|------|-------------|
| Pending | Pending | Waiting for resident response |
| AtGate | At Gate | Courier at gate |
| InTransit | In Transit | Proceeding to flat |
| StoredAtSecurity | Stored | Package stored at security |
| Delivered | Delivered | Successfully delivered |
| Returned | Returned | Package returned to courier |
| Rejected | Rejected | Rejected by resident |

## Collector Types

| Code | Name |
|------|------|
| Resident | Resident/Owner |
| FamilyMember | Family Member |
| DomesticHelp | Domestic Help |
| Security | Security Guard |
| Other | Other |

## Package Sizes

| Code | Description |
|------|-------------|
| Small | Fits in hand (documents, small items) |
| Medium | Shoebox size |
| Large | Large box (TV, appliances) |
| ExtraLarge | Furniture, multiple boxes |

## Common Courier Companies

- **E-commerce**: Amazon, Flipkart, Myntra, Ajio
- **Food Delivery**: Swiggy, Zomato
- **Quick Commerce**: BigBasket, Blinkit, Zepto, Dunzo
- **Pharmacy**: PharmEasy, 1mg, Netmeds
- **Traditional Couriers**: BlueDart, DTDC, Delhivery, FedEx, DHL
- **India Post**: Speed Post, Registered Post

## Security Features

1. **Photo Capture**: Package and courier photos for verification
2. **OTP Verification**: Collection verification via OTP
3. **Signature Capture**: Digital signature/photo proof of collection
4. **Pre-approval Matching**: Auto-match deliveries with pre-approvals
5. **Status History**: Complete audit trail of delivery status changes
6. **COD Tracking**: Track Cash on Delivery amounts

## Resident Notification System

### Push Notification Flow

```
[Delivery Logged at Gate]
          ↓
[Notify Resident Option?]
    ↓           ↓
   Yes          No
    ↓           ↓
[Build Notification]  [Skip]
    ↓
[Check User Preferences]
    ↓
┌───────────────────────────┐
│   Notification Channels   │
├───────────────────────────┤
│ ✓ Push Notification       │ ← Immediate
│ ✓ SMS Message             │ ← Immediate
│ ○ WhatsApp (optional)     │
│ ○ Email (optional)        │
└───────────────────────────┘
    ↓
[Log Notification]
    ↓
[Resident Receives Alert]
    ↓
[Accept/Reject Delivery]
```

### Notification Content

**Push Notification:**
```json
{
  "title": "📦 Amazon Delivery",
  "body": "Amazon delivery has arrived at the gate for A-101. Package: Electronics - Laptop. Tracking: D20240115-0001",
  "image": "https://storage.blob.core.windows.net/delivery-photos/pkg-D20240115-0001.jpg",
  "data": {
    "deliveryId": "guid",
    "trackingNumber": "D20240115-0001",
    "courierCompany": "Amazon",
    "deliveryType": "Parcel",
    "unitNumber": "A-101",
    "isCod": "False",
    "status": "AtGate"
  },
  "click_action": "OPEN_DELIVERY_DETAILS",
  "channel_id": "delivery_notifications"
}
```

**SMS Message:**
```
Delivery Alert: Amazon delivery (Parcel) has arrived for A-101. 
Tracking: D20240115-0001. COD: ₹2,500
```

### Notification API Endpoints

#### POST /api/notifications/devices
Register device for push notifications.

**Request:**
```json
{
  "deviceToken": "fcm-device-token-string",
  "platform": "Android",
  "deviceName": "Samsung Galaxy S21",
  "appVersion": "1.0.0"
}
```

#### GET /api/notifications/preferences
Get notification preferences.

**Response:**
```json
[
  {
    "category": "Delivery",
    "enableSms": true,
    "enablePush": true,
    "enableWhatsApp": false,
    "enableEmail": false,
    "quietHoursStart": "22:00",
    "quietHoursEnd": "07:00"
  }
]
```

#### PUT /api/notifications/preferences
Update notification preferences.

**Request:**
```json
{
  "category": "Delivery",
  "enableSms": true,
  "enablePush": true,
  "enableWhatsApp": false,
  "enableEmail": false,
  "quietHoursStart": "22:00",
  "quietHoursEnd": "07:00"
}
```

#### GET /api/notifications/history
Get notification history.

**Query Parameters:**
- `page`: Page number
- `pageSize`: Items per page (max: 100)
- `unreadOnly`: Filter unread only
- `category`: Filter by notification type

#### PUT /api/notifications/history/{id}/read
Mark notification as read.

#### GET /api/notifications/history/unread-count
Get unread notification count.

### Notification Categories

| Category | Description |
|----------|-------------|
| Delivery | Parcel & Delivery notifications |
| Visitor | Visitor arrival and approval requests |
| Billing | Bills, payments, and reminders |
| Announcement | Society announcements |
| Complaint | Complaint status updates |
| Security | Security and emergency alerts |
| Amenity | Booking confirmations |
| General | General notifications |

### Database Schema

#### UserDeviceToken
| Column | Type | Description |
|--------|------|-------------|
| DeviceTokenId | Guid | Primary key |
| UserId | Guid | User reference |
| DeviceToken | string(500) | FCM/APNS token |
| Platform | string(20) | Android, iOS, Web |
| DeviceName | string(100) | Device model |
| IsActive | bool | Token active |

#### NotificationLog
| Column | Type | Description |
|--------|------|-------------|
| NotificationId | Guid | Primary key |
| UserId | Guid | Target user |
| NotificationType | string(50) | DeliveryArrived, etc. |
| Title | string(200) | Notification title |
| Body | string(1000) | Notification body |
| DeepLink | string(500) | Navigation link |
| SmsSent | bool | SMS sent |
| PushSent | bool | Push sent |
| IsRead | bool | Read by user |

#### UserNotificationPreference
| Column | Type | Description |
|--------|------|-------------|
| PreferenceId | Guid | Primary key |
| UserId | Guid | User reference |
| Category | string(50) | Notification category |
| EnableSms | bool | SMS enabled |
| EnablePush | bool | Push enabled |
| QuietHoursStart | TimeSpan? | DND start |
| QuietHoursEnd | TimeSpan? | DND end |

## Best Practices

1. **Always capture package photo** for high-value items
2. **Verify AWB number** when available
3. **Notify resident immediately** for time-sensitive deliveries
4. **Store perishables** with special instructions
5. **Log COD amounts** accurately
6. **Update status promptly** as delivery progresses

## Error Codes

| Code | Message |
|------|---------|
| 400 | Invalid request / Validation failed |
| 401 | Unauthorized |
| 403 | Not authorized for this operation |
| 404 | Delivery/Unit not found |

## Integration Notes

1. **Security App**: Guards use app for logging deliveries
2. **Resident App**: Residents manage pre-approvals and respond to notifications
3. **Push Notifications**: Firebase Cloud Messaging (FCM) for Android/iOS
4. **SMS Gateway**: Twilio/AWS SNS for SMS delivery
5. **Dashboard**: Real-time view of pending deliveries
6. **Reports**: Daily/weekly delivery summary for management
