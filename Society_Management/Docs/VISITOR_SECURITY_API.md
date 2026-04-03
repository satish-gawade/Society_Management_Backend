# Visitor & Security Management (VSM) API Documentation

## Overview

The Visitor & Security Management module provides comprehensive gate access logging and visitor management for residential societies. Security guards can check visitors in/out, while residents can pre-approve guests and manage frequent visitors like domestic help.

## Features

### 1. Visitor Entry/Exit
- Check-in visitors with full details (name, photo, mobile, vehicle, purpose)
- Generate unique pass numbers for tracking
- Automatic blacklist checking
- Check-out with duration tracking

### 2. Pre-Approvals
- Residents pre-approve expected visitors
- Auto-approve option (no call to resident)
- Time window specification
- Automatic matching at gate

### 3. Frequent Visitors
- Register domestic help, drivers, service providers
- Working days and time specifications
- Background verification tracking
- Visit history and statistics

### 4. Blacklist Management
- Blacklist by mobile, vehicle, or ID
- Society-wide or unit-specific blacklists
- Automatic blocking at entry

### 5. Statistics & Reports
- Real-time visitor counts
- Gate activity monitoring
- Hourly distribution charts
- Top visited units

## Database Schema

### Visitor
Main visitor entry record.

| Column | Type | Description |
|--------|------|-------------|
| VisitorId | Guid | Primary key |
| SocietyId | Guid | Society reference |
| UnitId | Guid | Unit being visited |
| PassNumber | string(50) | Unique pass number (V20240115-0001) |
| Name | string(150) | Visitor name |
| Mobile | string(30) | Mobile number |
| Email | string(200) | Email (optional) |
| PhotoUrl | string(1000) | Captured photo URL |
| IdProofType | string(30) | Aadhaar, PAN, Passport, etc. |
| IdProofNumber | string(50) | Masked ID number |
| Purpose | string(50) | Delivery, Guest, Service, Vendor, Meeting, Other |
| PurposeDetails | string(500) | Detailed description |
| CompanyName | string(200) | Company/Organization |
| NumberOfVisitors | int | Group size |
| VehicleType | string(30) | Car, Bike, Scooter, etc. |
| VehicleNumber | string(30) | Registration number |
| ParkingSlot | string(30) | Assigned parking |
| EntryTime | DateTime | Check-in timestamp |
| ExitTime | DateTime? | Check-out timestamp |
| Status | string(30) | CheckedIn, CheckedOut, Denied, Cancelled |
| EntryGate | string(50) | Entry point |
| ExitGate | string(50) | Exit point |
| CheckedInBy | Guid? | Security guard |
| CheckedOutBy | Guid? | Security guard |
| ResidentApproved | bool? | Approval status |
| IsPreApproved | bool | Pre-approval flag |
| IsFrequentVisitor | bool | Frequent visitor flag |
| IsBlacklisted | bool | Blacklist flag |

### VisitorPreApproval
Pre-approved/expected visitors with QR code support.

| Column | Type | Description |
|--------|------|-------------|
| PreApprovalId | Guid | Primary key |
| UnitId | Guid | Unit reference |
| VisitorName | string(150) | Expected visitor name |
| VisitorMobile | string(30) | Expected mobile |
| Purpose | string(50) | Visit purpose |
| ExpectedDate | DateTime | Expected date |
| ExpectedTimeFrom | TimeSpan? | Time window start |
| ExpectedTimeTo | TimeSpan? | Time window end |
| ExpectedCount | int | Number of visitors |
| AutoApprove | bool | Skip resident call |
| Status | string(20) | Active, Used, Expired, Cancelled |
| AccessToken | string(100) | Unique token for QR code |
| ShortCode | string(10) | 6-digit code for manual entry |
| QrCodeUrl | string(1000) | Stored QR code image URL |
| TokenExpiresAt | DateTime | Token expiry timestamp |
| MaxUsageCount | int | Max times token can be used (0=unlimited) |
| CurrentUsageCount | int | Current usage count |
| AllowMultipleEntries | bool | Allow multiple entries same day |
| VisitorNotified | bool | Whether visitor was sent notification |
| VisitorNotifiedAt | DateTime? | Notification timestamp |
| LastScannedAt | DateTime? | Last QR scan timestamp |
| LastScannedBy | Guid? | Security guard who scanned |

### FrequentVisitor
Registered regular visitors.

| Column | Type | Description |
|--------|------|-------------|
| FrequentVisitorId | Guid | Primary key |
| UnitId | Guid | Unit reference |
| Name | string(150) | Visitor name |
| Mobile | string(30) | Mobile number |
| Category | string(50) | DomesticHelp, Driver, Cook, etc. |
| WorkingDays | string(50) | Mon,Tue,Wed,Thu,Fri |
| ExpectedArrivalTime | TimeSpan? | Expected arrival |
| ExpectedDepartureTime | TimeSpan? | Expected departure |
| Status | string(20) | Active, Suspended, Terminated |
| ValidFrom | DateTime | Registration start |
| ValidUntil | DateTime? | Registration end |
| BackgroundVerified | bool | Verification status |
| TotalVisits | int | Visit count |

### VisitorBlacklist
Blocked visitors.

| Column | Type | Description |
|--------|------|-------------|
| BlacklistId | Guid | Primary key |
| SocietyId | Guid | Society reference |
| Mobile | string(30) | Blacklisted mobile |
| Name | string(150) | Blacklisted name |
| VehicleNumber | string(30) | Blacklisted vehicle |
| IdProofNumber | string(50) | Blacklisted ID |
| Reason | string(500) | Blacklist reason |
| IsSocietyWide | bool | Society-wide vs unit-specific |
| Status | string(20) | Active, Removed |

## API Endpoints

### Visitor Entry/Exit

#### POST /api/visitors/entry
Check-in a visitor at the gate.

**Request Body:**
```json
{
  "unitId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "name": "John Doe",
  "mobile": "9876543210",
  "email": "john@example.com",
  "photoBase64": "base64-encoded-image",
  "idProofType": "Aadhaar",
  "idProofNumber": "1234",
  "purpose": "Guest",
  "purposeDetails": "Family visit",
  "companyName": null,
  "numberOfVisitors": 2,
  "additionalVisitorNames": "Jane Doe",
  "vehicleType": "Car",
  "vehicleNumber": "MH12AB1234",
  "carryingItems": false,
  "itemsDescription": null,
  "entryGate": "Main Gate",
  "notes": "Regular visitor",
  "preApprovalId": null,
  "frequentVisitorId": null,
  "bodyTemperature": 98.6,
  "healthDeclarationDone": true
}
```

**Response:**
```json
{
  "success": true,
  "message": "Visitor checked in successfully",
  "visitorId": "guid",
  "passNumber": "V20240115-0001",
  "visitorName": "John Doe",
  "unitNumber": "A-101",
  "residentName": "Resident Name",
  "entryTime": "2024-01-15T10:30:00Z",
  "entryGate": "Main Gate",
  "requiresApproval": true,
  "isBlacklisted": false,
  "blacklistReason": null,
  "isPreApproved": false,
  "isFrequentVisitor": false,
  "parkingSlot": null,
  "securityRemarks": null
}
```

#### PUT /api/visitors/{id}/exit
Check-out a visitor with timestamp.

**Request Body:**
```json
{
  "exitGate": "Main Gate",
  "exitTime": null,
  "itemsReturned": true,
  "itemsReturnedDescription": null,
  "parkingSlotFreed": "P-15",
  "securityRemarks": "Visitor left peacefully",
  "forceExit": false
}
```

**Response:**
```json
{
  "success": true,
  "message": "Visitor checked out successfully",
  "visitorId": "guid",
  "passNumber": "V20240115-0001",
  "visitorName": "John Doe",
  "unitNumber": "A-101",
  "buildingName": "Tower A",
  "entryTime": "2024-01-15T10:30:00Z",
  "exitTime": "2024-01-15T12:45:00Z",
  "entryGate": "Main Gate",
  "exitGate": "Main Gate",
  "duration": "2h 15m",
  "durationMinutes": 135,
  "purpose": "Guest",
  "wasPreApproved": false,
  "wasFrequentVisitor": false,
  "checkedInByName": "Security Guard 1",
  "checkedOutByName": "Security Guard 2",
  "securityRemarks": "Visitor left peacefully"
}
```

#### PUT /api/visitors/exit/bulk
Bulk check-out multiple visitors.

**Request Body:**
```json
{
  "visitorIds": ["guid1", "guid2", "guid3"],
  "exitGate": "Main Gate",
  "securityRemarks": "End of day checkout"
}
```

**Response:**
```json
{
  "success": true,
  "message": "All 3 visitors checked out successfully",
  "totalRequested": 3,
  "successCount": 3,
  "failedCount": 0,
  "results": [
    {
      "visitorId": "guid1",
      "passNumber": "V20240115-0001",
      "visitorName": "John Doe",
      "success": true,
      "message": "Visitor checked out successfully",
      "exitTime": "2024-01-15T18:00:00Z"
    },
    {
      "visitorId": "guid2",
      "passNumber": "V20240115-0002",
      "visitorName": "Jane Smith",
      "success": true,
      "message": "Visitor checked out successfully",
      "exitTime": "2024-01-15T18:00:00Z"
    }
  ]
}
```

#### GET /api/visitors/{id}
Get visitor details.

#### GET /api/visitors
Search and filter visitors.

**Query Parameters:**
- `societyId` (Guid): Filter by society
- `unitId` (Guid): Filter by unit
- `status` (string): CheckedIn, CheckedOut, Denied
- `purpose` (string): Delivery, Guest, Service, etc.
- `searchText` (string): Search name, mobile, pass, vehicle
- `fromDate`, `toDate` (DateTime): Date range
- `hasVehicle` (bool): Has vehicle filter
- `isPreApproved` (bool): Pre-approved only
- `isFrequentVisitor` (bool): Frequent visitors only
- `currentlyIn` (bool): Currently checked-in only
- `page`, `pageSize` (int): Pagination
- `sortBy`, `sortDescending` (string, bool): Sorting

#### GET /api/visitors/currently-in
Get all currently checked-in visitors.

### Quick Entry

#### POST /api/visitors/entry/delivery
Quick entry for delivery person.

**Request Body:**
```json
{
  "unitId": "guid",
  "deliveryPersonName": "Delivery Agent",
  "mobile": "9876543210",
  "companyName": "Amazon",
  "itemsDescription": "Package",
  "entryGate": "Main Gate"
}
```

#### POST /api/visitors/entry/cab
Quick entry for cab/taxi.

**Request Body:**
```json
{
  "unitId": "guid",
  "driverName": "Driver Name",
  "driverMobile": "9876543210",
  "vehicleNumber": "MH12AB1234",
  "cabService": "Uber",
  "entryGate": "Main Gate"
}
```

### Resident Approval

#### POST /api/visitors/{id}/approve
Approve or deny a visitor.

**Request Body:**
```json
{
  "approve": true,
  "denialReason": null,
  "instructions": "Send them up",
  "parkingSlot": "V-15"
}
```

#### GET /api/visitors/units/{unitId}/pending-approvals
Get visitors pending approval for a unit.

### Pre-Approvals

#### POST /api/visitors/units/{unitId}/pre-approvals
Create visitor pre-approval.

**Request Body:**
```json
{
  "visitorName": "Expected Guest",
  "visitorMobile": "9876543210",
  "purpose": "Guest",
  "expectedDate": "2024-01-20",
  "expectedTimeFrom": "10:00",
  "expectedTimeTo": "12:00",
  "expectedCount": 2,
  "expectVehicle": true,
  "expectedVehicleNumber": "MH12AB1234",
  "instructions": "They have a dog with them",
  "autoApprove": true,
  "allowMultipleEntries": false,
  "maxUsageCount": 1,
  "notifyVisitor": true,
  "generateQrCode": true
}
```

**Response:**
```json
{
  "preApprovalId": "guid",
  "societyId": "guid",
  "unitId": "guid",
  "unitNumber": "A-101",
  "buildingName": "Tower A",
  "visitorName": "Guest Name",
  "visitorMobile": "9876543210",
  "purpose": "Guest",
  "expectedDate": "2024-01-20T00:00:00Z",
  "expectedTimeFrom": "10:00",
  "expectedTimeTo": "12:00",
  "expectedCount": 2,
  "expectVehicle": true,
  "expectedVehicleNumber": "MH12AB1234",
  "instructions": "They have a dog with them",
  "autoApprove": true,
  "status": "Active",
  "accessToken": "base64-url-safe-token",
  "shortCode": "123456",
  "qrCodeUrl": "https://blob.storage/qrcodes/guid.png",
  "qrCodeBase64": "data:image/png;base64,...",
  "tokenExpiresAt": "2024-01-20T23:59:59Z",
  "maxUsageCount": 1,
  "currentUsageCount": 0,
  "allowMultipleEntries": false,
  "remainingUsage": 1,
  "createdByName": "Resident Name",
  "residentName": "Resident Name",
  "residentMobile": "9876543210",
  "createdAt": "2024-01-15T10:00:00Z",
  "isUsed": false,
  "isExpired": false,
  "isValid": true,
  "validationMessage": "Valid for entry"
}
```

#### GET /api/visitors/units/{unitId}/pre-approvals
Get pre-approvals for a unit.

**Query Parameters:**
- `includeExpired` (bool): Include expired pre-approvals

#### GET /api/visitors/pre-approvals/{preApprovalId}
Get pre-approval details with QR code.

#### DELETE /api/visitors/pre-approvals/{preApprovalId}
Cancel a pre-approval.

### QR Code Validation (Security Guard)

#### POST /api/visitors/pre-approvals/validate
Validate a QR code or short code at the gate.

**Request Body (QR Code scan):**
```json
{
  "accessToken": "VISITOR|guid|base64-token|society-guid"
}
```

**Request Body (Manual entry):**
```json
{
  "shortCode": "123456"
}
```

**Response:**
```json
{
  "isValid": true,
  "message": "Pre-approval is valid",
  "validationStatus": "Valid",
  "preApprovalId": "guid",
  "preApproval": {
    "preApprovalId": "guid",
    "visitorName": "Guest Name",
    "unitNumber": "A-101",
    "buildingName": "Tower A",
    "purpose": "Guest",
    "expectedDate": "2024-01-20",
    "expectedTimeFrom": "10:00",
    "expectedTimeTo": "12:00",
    "expectedCount": 2,
    "autoApprove": true,
    "instructions": "They have a dog with them",
    "residentName": "Resident Name",
    "residentMobile": "9876543210"
  },
  "canProceedWithEntry": true,
  "denialReason": null,
  "warnings": []
}
```

**Validation Status Values:**
- `Valid` - Token is valid and entry can proceed
- `NotFound` - Invalid QR code or token
- `WrongSociety` - Pass belongs to different society
- `Cancelled` - Pre-approval was cancelled by resident
- `AlreadyUsed` - Token has been fully used
- `Expired` - Token has expired
- `DatePassed` - Pre-approval was for a past date
- `UsageLimitReached` - Maximum usage count reached
- `AlreadyCheckedInToday` - Visitor already checked in (no multiple entries)

#### GET /api/visitors/pre-approvals/token/{accessToken}
Public endpoint for visitors to view their pass.

**Response:** Limited pre-approval information suitable for visitor display.

#### GET /api/visitors/pre-approvals/code/{shortCode}
Lookup pre-approval by 6-digit short code (today only).

#### POST /api/visitors/pre-approvals/{preApprovalId}/regenerate-qr
Regenerate QR code with new token (invalidates previous).

#### POST /api/visitors/pre-approvals/{preApprovalId}/share
Share pre-approval with visitor via SMS/WhatsApp.

**Request Body:**
```json
{
  "shareViaSms": true,
  "shareViaWhatsApp": true,
  "shareViaEmail": false,
  "customMessage": "Looking forward to seeing you!"
}
```

**Response:**
```json
{
  "success": true,
  "message": "Pre-approval shared successfully",
  "smsSent": true,
  "whatsAppSent": true,
  "emailSent": false,
  "shareableLink": "/visitor-pass/base64-token"
}
```

### QR Scan & Auto-Approve

These endpoints enable seamless visitor entry using QR codes.

#### GET /api/visitors/scan/lookup
Lookup QR code and get auto-fill data (Security Guard preview).

**Query Parameters:**
- `qrContent` (string): QR code content or short code

**Response:**
```json
{
  "isValid": true,
  "message": "Pre-approval is valid",
  "validationStatus": "Valid",
  "preApproval": {
    "preApprovalId": "guid",
    "visitorName": "Guest Name",
    "visitorMobile": "9876543210",
    "purpose": "Guest",
    "expectedDate": "2024-01-20T00:00:00Z",
    "expectedTimeFrom": "10:00",
    "expectedTimeTo": "12:00",
    "expectedCount": 2,
    "expectVehicle": true,
    "expectedVehicleNumber": "MH12AB1234",
    "instructions": "They have a dog with them",
    "autoApprove": true,
    "createdByName": "Resident Name",
    "remainingUsage": 1
  },
  "unitNumber": "A-101",
  "buildingName": "Tower A",
  "residentName": "Resident Name",
  "residentMobile": "9876543210",
  "canAutoApprove": true,
  "warnings": [],
  "autoFill": {
    "unitId": "guid",
    "unitNumber": "A-101",
    "buildingName": "Tower A",
    "visitorName": "Guest Name",
    "visitorMobile": "9876543210",
    "purpose": "Guest",
    "expectedCount": 2,
    "expectVehicle": true,
    "expectedVehicleNumber": "MH12AB1234",
    "instructions": "They have a dog with them",
    "preApprovalId": "guid"
  }
}
```

#### POST /api/visitors/scan
Scan QR code and process visitor entry (Security Guard).

**Request Body:**
```json
{
  "qrContent": "VISITOR|guid|token|societyId",
  "photoBase64": "base64-encoded-image",
  "actualVisitorName": "John Doe",
  "actualMobile": "9876543210",
  "actualVisitorCount": 2,
  "additionalVisitorNames": "Jane Doe",
  "vehicleType": "Car",
  "vehicleNumber": "MH12AB1234",
  "idProofType": "Aadhaar",
  "idProofNumber": "1234",
  "carryingItems": false,
  "itemsDescription": null,
  "entryGate": "Main Gate",
  "parkingSlot": "P-15",
  "bodyTemperature": 98.6,
  "healthDeclarationDone": true,
  "securityRemarks": null,
  "forceEntry": false
}
```

**Response (Auto-Approved):**
```json
{
  "success": true,
  "message": "Visitor checked in successfully (auto-approved)",
  "validationStatus": "Valid",
  "autoApproved": true,
  "requiresApproval": false,
  "visitorId": "guid",
  "passNumber": "V20240120-0015",
  "entryTime": "2024-01-20T10:30:00Z",
  "entryGate": "Main Gate",
  "preApprovalId": "guid",
  "preApproval": {
    "preApprovalId": "guid",
    "visitorName": "Guest Name",
    "purpose": "Guest",
    "autoApprove": true
  },
  "unitNumber": "A-101",
  "buildingName": "Tower A",
  "residentName": "Resident Name",
  "residentMobile": "9876543210",
  "parkingSlot": "P-15",
  "warnings": [],
  "instructions": "They have a dog with them",
  "denialReason": null,
  "isBlacklisted": false,
  "blacklistReason": null
}
```

**Response (Requires Approval):**
```json
{
  "success": true,
  "message": "Visitor entry recorded, pending resident approval",
  "validationStatus": "Valid",
  "autoApproved": false,
  "requiresApproval": true,
  "visitorId": "guid",
  "passNumber": "V20240120-0016",
  "entryTime": "2024-01-20T10:35:00Z"
}
```

**Response (Blacklisted):**
```json
{
  "success": false,
  "message": "Visitor is blacklisted",
  "validationStatus": "Blacklisted",
  "isBlacklisted": true,
  "blacklistReason": "Visitor's mobile number or vehicle is on the blacklist"
}
```

### Resident Approval Notifications

These endpoints enable residents to approve/reject non-pre-approved visitors.

#### POST /api/visitors/{visitorId}/notify-resident
Send approval notification to resident (Security Guard).

**Response:**
```json
{
  "success": true,
  "message": "Approval notification sent successfully",
  "requestId": "guid",
  "visitorId": "guid",
  "passNumber": "V20240120-0017",
  "smsSent": true,
  "pushSent": false,
  "whatsAppSent": false,
  "expiresAt": "2024-01-20T10:50:00Z",
  "approvalUrl": "/visitor-approval/secure-token"
}
```

#### GET /api/visitors/approval-request/{token}
Get approval request details by token (Public for link access).

**Response:**
```json
{
  "requestId": "guid",
  "visitorId": "guid",
  "passNumber": "V20240120-0017",
  "visitorName": "John Doe",
  "visitorMobile": "9876543210",
  "visitorPhotoUrl": "https://storage/photos/visitor.jpg",
  "purpose": "Delivery",
  "purposeDetails": "Amazon package",
  "companyName": "Amazon",
  "numberOfVisitors": 1,
  "hasVehicle": true,
  "vehicleType": "Bike",
  "vehicleNumber": "MH12AB1234",
  "unitNumber": "A-101",
  "buildingName": "Tower A",
  "status": "Pending",
  "entryTime": "2024-01-20T10:35:00Z",
  "entryGate": "Main Gate",
  "expiresAt": "2024-01-20T10:50:00Z",
  "isExpired": false,
  "approvalToken": "secure-token",
  "approvalUrl": "/visitor-approval/secure-token"
}
```

#### POST /api/visitors/approval-response
Process resident's approval/rejection response.

**Request Body (Approve):**
```json
{
  "approvalToken": "secure-token-from-notification",
  "approve": true,
  "instructions": "Please send them to Block A, use service elevator",
  "parkingSlot": "V-15"
}
```

**Request Body (Reject):**
```json
{
  "approvalToken": "secure-token-from-notification",
  "approve": false,
  "denialReason": "Not expecting any delivery today"
}
```

**Response:**
```json
{
  "success": true,
  "message": "Visitor approved successfully",
  "visitorId": "guid",
  "visitorName": "John Doe",
  "passNumber": "V20240120-0017",
  "approved": true,
  "respondedAt": "2024-01-20T10:40:00Z",
  "instructions": "Please send them to Block A, use service elevator",
  "parkingSlot": "V-15",
  "visitorStatus": "CheckedIn"
}
```

#### GET /api/visitors/my-pending-approvals
Get pending approval requests for authenticated resident.

**Response:**
```json
{
  "totalPending": 2,
  "expiringSoon": 1,
  "requests": [
    {
      "requestId": "guid",
      "visitorId": "guid",
      "visitorName": "John Doe",
      "purpose": "Delivery",
      "unitNumber": "A-101",
      "entryTime": "2024-01-20T10:35:00Z",
      "expiresAt": "2024-01-20T10:50:00Z",
      "isExpired": false
    }
  ]
}
```

#### DELETE /api/visitors/approval-request/{requestId}
Cancel an approval request.

#### POST /api/visitors/approval-request/{requestId}/remind
Send reminder to resident for pending approval.

### Frequent Visitors

#### POST /api/visitors/units/{unitId}/frequent-visitors
Register a frequent visitor.

**Request Body:**
```json
{
  "name": "Maid Name",
  "mobile": "9876543210",
  "photoBase64": "base64-image",
  "idProofType": "Aadhaar",
  "idProofNumber": "1234",
  "category": "DomesticHelp",
  "workingDays": "Mon,Tue,Wed,Thu,Fri,Sat",
  "expectedArrivalTime": "08:00",
  "expectedDepartureTime": "12:00",
  "hasVehicle": false,
  "vehicleNumber": null,
  "validFrom": "2024-01-01",
  "validUntil": "2024-12-31",
  "notes": "Has building access card"
}
```

#### GET /api/visitors/units/{unitId}/frequent-visitors
Get frequent visitors for a unit.

#### PUT /api/visitors/frequent-visitors/{frequentVisitorId}/status
Update frequent visitor status.

**Request Body:**
```json
{
  "status": "Suspended",
  "reason": "On leave"
}
```

#### GET /api/visitors/frequent-visitors/lookup?mobile=9876543210
Lookup frequent visitor by mobile.

### Blacklist

#### POST /api/visitors/blacklist
Add to blacklist.

**Request Body:**
```json
{
  "mobile": "9876543210",
  "name": "Suspicious Person",
  "vehicleNumber": "MH12XX9999",
  "idProofNumber": null,
  "reason": "Caused disturbance on previous visit",
  "incidentDate": "2024-01-10",
  "photoBase64": "base64-image",
  "isSocietyWide": true,
  "unitId": null
}
```

#### GET /api/visitors/blacklist
Get blacklist for society.

#### DELETE /api/visitors/blacklist/{blacklistId}
Remove from blacklist.

#### GET /api/visitors/blacklist/check
Check if visitor is blacklisted.

**Query Parameters:**
- `mobile` (string)
- `vehicleNumber` (string)
- `idProofNumber` (string)

### Statistics

#### GET /api/visitors/statistics
Get visitor statistics.

**Query Parameters:**
- `fromDate` (DateTime)
- `toDate` (DateTime)

**Response:**
```json
{
  "societyId": "guid",
  "fromDate": "2024-01-01",
  "toDate": "2024-01-15",
  "totalVisitors": 1250,
  "currentlyIn": 45,
  "todayVisitors": 87,
  "todayCheckouts": 62,
  "byPurpose": {
    "Delivery": 450,
    "Guest": 380,
    "Service": 220,
    "Vendor": 100,
    "Meeting": 50,
    "Other": 50
  },
  "approved": 1180,
  "denied": 25,
  "pendingApproval": 45,
  "frequentVisitorsCount": 650,
  "preApprovedToday": 12,
  "withVehicle": 380,
  "byVehicleType": {
    "Car": 200,
    "Bike": 120,
    "Scooter": 45,
    "Auto": 15
  },
  "averageVisitDurationMinutes": 45.5,
  "hourlyDistribution": [
    { "hour": 8, "timeRange": "08:00-09:00", "count": 85 },
    { "hour": 9, "timeRange": "09:00-10:00", "count": 120 }
  ],
  "topVisitedUnits": [
    { "unitId": "guid", "unitNumber": "A-101", "visitorCount": 45 }
  ]
}
```

#### GET /api/visitors/gate-activity
Get gate activity summary for today.

**Response:**
```json
[
  {
    "gateName": "Main Gate",
    "totalEntries": 156,
    "totalExits": 120,
    "currentlyIn": 36,
    "lastEntryTime": "2024-01-15T14:30:00Z",
    "lastExitTime": "2024-01-15T14:25:00Z"
  },
  {
    "gateName": "Side Gate",
    "totalEntries": 45,
    "totalExits": 38,
    "currentlyIn": 7,
    "lastEntryTime": "2024-01-15T14:15:00Z",
    "lastExitTime": "2024-01-15T14:20:00Z"
  }
]
```

### Reference Data

#### GET /api/visitors/purposes
Get visit purpose options.

#### GET /api/visitors/vehicle-types
Get vehicle type options.

#### GET /api/visitors/frequent-visitor-categories
Get frequent visitor category options.

#### GET /api/visitors/id-proof-types
Get ID proof type options.

## Visit Purposes

| Code | Name | Description |
|------|------|-------------|
| Delivery | Delivery | Package/Food delivery |
| Guest | Guest | Personal guest/visitor |
| Service | Service | Service provider (plumber, electrician, etc.) |
| Vendor | Vendor | Vendor/Contractor |
| Meeting | Meeting | Official meeting |
| Other | Other | Other purpose |

## Frequent Visitor Categories

| Code | Name |
|------|------|
| DomesticHelp | Domestic Help (Maid, cleaner) |
| Driver | Personal driver |
| Cook | Cook/Chef |
| Nanny | Nanny/Babysitter |
| Tutor | Tutor/Teacher |
| Gardener | Gardener |
| Plumber | Plumber |
| Electrician | Electrician |
| Other | Other category |

## Vehicle Types

| Code | Name |
|------|------|
| Car | Car |
| Bike | Bike/Motorcycle |
| Scooter | Scooter |
| Auto | Auto Rickshaw |
| Truck | Truck |
| Van | Van |
| Other | Other |

## Visitor Status Flow

```
Check-In
    ↓
CheckedIn → [Approval Required?]
    ↓           ↓
    No         Yes
    ↓           ↓
CheckedIn   Pending
    ↓           ↓
    ↓      [Approved?]
    ↓       ↓       ↓
    ↓      Yes     No
    ↓       ↓       ↓
    ↓   CheckedIn  Denied
    ↓       ↓
    ←───────┘
    ↓
[Exit]
    ↓
CheckedOut
```

## Exit Logging Flow

```
[Visitor Ready to Leave]
          ↓
[Security Guard Logs Exit]
   PUT /api/visitors/{id}/exit
          ↓
    ┌─────┴─────┐
    ↓           ↓
[Already   [Status OK?]
CheckedOut]    ↓
    ↓       Yes  ↓
 Return    ↓  ┌──┴──┐
 Error     ↓  ↓     ↓
           ↓ [CheckedIn] [Other Status]
           ↓  ↓           ↓
           ↓  ↓    [ForceExit?]
           ↓  ↓     ↓       ↓
           ↓  ↓    Yes      No
           ↓  ↓     ↓       ↓
           ↓  ↓  Proceed  Error
           ↓  ↓     ↓
           ↓  └─────┘
           ↓        ↓
    [Update Visitor Record]
     - Set ExitTime
     - Set Status = CheckedOut
     - Set ExitGate
     - Update FrequentVisitor stats
           ↓
    [Calculate Duration]
           ↓
    [Return Exit Details]
```

### Exit Response Fields

| Field | Description |
|-------|-------------|
| visitorId | Visitor record ID |
| passNumber | Unique pass number |
| visitorName | Visitor's name |
| unitNumber | Unit visited |
| entryTime | Check-in timestamp |
| exitTime | Check-out timestamp |
| duration | Human-readable duration |
| durationMinutes | Duration in minutes |
| checkedInByName | Security who checked in |
| checkedOutByName | Security who checked out |

### Bulk Exit

Used for end-of-day checkout or event exit:
- Maximum 100 visitors per request
- Returns individual results for each visitor
- Partial success allowed

## QR Scan Entry Flow

```
[Visitor Arrives at Gate]
          ↓
[Security Guard Scans QR Code]
          ↓
    POST /api/visitors/scan
          ↓
[System Validates QR]
          ↓
    ┌─────┴─────┐
 Invalid      Valid
    ↓           ↓
 Return    [Auto-Approve?]
 Error      ↓         ↓
           Yes        No
            ↓          ↓
      Auto Entry   [Force Entry?]
            ↓      ↓         ↓
            ↓    Yes         No
            ↓     ↓          ↓
            ↓  Entry     Pending
            ↓  Created   Approval
            ↓     ↓          ↓
            └─────┴──────────┘
                  ↓
        [Return Pass Number]
```

## Resident Approval Notification Flow

```
[Non-Pre-Approved Visitor Arrives]
                ↓
[Security Guard Checks In Visitor]
        POST /api/visitors/entry
                ↓
      [Visitor Status: Pending]
                ↓
[Security Guard Sends Notification]
   POST /api/visitors/{id}/notify-resident
                ↓
        ┌───────┴───────┐
        ↓               ↓
   [SMS Sent]    [Push Notification]
        ↓               ↓
        └───────┬───────┘
                ↓
    [Approval Request Created]
      (Expires in 15 minutes)
                ↓
    ┌───────────┼───────────┐
    ↓           ↓           ↓
[Resident   [Resident    [Request
 Approves]   Rejects]    Expires]
    ↓           ↓           ↓
POST /api/   POST /api/  [Auto-mark
visitors/    visitors/   Expired]
approval-    approval-
response     response
    ↓           ↓           ↓
[Visitor    [Visitor    [Security
Status:     Status:      Notified]
CheckedIn]  Denied]         ↓
    ↓           ↓      [Ask Visitor
    └───────────┼───────to Leave]
                ↓
     [Security Guard Notified]
```

### Approval Request States

| Status | Description |
|--------|-------------|
| Pending | Waiting for resident response |
| Approved | Resident approved entry |
| Rejected | Resident denied entry |
| Expired | Request expired without response |
| Cancelled | Security guard cancelled request |

### SMS Notification Format

```
Visitor Alert: John Doe from Amazon is at the gate for Delivery. 
Approve/Reject: /visitor-approval/secure-token
```

### Notification Timing

| Event | Timing |
|-------|--------|
| Initial Notification | Immediate on check-in |
| First Reminder | After 5 minutes (configurable) |
| Expiry | 15 minutes (configurable) |
| Max Reminders | 2 |

## Security Features

1. **Blacklist Check**: Automatic checking against blacklist on entry
2. **ID Masking**: ID proof numbers are masked (only last 4 digits stored)
3. **Photo Capture**: Visitor photos stored in secure blob storage
4. **Audit Trail**: Complete history of all visitor movements
5. **OTP Verification**: Optional OTP verification with resident
6. **QR Code Access**: Secure QR codes for pre-approved visitors
7. **Auto-Approve**: Seamless entry for pre-approved visitors

## QR Code Pre-Approval Workflow

### For Residents (Creating Pre-Approval)

```
1. Resident creates pre-approval with visitor details
2. System generates:
   - Unique AccessToken (cryptographic, 256-bit)
   - 6-digit ShortCode for manual entry
   - QR Code image (uploaded to blob storage)
3. Resident shares QR code with visitor via:
   - WhatsApp
   - SMS
   - Email
   - Direct image share
4. QR code contains: VISITOR|{preApprovalId}|{accessToken}|{societyId}
```

### For Visitors (Using Pre-Approval)

```
1. Visitor arrives at gate with:
   - QR code (on phone or printed)
   - Or 6-digit short code
2. Security guard scans QR or enters short code
3. System validates:
   - Token authenticity
   - Correct society
   - Active status (not cancelled/used)
   - Expiry time
   - Expected date
   - Time window
   - Usage limits
4. If valid and AutoApprove=true → Direct entry
5. If valid and AutoApprove=false → Call resident for confirmation
6. Entry recorded with pre-approval reference
```

### QR Code Security

| Feature | Description |
|---------|-------------|
| Token Generation | Cryptographic 256-bit random token |
| URL-Safe Encoding | Base64 URL-safe encoding |
| Short Code | 6-digit numeric for manual entry |
| Expiry | Auto-expires at end of expected date |
| Usage Limits | Configurable max usage count |
| Regeneration | New token invalidates old one |
| Society Binding | Token only valid at correct society |

### Sample QR Code Content

```
VISITOR|3fa85f64-5717-4562-b3fc-2c963f66afa6|dGhpc2lzYXNhbXBsZXRva2VuMTIzNDU2Nzg5MA|7fa85f64-5717-4562-b3fc-2c963f66afa6
```

Format: `VISITOR|{PreApprovalId}|{AccessToken}|{SocietyId}`

## Best Practices

1. **Always capture photos** for security purposes
2. **Verify ID** for first-time visitors
3. **Update blacklist** after incidents
4. **Review pending approvals** promptly
5. **Register frequent visitors** for faster entry

## Error Codes

| Code | Message |
|------|---------|
| 400 | Invalid request / Validation failed |
| 401 | Unauthorized |
| 403 | Not authorized for this unit |
| 404 | Visitor/Unit not found |
| 409 | Visitor is blacklisted |

## Integration Notes

1. **Mobile App**: Security guards use mobile app for check-in/out
2. **Resident App**: Residents manage pre-approvals and frequent visitors
3. **Notifications**: Residents notified when visitor arrives
4. **Reports**: Daily/weekly visitor reports for management
5. **Export**: Export visitor logs for compliance

## Entry/Exit Reports & Export

### Overview

Comprehensive reporting system for visitor entry/exit data with analytics, filtering, and export capabilities. Supports CSV and XLSX formats for compliance and offline analysis.

### API Endpoints

#### GET /api/visitors/report
Generate visitor entry/exit report with filters.

**Query Parameters:**

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| fromDate | DateTime | Yes | Start date (yyyy-MM-dd) |
| toDate | DateTime | Yes | End date (yyyy-MM-dd) |
| unitId | Guid | No | Filter by specific flat/unit |
| buildingId | Guid | No | Filter by building |
| status | string | No | CheckedIn, CheckedOut, Denied, Pending, All |
| purpose | string | No | Delivery, Guest, Service, Vendor, Meeting, Other |
| hasVehicle | bool | No | Filter visitors with/without vehicles |
| vehicleType | string | No | Car, Bike, Scooter, Auto, etc. |
| vehicleNumber | string | No | Partial match vehicle number |
| entryGate | string | No | Filter by entry gate |
| exitGate | string | No | Filter by exit gate |
| isPreApproved | bool | No | Filter pre-approved visitors |
| isFrequentVisitor | bool | No | Filter frequent visitors |
| searchText | string | No | Search in name, mobile, company |
| groupBy | string | No | Day, Week, Month, Hour, Purpose, Gate, Unit |
| sortBy | string | No | EntryTime, Name, Unit, Purpose, Status |
| sortDescending | bool | No | Sort direction (default: true) |
| page | int | No | Page number (default: 1) |
| pageSize | int | No | Records per page (default: 50, max: 1000) |

**Response:**
```json
{
  "generatedAt": "2024-01-15T10:30:00Z",
  "fromDate": "2024-01-01",
  "toDate": "2024-01-31",
  "summary": {
    "totalVisitors": 1250,
    "totalEntries": 1250,
    "totalExits": 1180,
    "currentlyInside": 70,
    "pendingApproval": 15,
    "denied": 25,
    "uniqueVisitors": 890,
    "preApprovedCount": 320,
    "frequentVisitorCount": 450,
    "withVehicleCount": 380,
    "averageVisitDurationMinutes": 45.5,
    "averageVisitorsPerDay": 40.3,
    "peakHour": 10,
    "peakDayVisitors": 85,
    "busiestGate": "Main Gate",
    "mostVisitedUnit": "A-101"
  },
  "analytics": {
    "byPurpose": { "Delivery": 450, "Guest": 380, "Service": 220 },
    "byStatus": { "CheckedOut": 1180, "CheckedIn": 70 },
    "byVehicleType": { "Car": 200, "Bike": 120 },
    "byEntryGate": { "Main Gate": 800, "Side Gate": 450 },
    "byExitGate": { "Main Gate": 750, "Side Gate": 430 },
    "hourlyDistribution": [
      { "hour": 8, "timeRange": "08:00-08:59", "count": 85 },
      { "hour": 9, "timeRange": "09:00-09:59", "count": 120 }
    ],
    "dailyDistribution": [
      { "date": "2024-01-01", "dateLabel": "01-Jan-2024", "totalEntries": 45, "totalExits": 42, "netVisitors": 3 }
    ],
    "byDayOfWeek": { "Monday": 180, "Tuesday": 195 },
    "topVisitedUnits": [
      { "unitId": "guid", "unitNumber": "A-101", "visitorCount": 45 }
    ],
    "topVisitors": [
      { "name": "John Doe", "mobile": "9876543210", "visitCount": 15, "companyName": "Amazon", "lastVisit": "2024-01-15" }
    ],
    "topCompanies": [
      { "companyName": "Swiggy", "visitCount": 120, "mostCommonPurpose": "Delivery" }
    ]
  },
  "groupedData": [
    {
      "groupKey": "2024-01-01",
      "groupLabel": "01-Jan-2024 (Mon)",
      "count": 45,
      "entries": 45,
      "exits": 42,
      "averageDuration": 42.5,
      "subBreakdown": { "Delivery": 20, "Guest": 15 }
    }
  ],
  "records": [
    {
      "visitorId": "guid",
      "passNumber": "V20240115-0001",
      "name": "John Doe",
      "mobile": "9876543210",
      "email": "john@example.com",
      "purpose": "Guest",
      "purposeDetails": "Birthday party",
      "companyName": null,
      "numberOfVisitors": 3,
      "unitNumber": "A-101",
      "buildingName": "Tower A",
      "wingName": "Wing 1",
      "residentName": "Amit Kumar",
      "hasVehicle": true,
      "vehicleType": "Car",
      "vehicleNumber": "MH12AB1234",
      "parkingSlot": "V-25",
      "entryTime": "2024-01-15T10:30:00Z",
      "exitTime": "2024-01-15T14:30:00Z",
      "entryGate": "Main Gate",
      "exitGate": "Main Gate",
      "status": "CheckedOut",
      "durationMinutes": 240,
      "durationFormatted": "4h 0m",
      "isPreApproved": true,
      "isFrequentVisitor": false,
      "residentApproved": true,
      "approvedByName": "Amit Kumar",
      "checkedInByName": "Security Guard 1",
      "checkedOutByName": "Security Guard 2"
    }
  ],
  "totalRecords": 1250,
  "totalPages": 25,
  "currentPage": 1,
  "pageSize": 50
}
```

#### GET /api/visitors/report/export
Export visitor report as CSV or XLSX file.

**Additional Query Parameters:**

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| format | string | Yes | CSV or XLSX |
| includeSummary | bool | No | Include summary sheet (XLSX only, default: true) |
| includeAnalytics | bool | No | Include analytics sheet (XLSX only, default: true) |
| columns | string | No | Comma-separated column names |

**Available Columns:**
- PassNumber, Name, Mobile, Email, Purpose, PurposeDetails
- CompanyName, NumberOfVisitors, UnitNumber, BuildingName
- ResidentName, HasVehicle, VehicleType, VehicleNumber
- ParkingSlot, EntryTime, ExitTime, EntryGate, ExitGate
- Status, DurationMinutes, IsPreApproved, IsFrequentVisitor
- CheckedInBy, CheckedOutBy, SecurityRemarks

**Response:** File download (CSV or XLSX)

#### GET /api/visitors/report/compliance
Generate compliance audit report.

**Query Parameters:**

| Parameter | Type | Required | Description |
|-----------|------|----------|-------------|
| fromDate | DateTime | Yes | Start date |
| toDate | DateTime | Yes | End date |

**Response:**
```json
{
  "reportDate": "2024-01-15T10:30:00Z",
  "fromDate": "2024-01-01",
  "toDate": "2024-01-31",
  "totalVisits": 1250,
  "withoutIdVerification": 45,
  "longDurationVisits": 12,
  "afterHoursEntries": 8,
  "deniedEntries": 25,
  "blacklistHits": 3,
  "missingExitRecords": 5,
  "approvalTimeouts": 18,
  "complianceScore": 92,
  "findings": [
    {
      "category": "ID Verification",
      "severity": "Medium",
      "description": "Visitors without ID verification",
      "count": 45,
      "affectedVisitorIds": ["guid1", "guid2"]
    },
    {
      "category": "Exit Records",
      "severity": "High",
      "description": "Missing exit records (checked in > 24 hours ago)",
      "count": 5,
      "affectedVisitorIds": ["guid3", "guid4"]
    }
  ]
}
```

### Report Flow

```
[Admin/Manager Requests Report]
            ↓
    GET /api/visitors/report
            ↓
    ┌───────┴───────┐
    ↓               ↓
[Apply Filters] [Build Query]
    ↓               ↓
    └───────┬───────┘
            ↓
    [Execute Query]
            ↓
    ┌───────┼───────┐
    ↓       ↓       ↓
[Summary] [Analytics] [Records]
    ↓       ↓       ↓
    └───────┼───────┘
            ↓
    [Return Report Response]
```

### Export Flow

```
[Admin Requests Export]
            ↓
    GET /api/visitors/report/export
            ↓
    [Generate Full Report]
            ↓
    [Format = ?]
    ↓           ↓
   CSV        XLSX
    ↓           ↓
[CsvHelper]  [ClosedXML]
    ↓           ↓
    └─────┬─────┘
          ↓
    [Return File Download]
```

### Compliance Report Categories

| Category | Severity | Description |
|----------|----------|-------------|
| ID Verification | Medium | Visitors without ID verification |
| Duration | Low | Visits exceeding 8 hours |
| After Hours | Medium | Entries before 6 AM or after 10 PM |
| Exit Records | High | Missing exit records (>24 hours) |
| Approval Timeout | Low | Approval requests that expired |
| Blacklist | High | Denied entries due to blacklist |

### Compliance Score Calculation

```
issueRate = (totalIssues / totalVisits)
complianceScore = max(0, 100 - (issueRate * 100))
```

Issues counted:
- Visitors without ID verification
- Missing exit records
- After-hours entries
- Blacklist hits

### Sample Use Cases

1. **Daily Operations Report**
   ```
   GET /api/visitors/report?fromDate=2024-01-15&toDate=2024-01-15
   ```

2. **Monthly Analytics by Building**
   ```
   GET /api/visitors/report?fromDate=2024-01-01&toDate=2024-01-31&buildingId=guid&groupBy=Day
   ```

3. **Vehicle Entry Analysis**
   ```
   GET /api/visitors/report?fromDate=2024-01-01&toDate=2024-01-31&hasVehicle=true&groupBy=Purpose
   ```

4. **Export for Compliance Audit**
   ```
   GET /api/visitors/report/export?fromDate=2024-01-01&toDate=2024-01-31&format=XLSX
   ```

5. **Security Compliance Check**
   ```
   GET /api/visitors/report/compliance?fromDate=2024-01-01&toDate=2024-01-31
   ```

6. **Flat-specific History**
   ```
   GET /api/visitors/report?fromDate=2024-01-01&toDate=2024-01-31&unitId=guid
   ```
