# Vendor Registration API Documentation

## Overview

The Vendor Management API provides comprehensive functionality for managing service providers (vendors) in a society. It includes features for vendor registration, contract management, document uploads, renewal reminders, work orders, and ratings.

## Base URL

```
/api/societies/{societyId}/vendors
```

## Authentication

All endpoints require JWT authentication. Include the Bearer token in the Authorization header.

---

## Vendor CRUD Operations

### Register Vendor

**POST** `/api/societies/{societyId}/vendors`

Registers a new vendor for the society.

**Request Body:**
```json
{
  "name": "ABC Maintenance Services",
  "category": "Housekeeping",
  "subCategory": "Deep Cleaning",
  "servicesOffered": ["Floor Cleaning", "Glass Cleaning", "Carpet Cleaning"],
  "vendorType": "Company",
  "contactPerson": "John Smith",
  "designation": "Operations Manager",
  "primaryPhone": "+919876543210",
  "secondaryPhone": "+919876543211",
  "email": "john@abcmaintenance.com",
  "website": "https://abcmaintenance.com",
  "address": "123 Business Park, Sector 5",
  "city": "Mumbai",
  "state": "Maharashtra",
  "pinCode": "400001",
  "gstNumber": "27AABCU9603R1ZM",
  "panNumber": "AABCU9603R",
  "registrationNumber": "MH2023000123",
  "businessStartDate": "2015-01-01",
  "bankName": "HDFC Bank",
  "bankBranch": "Andheri Branch",
  "accountNumber": "50100123456789",
  "ifscCode": "HDFC0001234",
  "accountHolderName": "ABC Maintenance Services Pvt Ltd",
  "emergencyContactName": "Mike Johnson",
  "emergencyContactPhone": "+919876543212",
  "isAvailable24x7": false,
  "workingHours": {
    "monday": "09:00-18:00",
    "tuesday": "09:00-18:00",
    "wednesday": "09:00-18:00",
    "thursday": "09:00-18:00",
    "friday": "09:00-18:00",
    "saturday": "09:00-13:00"
  },
  "serviceAreaBuildingIds": [],
  "serviceAllBuildings": true,
  "enableSmsNotifications": true,
  "enableEmailNotifications": true,
  "renewalReminderDays": 30,
  "notes": "Preferred vendor for annual deep cleaning contracts",
  "specialInstructions": "Requires 48-hour advance notice for service calls",
  "profilePhotoBase64": "base64_encoded_image",
  "logoBase64": "base64_encoded_logo"
}
```

**Response (201 Created):**
```json
{
  "success": true,
  "message": "Vendor registered successfully",
  "vendorId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "vendorCode": "VND240001",
  "status": "Active",
  "warnings": []
}
```

### Get Vendor Details

**GET** `/api/societies/{societyId}/vendors/{vendorId}`

Returns detailed information about a vendor including contracts, documents, ratings, and statistics.

**Response:**
```json
{
  "vendorId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "name": "ABC Maintenance Services",
  "vendorCode": "VND240001",
  "category": "Housekeeping",
  "subCategory": "Deep Cleaning",
  "servicesOffered": ["Floor Cleaning", "Glass Cleaning", "Carpet Cleaning"],
  "vendorType": "Company",
  "contactPerson": "John Smith",
  "primaryPhone": "+919876543210",
  "email": "john@abcmaintenance.com",
  "status": "Active",
  "rating": 4.5,
  "totalRatings": 25,
  "completedJobs": 150,
  "isVerified": true,
  "hasActiveContract": true,
  "contractEndDate": "2024-12-31",
  "daysUntilContractExpiry": 180,
  "activeContract": {
    "contractId": "...",
    "contractTitle": "Annual Housekeeping Services 2024",
    "contractValue": 240000,
    "endDate": "2024-12-31"
  },
  "contracts": [...],
  "documents": [...],
  "recentRatings": [...],
  "recentWorkOrders": [...],
  "statistics": {
    "totalWorkOrders": 150,
    "completedWorkOrders": 145,
    "completionRate": 96.7,
    "averageRating": 4.5,
    "recommendationRate": 92.0
  }
}
```

### Update Vendor

**PUT** `/api/societies/{societyId}/vendors/{vendorId}`

Updates vendor details. Only provided fields are updated.

**Request Body:**
```json
{
  "contactPerson": "Jane Smith",
  "primaryPhone": "+919876543299",
  "notes": "Updated contact person as of March 2024"
}
```

### Update Vendor Status

**PATCH** `/api/societies/{societyId}/vendors/{vendorId}/status`

Updates the vendor's status.

**Request Body:**
```json
{
  "status": "Suspended",
  "reason": "Pending compliance documentation review"
}
```

**Valid Statuses:** Active, Inactive, Blacklisted, Suspended, PendingApproval

### Delete Vendor

**DELETE** `/api/societies/{societyId}/vendors/{vendorId}`

Soft deletes a vendor. Cannot delete vendors with active contracts.

### Search Vendors

**GET** `/api/societies/{societyId}/vendors`

Searches and filters vendors.

**Query Parameters:**
| Parameter | Type | Description |
|-----------|------|-------------|
| searchText | string | Search in name, code, contact person, phone |
| category | string | Filter by category |
| subCategory | string | Filter by sub-category |
| vendorType | string | Individual, Company, Agency |
| status | string | Active, Inactive, Blacklisted, etc. |
| isVerified | boolean | Filter verified vendors |
| hasActiveContract | boolean | Filter by contract status |
| minRating | decimal | Minimum rating (1-5) |
| city | string | Filter by city |
| sortBy | string | Name, Category, Rating, CompletedJobs, CreatedAt |
| sortDescending | boolean | Sort order |
| page | integer | Page number (default: 1) |
| pageSize | integer | Items per page (default: 20) |

**Response:**
```json
{
  "vendors": [...],
  "totalCount": 45,
  "page": 1,
  "pageSize": 20,
  "totalPages": 3,
  "categoryCounts": {
    "Housekeeping": 15,
    "Security": 10,
    "Plumbing": 8
  },
  "statusCounts": {
    "Active": 40,
    "Inactive": 5
  }
}
```

### Verify Vendor

**POST** `/api/societies/{societyId}/vendors/{vendorId}/verify`

Marks a vendor as verified after document verification.

---

## Contract Management

### Create Contract

**POST** `/api/societies/{societyId}/vendors/{vendorId}/contracts`

Creates a new contract for a vendor.

**Request Body:**
```json
{
  "contractTitle": "Annual Housekeeping Services 2024",
  "contractNumber": "HK-2024-001",
  "contractType": "AMC",
  "description": "Annual maintenance contract for common area housekeeping",
  "startDate": "2024-01-01",
  "endDate": "2024-12-31",
  "autoRenew": true,
  "contractValue": 240000,
  "paymentFrequency": "Monthly",
  "paymentAmount": 20000,
  "paymentDueDay": 5,
  "securityDeposit": 50000,
  "paymentTerms": "Net30",
  "scopeOfWork": "Daily cleaning of common areas, lobbies, staircases...",
  "deliverables": "Clean floors, dust-free surfaces, sanitized restrooms...",
  "termsAndConditions": "Vendor shall maintain adequate staff...",
  "penaltyClause": "2% deduction for each day of service failure...",
  "slaTerms": "Response within 2 hours, resolution within 24 hours",
  "responseTimeHours": 2,
  "resolutionTimeHours": 24,
  "notes": "Contract negotiated with 10% discount",
  "contractDocumentBase64": "base64_encoded_pdf",
  "contractDocumentFileName": "contract_2024.pdf",
  "activateImmediately": false
}
```

**Contract Types:** Service, Maintenance, AMC, Project, Retainer

**Payment Frequencies:** Monthly, Quarterly, HalfYearly, Yearly, OneTime

**Response (201 Created):**
```json
{
  "success": true,
  "message": "Contract created successfully",
  "contractId": "...",
  "contractNumber": "CTR240001",
  "status": "Draft",
  "startDate": "2024-01-01",
  "endDate": "2024-12-31"
}
```

### Get Contract

**GET** `/api/societies/{societyId}/vendors/{vendorId}/contracts/{contractId}`

### Update Contract

**PUT** `/api/societies/{societyId}/vendors/{vendorId}/contracts/{contractId}`

### Activate Contract

**POST** `/api/societies/{societyId}/vendors/{vendorId}/contracts/{contractId}/activate`

Activates a draft contract, setting it as the vendor's current active contract.

### Terminate Contract

**POST** `/api/societies/{societyId}/vendors/{vendorId}/contracts/{contractId}/terminate`

**Request Body:**
```json
{
  "reason": "Non-compliance with SLA terms after multiple warnings",
  "effectiveDate": "2024-06-30",
  "refundSecurityDeposit": false
}
```

### Renew Contract

**POST** `/api/societies/{societyId}/vendors/{vendorId}/contracts/{contractId}/renew`

Creates a new contract based on the existing one with updated dates and optionally updated terms.

**Request Body:**
```json
{
  "newStartDate": "2025-01-01",
  "newEndDate": "2025-12-31",
  "newContractValue": 250000,
  "newPaymentAmount": 20833,
  "copyTerms": true,
  "updatedTerms": null,
  "newContractDocumentBase64": "base64_encoded_pdf"
}
```

### Get Vendor Contracts

**GET** `/api/societies/{societyId}/vendors/{vendorId}/contracts`

Returns all contracts for a vendor.

### Upload Signed Contract

**POST** `/api/societies/{societyId}/vendors/{vendorId}/contracts/{contractId}/signed-copy`

Uploads the signed copy of the contract.

**Request Body:**
```json
{
  "fileBase64": "base64_encoded_pdf",
  "fileName": "signed_contract_2024.pdf"
}
```

---

## Document Management

### Upload Document

**POST** `/api/societies/{societyId}/vendors/{vendorId}/documents`

Uploads a vendor document (license, insurance, certificate, etc.).

**Request Body:**
```json
{
  "documentName": "Trade License 2024",
  "documentType": "License",
  "description": "Annual trade license from municipal corporation",
  "contractId": null,
  "issueDate": "2024-01-01",
  "expiryDate": "2024-12-31",
  "fileBase64": "base64_encoded_file",
  "fileName": "trade_license_2024.pdf"
}
```

**Document Types:** Contract, License, Insurance, Certificate, ID, GST, PAN, BankStatement, Other

**Response:**
```json
{
  "success": true,
  "message": "Document uploaded successfully",
  "documentId": "...",
  "fileUrl": "https://...",
  "expiryReminderScheduled": true
}
```

### Get Document

**GET** `/api/societies/{societyId}/vendors/{vendorId}/documents/{documentId}`

### Get Vendor Documents

**GET** `/api/societies/{societyId}/vendors/{vendorId}/documents?documentType=License`

### Verify Document

**POST** `/api/societies/{societyId}/vendors/{vendorId}/documents/{documentId}/verify`

**Request Body:**
```json
{
  "isVerified": true,
  "notes": "Verified against original document"
}
```

### Delete Document

**DELETE** `/api/societies/{societyId}/vendors/{vendorId}/documents/{documentId}`

---

## Ratings & Reviews

### Rate Vendor

**POST** `/api/societies/{societyId}/vendors/{vendorId}/ratings?unitId={unitId}`

Submits a rating for a vendor.

**Request Body:**
```json
{
  "workOrderId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "overallRating": 5,
  "qualityRating": 5,
  "timelinessRating": 4,
  "communicationRating": 5,
  "valueForMoneyRating": 4,
  "review": "Excellent service. Very professional team.",
  "pros": "Quick response, thorough cleaning, friendly staff",
  "cons": "Slightly expensive",
  "wouldRecommend": true
}
```

### Get Vendor Ratings

**GET** `/api/societies/{societyId}/vendors/{vendorId}/ratings?limit=10`

### Respond to Rating

**POST** `/api/societies/{societyId}/vendors/{vendorId}/ratings/{ratingId}/respond`

Allows the vendor to respond to a review.

**Request Body:**
```json
{
  "response": "Thank you for your feedback! We're working on providing more competitive pricing."
}
```

---

## Work Orders

### Create Work Order

**POST** `/api/societies/{societyId}/vendors/work-orders`

Creates a work order assigned to a vendor.

**Request Body:**
```json
{
  "vendorId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "contractId": null,
  "complaintId": null,
  "title": "Lobby Deep Cleaning",
  "description": "Deep cleaning required for A-wing lobby",
  "workType": "Cleaning",
  "priority": "High",
  "buildingId": "...",
  "unitId": null,
  "location": "A-Wing Lobby, Ground Floor",
  "scheduledDate": "2024-07-15",
  "scheduledTime": "09:00",
  "estimatedHours": 4,
  "estimatedCost": 5000,
  "beforePhotoBase64": "base64_encoded_image"
}
```

**Work Types:** Maintenance, Repair, Installation, Inspection, Cleaning, Other

**Priorities:** Low, Normal, High, Urgent

**Response:**
```json
{
  "success": true,
  "message": "Work order created successfully",
  "workOrderId": "...",
  "workOrderNumber": "WO2407-0001",
  "status": "Pending"
}
```

### Get Work Order

**GET** `/api/societies/{societyId}/vendors/work-orders/{workOrderId}`

### Update Work Order Status

**PATCH** `/api/societies/{societyId}/vendors/work-orders/{workOrderId}/status`

**Request Body:**
```json
{
  "status": "Completed",
  "notes": "Work completed successfully",
  "actualHours": 3,
  "actualCost": 4500,
  "materialCost": 500,
  "laborCost": 4000,
  "workDoneDescription": "Completed deep cleaning of lobby including floor polishing, glass cleaning...",
  "afterPhotoBase64": "base64_encoded_image"
}
```

**Valid Statuses:** Pending, Assigned, InProgress, OnHold, Completed, Cancelled, Verified

### Search Work Orders

**GET** `/api/societies/{societyId}/vendors/work-orders`

**Query Parameters:**
| Parameter | Type | Description |
|-----------|------|-------------|
| vendorId | Guid | Filter by vendor |
| status | string | Filter by status |
| workType | string | Filter by work type |
| priority | string | Filter by priority |
| buildingId | Guid | Filter by building |
| unitId | Guid | Filter by unit |
| fromDate | DateTime | Filter from date |
| toDate | DateTime | Filter to date |
| searchText | string | Search in title, work order number |
| page | integer | Page number |
| pageSize | integer | Items per page |

### Verify Work Order

**POST** `/api/societies/{societyId}/vendors/work-orders/{workOrderId}/verify`

**Request Body:**
```json
{
  "notes": "Verified. Quality of work is satisfactory."
}
```

---

## Renewal Reminders

### Get Pending Reminders

**GET** `/api/societies/{societyId}/vendors/reminders`

Returns pending renewal reminders for contracts and documents.

**Response:**
```json
[
  {
    "reminderId": "...",
    "vendorId": "...",
    "vendorName": "ABC Maintenance Services",
    "contractId": "...",
    "contractTitle": "Annual Housekeeping Services 2024",
    "reminderType": "ContractExpiry",
    "itemName": "Annual Housekeeping Services 2024",
    "expiryDate": "2024-12-31",
    "reminderDate": "2024-12-01",
    "daysBefore": 30,
    "daysUntilExpiry": 15,
    "isSent": true,
    "isAcknowledged": false,
    "status": "Sent"
  }
]
```

### Acknowledge Reminder

**POST** `/api/societies/{societyId}/vendors/reminders/{reminderId}/acknowledge`

**Request Body:**
```json
{
  "actionTaken": "Contract renewal discussions initiated with vendor"
}
```

### Get Expiring Items Dashboard

**GET** `/api/societies/{societyId}/vendors/expiring?daysThreshold=30`

Returns a summary of contracts and documents expiring within the specified days.

**Response:**
```json
{
  "expiringContracts": [...],
  "expiringDocuments": [...],
  "totalExpiringContracts": 5,
  "totalExpiringDocuments": 12,
  "contractsExpiringThisWeek": 1,
  "contractsExpiringThisMonth": 3,
  "documentsExpiringThisWeek": 2,
  "documentsExpiringThisMonth": 8
}
```

### Send Due Reminders

**POST** `/api/societies/{societyId}/vendors/reminders/send`

Manually triggers sending of due reminders via SMS and email.

---

## Dashboard & Statistics

### Get Vendor Dashboard

**GET** `/api/societies/{societyId}/vendors/dashboard`

Returns comprehensive vendor management dashboard.

**Response:**
```json
{
  "societyId": "...",
  "totalVendors": 45,
  "activeVendors": 40,
  "inactiveVendors": 3,
  "blacklistedVendors": 2,
  "pendingApprovalVendors": 0,
  "verifiedVendors": 38,
  "totalContracts": 60,
  "activeContracts": 35,
  "expiringContracts": 5,
  "expiredContracts": 10,
  "totalContractValue": 5000000,
  "totalWorkOrders": 500,
  "pendingWorkOrders": 15,
  "inProgressWorkOrders": 10,
  "completedWorkOrders": 450,
  "overdueWorkOrders": 5,
  "vendorsByCategory": {
    "Housekeeping": 15,
    "Security": 10,
    "Plumbing": 8,
    "Electrical": 7,
    "Landscaping": 5
  },
  "vendorsByStatus": {
    "Active": 40,
    "Inactive": 3,
    "Blacklisted": 2
  },
  "workOrdersByStatus": {...},
  "topRatedVendors": [...],
  "mostActiveVendors": [...],
  "upcomingExpirations": [...],
  "pendingReminders": [...],
  "generatedAt": "2024-07-15T10:30:00Z"
}
```

### Get Vendor Statistics

**GET** `/api/societies/{societyId}/vendors/{vendorId}/statistics`

Returns detailed statistics for a specific vendor.

**Response:**
```json
{
  "totalWorkOrders": 150,
  "completedWorkOrders": 145,
  "pendingWorkOrders": 5,
  "cancelledWorkOrders": 0,
  "completionRate": 96.7,
  "totalEarnings": 720000,
  "averageRating": 4.5,
  "totalRatings": 25,
  "fiveStarRatings": 18,
  "oneStarRatings": 0,
  "recommendationCount": 23,
  "recommendationRate": 92.0,
  "averageResponseTimeHours": 1.5,
  "averageCompletionTimeHours": 4.2,
  "totalContracts": 3,
  "activeContracts": 1
}
```

### Get Categories

**GET** `/api/societies/{societyId}/vendors/categories`

Returns vendor categories with sub-categories and vendor counts.

**Response:**
```json
[
  {
    "category": "Housekeeping",
    "subCategories": ["Deep Cleaning", "Daily Cleaning", "Specialized Cleaning"],
    "vendorCount": 15
  },
  {
    "category": "Plumbing",
    "subCategories": ["General Plumbing", "Drainage", "Water Tank Cleaning"],
    "vendorCount": 8
  }
]
```

---

## Vendor Categories

Common vendor categories include:
- **Housekeeping**: Daily cleaning, deep cleaning, carpet cleaning
- **Security**: Guard services, surveillance, access control
- **Plumbing**: Repairs, installations, drainage
- **Electrical**: Wiring, repairs, generator maintenance
- **Landscaping**: Garden maintenance, tree trimming
- **Pest Control**: Termite, rodent, mosquito control
- **Lift/Elevator**: Maintenance, repairs
- **Fire Safety**: Equipment maintenance, drills
- **HVAC**: AC maintenance, ventilation
- **Civil Work**: Painting, waterproofing, repairs
- **Waste Management**: Collection, disposal
- **IT Services**: Network, CCTV, intercom

---

## Error Responses

All endpoints return standard error responses:

```json
{
  "success": false,
  "message": "Error description",
  "errors": ["Detailed error 1", "Detailed error 2"]
}
```

**Common HTTP Status Codes:**
- 200: Success
- 201: Created
- 400: Bad Request
- 401: Unauthorized
- 404: Not Found
- 500: Internal Server Error

---

## Notes

1. **Vendor Code**: Automatically generated in format `VND{YY}{NNNN}` (e.g., VND240001)
2. **Contract Number**: Generated as `CTR{YY}{NNNN}`
3. **Work Order Number**: Generated as `WO{YYMM}-{NNNN}`
4. **Renewal Reminders**: Automatically scheduled based on vendor's `renewalReminderDays` setting
5. **Document Expiry**: System tracks document expiry and sends reminders
6. **Soft Delete**: Vendors are soft deleted and cannot be deleted if they have active contracts
7. **File Uploads**: All base64 files are uploaded to Azure Blob Storage
8. **Rating System**: 1-5 scale with multiple rating dimensions
