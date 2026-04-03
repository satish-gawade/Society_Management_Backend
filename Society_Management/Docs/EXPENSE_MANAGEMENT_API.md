# Expense Management API (OPA - Online Payments & Accounting)

## Overview
The Expense Management API provides comprehensive functionality for recording, tracking, and managing society expenses with invoice upload capabilities, vendor integration, and approval workflows. This system enables administrators to standardize expense tracking and maintain detailed financial records.

## Features
- ✅ Full CRUD operations for expense management
- ✅ Invoice file upload and document management 
- ✅ Vendor integration and tagging
- ✅ Expense category standardization
- ✅ Multi-level approval workflows
- ✅ Payment tracking and reconciliation
- ✅ Advanced search and filtering
- ✅ Expense analytics and reporting
- ✅ Integration with ledger system
- ✅ Bulk operations support
- ✅ Recurring expense processing
- ✅ Overdue expense monitoring

## Authentication & Authorization
All endpoints require authentication and proper permissions:
- `Expense:Create` - Create new expenses
- `Expense:View` - View expenses  
- `Expense:Update` - Update existing expenses
- `Expense:Delete` - Delete expenses
- `Expense:Approve` - Approve/reject expenses
- `Expense:UploadInvoice` - Upload invoice files
- `Expense:UploadAttachment` - Upload additional attachments
- `Expense:RecordPayment` - Record expense payments
- `Expense:ViewStats` - View statistics and analytics
- `Expense:PostToLedger` - Post expenses to ledger system
- `Expense:BulkUpdate` - Perform bulk operations

## Base URL
```
/api/Expenses
```

## Data Models

### CreateExpenseDto
```json
{
  "expenseCategoryId": "123e4567-e89b-12d3-a456-426614174000",
  "vendorId": "456e7890-e89b-12d3-a456-426614174001",
  "amount": 15000.00,
  "title": "Monthly Security Services",
  "description": "Security guard services for January 2024",
  "expenseDate": "2024-01-15T00:00:00Z",
  "paymentMethod": "Online Transfer",
  "referenceNumber": "TXN123456789",
  "invoiceNumber": "INV-2024-001",
  "invoiceDate": "2024-01-10T00:00:00Z",
  "vendorName": "SecureGuard Services",
  "vendorPhone": "+919876543210",
  "vendorEmail": "billing@secureguard.com",
  "taxRate": 18.0,
  "taxType": "GST",
  "taxNumber": "27AAFCS1234A1Z5",
  "department": "Security",
  "budgetCode": "SEC-2024",
  "isRecurring": true,
  "recurrencePattern": "Monthly",
  "nextRecurrenceDate": "2024-02-15T00:00:00Z",
  "priority": "High",
  "isUrgent": false,
  "dueDate": "2024-01-20T00:00:00Z",
  "notes": "Critical security service - ensure timely payment",
  "tags": "security,recurring,critical",
  "requiresApproval": true
}
```

### UpdateExpenseDto
```json
{
  "expenseId": "789e0123-e89b-12d3-a456-426614174002",
  "expenseCategoryId": "123e4567-e89b-12d3-a456-426614174000",
  "vendorId": "456e7890-e89b-12d3-a456-426614174001",
  "amount": 16000.00,
  "title": "Monthly Security Services (Updated)",
  "description": "Security guard services for January 2024 - Updated amount",
  "expenseDate": "2024-01-15T00:00:00Z",
  "paymentMethod": "Online Transfer",
  "referenceNumber": "TXN123456789",
  "invoiceNumber": "INV-2024-001-REV",
  "invoiceDate": "2024-01-10T00:00:00Z",
  "priority": "Critical",
  "requiresApproval": true
}
```

### ExpenseSearchDto
```json
{
  "searchTerm": "security",
  "expenseCategoryId": "123e4567-e89b-12d3-a456-426614174000",
  "vendorId": "456e7890-e89b-12d3-a456-426614174001",
  "status": "Approved",
  "paymentStatus": "Unpaid", 
  "priority": "High",
  "department": "Security",
  "minAmount": 1000.00,
  "maxAmount": 50000.00,
  "expenseFromDate": "2024-01-01T00:00:00Z",
  "expenseToDate": "2024-01-31T23:59:59Z",
  "requiresApproval": true,
  "isRecurring": false,
  "isUrgent": true,
  "hasInvoice": true,
  "isOverdue": false,
  "sortBy": "ExpenseDate",
  "sortDescending": true,
  "pageSize": 20,
  "pageNumber": 1
}
```

### ExpenseDto (Response)
```json
{
  "expenseId": "789e0123-e89b-12d3-a456-426614174002",
  "societyId": "456e7890-e89b-12d3-a456-426614174001",
  "expenseCategoryId": "123e4567-e89b-12d3-a456-426614174000",
  "expenseCategoryName": "Security Services",
  "expenseCategoryCode": "SECURITY",
  "vendorId": "456e7890-e89b-12d3-a456-426614174001",
  "vendorName": "SecureGuard Services",
  "vendorPhone": "+919876543210",
  "vendorEmail": "billing@secureguard.com",
  "amount": 15000.00,
  "title": "Monthly Security Services",
  "description": "Security guard services for January 2024",
  "expenseDate": "2024-01-15T00:00:00Z",
  "status": "Approved",
  "paymentMethod": "Online Transfer",
  "referenceNumber": "TXN123456789",
  "paymentStatus": "Unpaid",
  "paidAmount": 0.00,
  "paymentDate": null,
  "invoiceNumber": "INV-2024-001",
  "invoiceDate": "2024-01-10T00:00:00Z",
  "invoiceFileUrl": "https://storage.blob.core.windows.net/invoices/invoice_789e0123_20240115.pdf",
  "invoiceFileName": "Security_Invoice_Jan2024.pdf",
  "invoiceFileType": "pdf",
  "invoiceFileSize": 245760,
  "taxRate": 18.0,
  "taxAmount": 2700.00,
  "taxType": "GST",
  "taxNumber": "27AAFCS1234A1Z5",
  "requiresApproval": true,
  "approvedBy": "321e7890-e89b-12d3-a456-426614174003",
  "approvedByName": "John Administrator",
  "approvedAt": "2024-01-16T10:30:00Z",
  "department": "Security",
  "budgetCode": "SEC-2024",
  "isRecurring": true,
  "recurrencePattern": "Monthly",
  "nextRecurrenceDate": "2024-02-15T00:00:00Z",
  "priority": "High",
  "isUrgent": false,
  "dueDate": "2024-01-20T00:00:00Z",
  "isOverdue": false,
  "notes": "Critical security service - ensure timely payment",
  "tags": "security,recurring,critical",
  "isLedgerPosted": false,
  "outstandingAmount": 15000.00,
  "createdAt": "2024-01-15T08:00:00Z",
  "createdByName": "Finance Manager",
  "societyName": "Green Valley Apartments",
  "approvals": [
    {
      "expenseId": "789e0123-e89b-12d3-a456-426614174002",
      "action": "Approved",
      "notes": "Security service is essential for society safety",
      "approvalLevel": 1,
      "approvalRole": "Manager"
    }
  ],
  "attachments": [
    {
      "expenseAttachmentId": "attachment-id-1",
      "fileName": "security_contract.pdf",
      "fileUrl": "https://storage.blob.core.windows.net/attachments/contract.pdf",
      "attachmentType": "Contract",
      "description": "Annual security service contract"
    }
  ],
  "payments": []
}
```

## API Endpoints

### 1. Create Expense
**POST** `/api/Expenses`

Creates a new expense record with automatic approval workflow initiation.

**Request Body:** CreateExpenseDto

**Response:** `201 Created`
```json
{
  "success": true,
  "message": "Expense created successfully",
  "expense": {
    // Full expense details
  }
}
```

**Business Rules:**
- Expense category must be active and belong to the society
- Amount must be within category constraints (if defined)
- Vendor must exist if specified
- Tax amount is automatically calculated if tax rate is provided
- Approval workflow is initiated if required
- Recurring expenses generate future recurrence dates

### 2. Get Expense
**GET** `/api/Expenses/{expenseId}`

Retrieves a specific expense with all related information.

**Response:** `200 OK`
```json
{
  "success": true,
  "message": "Expense retrieved successfully", 
  "expense": {
    // Full expense details including approvals, attachments, and payments
  }
}
```

### 3. Update Expense
**PUT** `/api/Expenses/{expenseId}`

Updates an existing expense with business rule validation.

**Request Body:** UpdateExpenseDto

**Response:** `200 OK`
```json
{
  "success": true,
  "message": "Expense updated successfully",
  "expense": {
    // Updated expense details
  }
}
```

**Business Rules:**
- Cannot update paid expenses
- Cannot update expenses posted to ledger
- Approval status may be reset if expense requires approval
- Amount constraints from category are validated

### 4. Delete Expense
**DELETE** `/api/Expenses/{expenseId}`

Soft deletes an expense (sets isDeleted flag).

**Response:** `200 OK`
```json
{
  "success": true,
  "message": "Expense deleted successfully"
}
```

**Business Rules:**
- Cannot delete paid expenses
- Cannot delete expenses posted to ledger
- Only soft delete (preserves audit trail)

### 5. Search Expenses
**POST** `/api/Expenses/search`

Advanced search with comprehensive filtering and pagination.

**Request Body:** ExpenseSearchDto

**Response:** `200 OK`
```json
{
  "success": true,
  "message": "Expenses retrieved successfully",
  "expenses": [
    // Array of expense objects
  ],
  "totalCount": 145,
  "pageNumber": 1,
  "pageSize": 20,
  "totalPages": 8,
  "hasNextPage": true,
  "hasPreviousPage": false
}
```

**Search Capabilities:**
- Text search across title, description, vendor name, invoice number
- Filter by category, vendor, status, payment status, priority
- Date range filtering for expense date and payment date
- Amount range filtering
- Boolean filters for recurring, urgent, overdue expenses
- Flexible sorting options
- Pagination support

### 6. Get Society Expenses
**GET** `/api/Expenses?pageSize=20&pageNumber=1&status=Pending`

Retrieves expenses for the current user's society with basic filtering.

**Query Parameters:**
- `pageSize` (int): Items per page (default: 20)
- `pageNumber` (int): Page number (default: 1)
- `status` (string): Filter by expense status
- `paymentStatus` (string): Filter by payment status

**Response:** `200 OK`
```json
{
  "success": true,
  "expenses": [
    // Filtered expense array
  ],
  "totalCount": 45,
  // ... pagination info
}
```

## File Upload Operations

### 7. Upload Invoice
**POST** `/api/Expenses/{expenseId}/invoice`

Uploads an invoice file for an expense to blob storage.

**Request:** `multipart/form-data`
- `invoiceFile` (file): Invoice file (PDF, JPG, PNG, DOC, DOCX, XLS, XLSX)
- `invoiceNumber` (string, optional): Invoice number
- `invoiceDate` (datetime, optional): Invoice date
- `description` (string, optional): File description

**Response:** `200 OK`
```json
{
  "success": true,
  "message": "Invoice uploaded successfully",
  "fileUrl": "https://storage.blob.core.windows.net/invoices/invoice_789e0123_20240115.pdf",
  "fileName": "invoice_789e0123_20240115.pdf",
  "fileType": "pdf",
  "fileSize": 245760
}
```

**File Validation:**
- Maximum file size: 10MB
- Allowed types: JPG, JPEG, PNG, GIF, BMP, WEBP, PDF, DOC, DOCX, XLS, XLSX, TXT
- Files are stored in blob storage with unique naming
- Automatic content type detection

### 8. Upload Additional Attachment
**POST** `/api/Expenses/{expenseId}/attachments`

Uploads additional supporting documents for an expense.

**Request:** `multipart/form-data`
- `attachmentFile` (file): Attachment file
- `attachmentType` (string): Type (Receipt, Quote, Contract, etc.)
- `description` (string, optional): File description

**Response:** `200 OK`
```json
{
  "success": true,
  "message": "Attachment uploaded successfully",
  "fileUrl": "https://storage.blob.core.windows.net/attachments/contract.pdf",
  "attachmentId": "attachment-guid"
}
```

## Approval Workflow

### 9. Approve/Reject Expense
**POST** `/api/Expenses/approve`

Processes expense approval or rejection with multi-level workflow support.

**Request Body:**
```json
{
  "expenseId": "789e0123-e89b-12d3-a456-426614174002",
  "action": "Approve",
  "notes": "Security service is essential for society safety",
  "approvalLevel": 1,
  "approvalRole": "Manager"
}
```

**Response:** `200 OK`
```json
{
  "success": true,
  "message": "Expense approved successfully",
  "expense": {
    // Updated expense with approval status
  }
}
```

**Workflow Features:**
- Multi-level approval support
- Role-based approval routing
- Approval history tracking
- Automatic status updates
- Notification triggers (extensible)

### 10. Get Pending Approvals
**GET** `/api/Expenses/pending-approvals`

Retrieves expenses pending approval for the current user.

**Response:** `200 OK`
```json
[
  {
    "expenseId": "789e0123-e89b-12d3-a456-426614174002",
    "title": "Monthly Security Services",
    "amount": 15000.00,
    "expenseDate": "2024-01-15T00:00:00Z",
    "priority": "High",
    "isUrgent": false,
    "vendorName": "SecureGuard Services",
    "hasInvoice": true
  }
]
```

## Payment Operations

### 11. Record Payment
**POST** `/api/Expenses/payments`

Records a payment transaction for an expense.

**Request Body:**
```json
{
  "expenseId": "789e0123-e89b-12d3-a456-426614174002",
  "amount": 15000.00,
  "paymentDate": "2024-01-18T00:00:00Z",
  "paymentMethod": "Online Transfer",
  "referenceNumber": "TXN987654321",
  "notes": "Payment processed via NEFT",
  "bankName": "State Bank of India",
  "transactionId": "SBI123456789"
}
```

**Response:** `200 OK`
```json
{
  "success": true,
  "message": "Payment recorded successfully",
  "expense": {
    // Updated expense with payment information
  }
}
```

**Payment Features:**
- Multiple payment methods support
- Partial payment tracking
- Payment receipt upload capability
- Bank transaction details
- Cheque payment tracking with clearing dates
- Automatic outstanding amount calculation

## Statistics and Analytics

### 12. Get Expense Statistics
**GET** `/api/Expenses/statistics?fromDate=2024-01-01&toDate=2024-12-31`

Retrieves comprehensive expense analytics and statistics.

**Query Parameters:**
- `fromDate` (datetime, optional): Statistics from date
- `toDate` (datetime, optional): Statistics to date
- `societyId` (guid, optional): Society filter (admin only)

**Response:** `200 OK`
```json
{
  "success": true,
  "statistics": {
    "totalExpenses": 248,
    "pendingExpenses": 12,
    "approvedExpenses": 186,
    "rejectedExpenses": 8,
    "paidExpenses": 175,
    "overdueExpenses": 15,
    "totalAmount": 2450000.00,
    "paidAmount": 2100000.00,
    "outstandingAmount": 350000.00,
    "monthlyAverage": 204166.67,
    "categoryBreakdown": [
      {
        "expenseCategoryId": "123e4567-e89b-12d3-a456-426614174000",
        "categoryName": "Security Services",
        "count": 24,
        "totalAmount": 360000.00,
        "percentage": 14.69
      }
    ],
    "vendorBreakdown": [
      {
        "vendorId": "456e7890-e89b-12d3-a456-426614174001",
        "vendorName": "SecureGuard Services",
        "count": 12,
        "totalAmount": 180000.00,
        "percentage": 7.35
      }
    ],
    "monthlyTrend": [
      {
        "year": 2024,
        "month": 1,
        "monthName": "January",
        "count": 25,
        "totalAmount": 187500.00
      }
    ]
  }
}
```

### 13. Get Overdue Expenses
**GET** `/api/Expenses/overdue`

Retrieves expenses that are past their due date and unpaid.

**Response:** `200 OK`
```json
[
  {
    "expenseId": "789e0123-e89b-12d3-a456-426614174002",
    "title": "Elevator Maintenance",
    "amount": 25000.00,
    "dueDate": "2024-01-10T00:00:00Z",
    "isOverdue": true,
    "outstandingAmount": 25000.00,
    "vendorName": "Otis Elevator Company",
    "priority": "High"
  }
]
```

## Bulk Operations

### 14. Bulk Operations
**POST** `/api/Expenses/bulk`

Performs bulk operations on multiple expenses simultaneously.

**Request Body:**
```json
{
  "expenseIds": [
    "789e0123-e89b-12d3-a456-426614174002",
    "456e7890-e89b-12d3-a456-426614174003"
  ],
  "operationType": "approve",
  "status": "Approved",
  "priority": "High",
  "notes": "Bulk approval for essential services",
  "reason": "End of month approval batch"
}
```

**Supported Operations:**
- `approve` - Bulk approve expenses
- `reject` - Bulk reject expenses  
- `delete` - Bulk delete expenses
- `update_status` - Update expense status
- `update_priority` - Update expense priority

**Response:** `200 OK`
```json
{
  "success": true,
  "message": "Bulk operation completed. 2 out of 2 expenses processed successfully",
  "totalRequested": 2,
  "processedSuccessfully": 2,
  "failed": 0,
  "results": [
    {
      "expenseId": "789e0123-e89b-12d3-a456-426614174002",
      "success": true,
      "expenseTitle": "Monthly Security Services"
    }
  ]
}
```

## Integration Operations

### 15. Post Expense to Ledger
**POST** `/api/Expenses/{expenseId}/post-to-ledger`

Posts an approved expense to the society ledger system.

**Response:** `200 OK`
```json
{
  "success": true,
  "message": "Expense posted to ledger successfully"
}
```

**Integration Features:**
- Automatic ledger entry creation
- Expense category mapping
- Audit trail maintenance
- Prevents duplicate posting
- Reversible through ledger system

### 16. Process Recurring Expenses
**POST** `/api/Expenses/process-recurring`

Processes recurring expenses and creates new instances based on recurrence patterns.

**Response:** `200 OK`
```json
{
  "success": true,
  "message": "Recurring expenses processed successfully",
  "expenses": [
    // Array of newly created recurring expenses
  ]
}
```

**Recurrence Patterns:**
- Monthly
- Quarterly  
- Half-Yearly
- Yearly
- Custom intervals

## Utility Endpoints

### 17. Get Expense Priorities
**GET** `/api/Expenses/priorities`

Returns available priority options for expenses.

**Response:** `200 OK`
```json
[
  "Low",
  "Medium", 
  "High",
  "Critical"
]
```

### 18. Get Expense Statuses
**GET** `/api/Expenses/statuses`

Returns available status and payment method options.

**Response:** `200 OK`
```json
{
  "ExpenseStatus": ["Pending", "Approved", "Rejected", "Paid"],
  "PaymentStatus": ["Unpaid", "Partially Paid", "Paid", "Overdue"],
  "PaymentMethods": ["Cash", "Cheque", "Online Transfer", "UPI", "Card", "NEFT", "RTGS"]
}
```

## Error Handling

### Common Error Responses

**400 Bad Request - Validation Error**
```json
{
  "success": false,
  "message": "Amount cannot exceed the maximum allowed amount of ₹50,000.00"
}
```

**401 Unauthorized**
```json
{
  "success": false,
  "message": "Authentication required"
}
```

**403 Forbidden**
```json
{
  "success": false,
  "message": "Insufficient permissions for this operation"
}
```

**404 Not Found**
```json
{
  "success": false,
  "message": "Expense not found"
}
```

**413 Payload Too Large**
```json
{
  "success": false,
  "message": "File size cannot exceed 10MB"
}
```

**422 Unprocessable Entity**
```json
{
  "success": false,
  "message": "Invalid file type. Allowed types: JPG, PNG, PDF, DOC, DOCX, XLS, XLSX"
}
```

## Best Practices

### 1. Expense Creation
- Always specify expense category for proper categorization
- Include vendor information for better tracking
- Upload invoices immediately after expense creation
- Set appropriate priority and due dates
- Use tags for better searchability

### 2. File Management
- Upload invoices in PDF format when possible
- Keep file sizes reasonable (under 5MB preferred)
- Use descriptive file names
- Include invoice numbers and dates
- Upload supporting documents as attachments

### 3. Approval Workflow
- Define clear approval hierarchies
- Include meaningful approval notes
- Process approvals promptly to avoid delays
- Use bulk operations for efficiency
- Monitor pending approvals regularly

### 4. Payment Tracking
- Record payments promptly after processing
- Include complete transaction details
- Upload payment receipts when available
- Track partial payments accurately
- Maintain bank reconciliation records

### 5. Reporting and Analytics
- Review expense statistics regularly
- Monitor overdue expenses
- Analyze spending patterns by category
- Track vendor performance
- Use filters for targeted analysis

## Integration with Other Systems

### Expense Categories
The system integrates seamlessly with the Expense Categories CRUD system:
- Categories provide validation constraints
- Default amounts and approval requirements
- Usage statistics and reporting
- Category-wise expense analysis

### Vendor Management
Integration with vendor system provides:
- Vendor information auto-population
- Vendor performance tracking
- Payment history analysis
- Vendor contact management

### Ledger System
Expenses can be posted to the ledger system for:
- Financial reporting
- Society-level expense tracking
- Budget analysis
- Audit trails

### Document Storage
Files are stored in Azure Blob Storage with:
- Secure access controls
- Content type validation
- File size restrictions
- URL-based access with expiry

## Migration and Setup

### Initial Configuration
1. Ensure expense categories are configured
2. Set up vendor records
3. Configure approval workflows
4. Set up blob storage containers
5. Configure user permissions

### Data Import
For migrating existing expense data:
1. Map existing categories to new system
2. Import vendor information
3. Upload historical invoices
4. Set up recurring expense patterns
5. Configure approval hierarchies

This comprehensive API provides full lifecycle management of society expenses with robust file handling, approval workflows, and integration capabilities for complete financial management.