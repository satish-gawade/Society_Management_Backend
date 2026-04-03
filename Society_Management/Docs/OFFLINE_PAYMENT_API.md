# Offline Payment Entry API

## Overview

The Offline Payment API enables administrators to record cash, cheque, bank transfer, and UPI payments made outside the online payment gateway. It provides comprehensive features for:

- Recording offline payments against bills
- Tracking cheque clearance lifecycle
- Automatic ledger reconciliation
- Bulk payment processing
- Daily collection summaries and statistics

## Features

### Payment Methods Supported
- **Cash**: Direct cash collection with collector details
- **Cheque**: Full cheque lifecycle tracking (received → cleared/bounced)
- **Bank Transfer**: Manual bank transfer recording with transaction IDs
- **UPI**: UPI payment recording with transaction references

### Key Capabilities
- Automatic posting to unit ledger
- Optional receipt generation
- Cheque bounce tracking (with multiple bounce support)
- Ledger reconciliation with discrepancy detection
- Bulk payment recording for multiple bills
- Comprehensive payment statistics and reporting

---

## API Endpoints

### 1. Record Offline Payment
Records a new offline payment against a bill.

**Endpoint:** `POST /api/OfflinePayments`

**Authorization:** `SocietyAdmin` policy

**Request Body:**
```json
{
  "billId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "unitId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "amount": 5000.00,
  "paymentDate": "2025-01-15",
  "paymentMethod": "Cash",
  "payerName": "John Doe",
  "payerPhone": "9876543210",
  "collectedBy": "Admin Name",
  "collectorsRemarks": "Collected at society office",
  "generateReceipt": true,
  "postToLedger": true
}
```

**Payment Method Specific Fields:**

For **Cheque**:
```json
{
  "paymentMethod": "Cheque",
  "chequeNumber": "123456",
  "chequeDate": "2025-01-15",
  "bankName": "HDFC Bank",
  "branchName": "Andheri West",
  "accountNumber": "1234567890",
  "ifscCode": "HDFC0001234"
}
```

For **Bank Transfer**:
```json
{
  "paymentMethod": "BankTransfer",
  "transactionId": "TXN123456789",
  "bankName": "ICICI Bank",
  "accountNumber": "9876543210",
  "ifscCode": "ICIC0001234"
}
```

For **UPI**:
```json
{
  "paymentMethod": "UPI",
  "upiId": "user@paytm",
  "upiTransactionId": "UPI123456789"
}
```

**Response (201 Created):**
```json
{
  "success": true,
  "message": "Offline payment recorded successfully",
  "offlinePaymentId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "receiptNumber": "RCP-2025-001234",
  "payment": {
    "offlinePaymentId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "billId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "unitId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "societyId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "amount": 5000.00,
    "paymentDate": "2025-01-15",
    "paymentMethod": "Cash",
    "status": "Completed",
    "isPostedToLedger": true,
    "ledgerEntryId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "receiptId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "receiptNumber": "RCP-2025-001234"
  }
}
```

---

### 2. Get Payment by ID
Retrieves details of a specific offline payment.

**Endpoint:** `GET /api/OfflinePayments/{id}`

**Authorization:** `SocietyScope` policy

**Response (200 OK):**
```json
{
  "offlinePaymentId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "billId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "billNumber": "BILL-2025-001",
  "unitId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "unitNumber": "A-101",
  "buildingName": "Tower A",
  "societyId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "societyName": "Green Valley Society",
  "amount": 5000.00,
  "paymentDate": "2025-01-15",
  "paymentMethod": "Cash",
  "status": "Completed",
  "collectedBy": "Admin Name",
  "collectorsRemarks": "Collected at society office",
  "payerName": "John Doe",
  "payerPhone": "9876543210",
  "receiptId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "receiptNumber": "RCP-2025-001234",
  "receiptUrl": "https://blob.storage/receipts/receipt.pdf",
  "isPostedToLedger": true,
  "ledgerEntryId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "ledgerPostedAt": "2025-01-15T10:30:00Z",
  "isVoided": false,
  "createdAt": "2025-01-15T10:30:00Z",
  "createdBy": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "createdByName": "Admin User",
  "billAmount": 5000.00,
  "billTotalAmount": 5250.00,
  "billStatus": "Paid",
  "totalPaidOnBill": 5250.00,
  "outstandingOnBill": 0.00
}
```

---

### 3. Update Offline Payment
Updates an existing offline payment (only for non-voided, non-ledger-posted payments).

**Endpoint:** `PUT /api/OfflinePayments/{id}`

**Authorization:** `SocietyAdmin` policy

**Request Body:**
```json
{
  "paymentDate": "2025-01-16",
  "collectedBy": "Updated Admin Name",
  "collectorsRemarks": "Updated remarks",
  "chequeDate": "2025-01-16",
  "bankName": "Updated Bank",
  "branchName": "Updated Branch"
}
```

**Response (200 OK):**
```json
{
  "success": true,
  "message": "Offline payment updated successfully",
  "payment": { /* Updated payment details */ }
}
```

---

### 4. Void Offline Payment
Voids an offline payment and reverses the ledger entry if applicable.

**Endpoint:** `POST /api/OfflinePayments/{id}/void`

**Authorization:** `SocietyAdmin` policy

**Request Body:**
```json
{
  "reason": "Cheque bounced - insufficient funds"
}
```

**Response (200 OK):**
```json
{
  "success": true,
  "message": "Offline payment voided successfully"
}
```

---

### 5. Search Offline Payments
Searches and filters offline payments with pagination.

**Endpoint:** `GET /api/OfflinePayments`

**Authorization:** `SocietyScope` policy

**Query Parameters:**
| Parameter | Type | Description |
|-----------|------|-------------|
| `SocietyId` | Guid? | Filter by society |
| `UnitId` | Guid? | Filter by unit |
| `BillId` | Guid? | Filter by bill |
| `PaymentMethod` | string? | Cash, Cheque, BankTransfer, UPI |
| `Status` | string? | Pending, Completed, Voided |
| `ChequeStatus` | string? | Received, Deposited, Cleared, Bounced |
| `FromDate` | DateTime? | Payment date from |
| `ToDate` | DateTime? | Payment date to |
| `IsPostedToLedger` | bool? | Filter by ledger posting status |
| `IsVoided` | bool? | Filter by void status |
| `CollectedBy` | string? | Filter by collector name |
| `ChequeNumber` | string? | Filter by cheque number |
| `BatchId` | string? | Filter by batch ID |
| `Page` | int | Page number (default: 1) |
| `PageSize` | int | Items per page (default: 20, max: 100) |
| `SortBy` | string? | Sort field |
| `SortDescending` | bool | Sort direction (default: true) |

**Response (200 OK):**
```json
{
  "items": [
    { /* Payment details */ }
  ],
  "totalCount": 150,
  "pageNumber": 1,
  "pageSize": 20,
  "totalPages": 8
}
```

---

### 6. Get Bill Payments
Gets all offline payments for a specific bill.

**Endpoint:** `GET /api/OfflinePayments/bill/{billId}`

**Authorization:** `SocietyScope` policy

**Response (200 OK):**
```json
{
  "billId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "totalPayments": 2,
  "payments": [
    { /* Payment details */ }
  ]
}
```

---

### 7. Record Bulk Payments
Records multiple offline payments in a single transaction.

**Endpoint:** `POST /api/OfflinePayments/bulk`

**Authorization:** `SocietyAdmin` policy

**Request Body:**
```json
{
  "payments": [
    {
      "billId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "unitId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "amount": 5000.00,
      "paymentDate": "2025-01-15",
      "paymentMethod": "Cash",
      "generateReceipt": true,
      "postToLedger": true
    },
    {
      "billId": "3fa85f64-5717-4562-b3fc-2c963f66afa7",
      "unitId": "3fa85f64-5717-4562-b3fc-2c963f66afa7",
      "amount": 4500.00,
      "paymentDate": "2025-01-15",
      "paymentMethod": "Cheque",
      "chequeNumber": "789012",
      "chequeDate": "2025-01-15",
      "bankName": "SBI"
    }
  ],
  "collectedBy": "Admin Name",
  "collectorsRemarks": "Monthly collection drive"
}
```

**Response (200 OK):**
```json
{
  "success": true,
  "message": "Bulk offline payments processed",
  "batchId": "BATCH-20250115-ABC123",
  "totalPayments": 2,
  "successfulPayments": 2,
  "failedPayments": 0,
  "totalAmount": 9500.00,
  "results": [
    {
      "billId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "success": true,
      "paymentId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "receiptNumber": "RCP-2025-001234"
    },
    {
      "billId": "3fa85f64-5717-4562-b3fc-2c963f66afa7",
      "success": true,
      "paymentId": "3fa85f64-5717-4562-b3fc-2c963f66afa7",
      "receiptNumber": "RCP-2025-001235"
    }
  ]
}
```

---

## Cheque Management Endpoints

### 8. Update Cheque Clearance
Updates the clearance status of a cheque payment.

**Endpoint:** `POST /api/OfflinePayments/cheque/clearance`

**Authorization:** `SocietyAdmin` policy

**Request Body:**
```json
{
  "offlinePaymentId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "chequeNumber": "123456",
  "newStatus": "Cleared",
  "clearedDate": "2025-01-20",
  "remarks": "Cheque cleared successfully",
  "postToLedger": true
}
```

**Cheque Status Values:**
| Status | Description |
|--------|-------------|
| `Received` | Cheque received from payer |
| `Deposited` | Cheque deposited to bank |
| `Cleared` | Cheque cleared/funds received |
| `Bounced` | Cheque returned unpaid |
| `Cancelled` | Cheque cancelled |

**For Bounced Cheques:**
```json
{
  "offlinePaymentId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "chequeNumber": "123456",
  "newStatus": "Bounced",
  "bounceReason": "Insufficient funds",
  "remarks": "Second bounce - will take legal action",
  "reverseLedger": true
}
```

**Response (200 OK):**
```json
{
  "success": true,
  "message": "Cheque status updated to Cleared",
  "offlinePaymentId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "previousStatus": "Deposited",
  "newStatus": "Cleared",
  "ledgerUpdated": true,
  "ledgerReversed": false,
  "bounceCount": 0
}
```

---

### 9. Get Pending Cheques
Gets all cheques pending clearance.

**Endpoint:** `GET /api/OfflinePayments/cheques/pending`

**Authorization:** `SocietyAdmin` policy

**Query Parameters:**
| Parameter | Type | Description |
|-----------|------|-------------|
| `societyId` | Guid? | Filter by society |
| `status` | string? | Received, Deposited |

**Response (200 OK):**
```json
{
  "pendingCheques": [
    {
      "offlinePaymentId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "chequeNumber": "123456",
      "chequeDate": "2025-01-15",
      "amount": 5000.00,
      "bankName": "HDFC Bank",
      "payerName": "John Doe",
      "unitNumber": "A-101",
      "chequeStatus": "Deposited",
      "daysDeposited": 3
    }
  ],
  "totalCount": 15,
  "totalAmount": 75000.00
}
```

---

## Ledger Integration Endpoints

### 10. Post Payment to Ledger
Manually posts an offline payment to the unit ledger.

**Endpoint:** `POST /api/OfflinePayments/{id}/post-to-ledger`

**Authorization:** `SocietyAdmin` policy

**Response (200 OK):**
```json
{
  "success": true,
  "message": "Payment posted to ledger successfully",
  "ledgerEntryId": "3fa85f64-5717-4562-b3fc-2c963f66afa6"
}
```

---

### 11. Reconcile Ledger
Reconciles offline payments with ledger entries to find discrepancies.

**Endpoint:** `POST /api/OfflinePayments/reconcile`

**Authorization:** `SocietyAdmin` policy

**Request Body:**
```json
{
  "societyId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "unitId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "fromDate": "2025-01-01",
  "toDate": "2025-01-31",
  "autoReconcile": true,
  "reconcileUnposted": true
}
```

**Response (200 OK):**
```json
{
  "success": true,
  "message": "Reconciliation completed",
  "totalPaymentsChecked": 50,
  "paymentsPosted": 45,
  "paymentsNotPosted": 3,
  "discrepanciesFound": 2,
  "autoReconciled": 3,
  "totalAmountPosted": 225000.00,
  "totalAmountNotPosted": 15000.00,
  "discrepancies": [
    {
      "offlinePaymentId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "paymentAmount": 5000.00,
      "ledgerAmount": 4500.00,
      "discrepancyType": "AmountMismatch",
      "difference": 500.00
    }
  ],
  "unpostedPayments": [
    {
      "offlinePaymentId": "3fa85f64-5717-4562-b3fc-2c963f66afa7",
      "amount": 5000.00,
      "paymentDate": "2025-01-15",
      "status": "Reconciled"
    }
  ],
  "reconciliationDate": "2025-01-31T15:30:00Z"
}
```

---

## Statistics Endpoints

### 12. Get Payment Statistics
Gets comprehensive statistics for offline payments.

**Endpoint:** `GET /api/OfflinePayments/statistics`

**Authorization:** `SocietyAdmin` policy

**Query Parameters:**
| Parameter | Type | Description |
|-----------|------|-------------|
| `societyId` | Guid? | Filter by society |
| `fromDate` | DateTime? | Period start date |
| `toDate` | DateTime? | Period end date |

**Response (200 OK):**
```json
{
  "periodStart": "2025-01-01",
  "periodEnd": "2025-01-31",
  "societyId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
  "societyName": "Green Valley Society",
  "totalPayments": 150,
  "totalAmount": 750000.00,
  "paymentsByMethod": {
    "Cash": { "count": 80, "amount": 400000.00 },
    "Cheque": { "count": 50, "amount": 250000.00 },
    "BankTransfer": { "count": 15, "amount": 75000.00 },
    "UPI": { "count": 5, "amount": 25000.00 }
  },
  "paymentsByStatus": {
    "Completed": { "count": 140, "amount": 700000.00 },
    "Pending": { "count": 8, "amount": 40000.00 },
    "Voided": { "count": 2, "amount": 10000.00 }
  },
  "chequeStatistics": {
    "totalCheques": 50,
    "received": 5,
    "deposited": 10,
    "cleared": 32,
    "bounced": 3,
    "bounceRate": 6.0,
    "pendingClearanceAmount": 75000.00
  },
  "ledgerStatistics": {
    "postedToLedger": 140,
    "notPostedToLedger": 10,
    "postedAmount": 700000.00,
    "unpostedAmount": 50000.00
  },
  "voidedPayments": {
    "count": 2,
    "amount": 10000.00
  },
  "dailyCollections": [
    {
      "date": "2025-01-15",
      "cashAmount": 25000.00,
      "chequeAmount": 15000.00,
      "bankTransferAmount": 5000.00,
      "upiAmount": 2500.00,
      "totalAmount": 47500.00,
      "paymentCount": 10
    }
  ],
  "topCollectors": [
    {
      "name": "Admin User",
      "paymentCount": 50,
      "totalAmount": 250000.00
    }
  ]
}
```

---

## Utility Endpoints

### 13. Get Payment Methods
Gets available payment methods.

**Endpoint:** `GET /api/OfflinePayments/methods`

**Authorization:** `SocietyScope` policy

**Response (200 OK):**
```json
{
  "methods": [
    { "code": "Cash", "name": "Cash", "requiresBankDetails": false },
    { "code": "Cheque", "name": "Cheque", "requiresBankDetails": true },
    { "code": "BankTransfer", "name": "Bank Transfer", "requiresBankDetails": true },
    { "code": "UPI", "name": "UPI", "requiresBankDetails": false }
  ]
}
```

---

### 14. Get Cheque Statuses
Gets available cheque status values.

**Endpoint:** `GET /api/OfflinePayments/cheque/statuses`

**Authorization:** `SocietyScope` policy

**Response (200 OK):**
```json
{
  "statuses": [
    { "code": "Received", "name": "Received", "description": "Cheque received from payer" },
    { "code": "Deposited", "name": "Deposited", "description": "Cheque deposited to bank" },
    { "code": "Cleared", "name": "Cleared", "description": "Funds credited to account" },
    { "code": "Bounced", "name": "Bounced", "description": "Cheque returned unpaid" },
    { "code": "Cancelled", "name": "Cancelled", "description": "Cheque cancelled" }
  ]
}
```

---

## Data Models

### OfflinePayment Entity
```csharp
public class OfflinePayment
{
    public Guid OfflinePaymentId { get; set; }
    public Guid BillId { get; set; }
    public Guid UnitId { get; set; }
    public Guid SocietyId { get; set; }
    public decimal Amount { get; set; }
    public DateTime PaymentDate { get; set; }
    public string PaymentMethod { get; set; } // Cash, Cheque, BankTransfer, UPI
    public string Status { get; set; } // Pending, Completed, Voided
    
    // Cheque specific
    public string? ChequeNumber { get; set; }
    public DateTime? ChequeDate { get; set; }
    public string? ChequeStatus { get; set; }
    public string? BankName { get; set; }
    public string? BranchName { get; set; }
    public string? AccountNumber { get; set; }
    public string? IfscCode { get; set; }
    
    // UPI specific
    public string? UpiId { get; set; }
    public string? UpiTransactionId { get; set; }
    
    // Bank Transfer specific
    public string? TransactionId { get; set; }
    
    // Collection details
    public string? CollectedBy { get; set; }
    public string? CollectorsRemarks { get; set; }
    public string? PayerName { get; set; }
    public string? PayerPhone { get; set; }
    
    // Ledger integration
    public bool IsPostedToLedger { get; set; }
    public Guid? LedgerEntryId { get; set; }
    public DateTime? LedgerPostedAt { get; set; }
    
    // Receipt
    public Guid? ReceiptId { get; set; }
    
    // Void tracking
    public bool IsVoided { get; set; }
    public DateTime? VoidedAt { get; set; }
    public Guid? VoidedBy { get; set; }
    public string? VoidReason { get; set; }
    
    // Bulk processing
    public string? BatchId { get; set; }
    
    // Audit
    public DateTime CreatedAt { get; set; }
    public Guid CreatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public Guid? UpdatedBy { get; set; }
}
```

### ChequeTracking Entity
```csharp
public class ChequeTracking
{
    public Guid ChequeTrackingId { get; set; }
    public Guid OfflinePaymentId { get; set; }
    public string ChequeNumber { get; set; }
    public string Status { get; set; }
    public DateTime StatusDate { get; set; }
    public DateTime? ClearedAt { get; set; }
    public DateTime? BouncedAt { get; set; }
    public string? BounceReason { get; set; }
    public int BounceCount { get; set; }
    public string? Remarks { get; set; }
    public Guid UpdatedBy { get; set; }
    public DateTime UpdatedAt { get; set; }
}
```

### DailyCollectionSummary Entity
```csharp
public class DailyCollectionSummary
{
    public Guid DailyCollectionSummaryId { get; set; }
    public Guid SocietyId { get; set; }
    public DateTime CollectionDate { get; set; }
    public decimal CashAmount { get; set; }
    public decimal ChequeAmount { get; set; }
    public decimal BankTransferAmount { get; set; }
    public decimal UpiAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public int CashCount { get; set; }
    public int ChequeCount { get; set; }
    public int BankTransferCount { get; set; }
    public int UpiCount { get; set; }
    public int TotalCount { get; set; }
    public DateTime GeneratedAt { get; set; }
}
```

---

## Workflow Examples

### Cash Payment Workflow
1. Admin records cash payment → Payment created with status "Completed"
2. If `postToLedger: true` → Automatic credit entry in unit ledger
3. If `generateReceipt: true` → Receipt generated and linked

### Cheque Payment Workflow
1. Admin records cheque payment → Payment created with cheque status "Received"
2. Admin deposits cheque → Update status to "Deposited"
3. Bank clears cheque → Update status to "Cleared", post to ledger
4. OR cheque bounces → Update status to "Bounced", reverse ledger if posted

### Ledger Reconciliation Workflow
1. Admin triggers reconciliation for a period
2. System compares offline payments with ledger entries
3. Finds unposted payments and discrepancies
4. If `autoReconcile: true` → Posts unposted payments to ledger
5. Reports discrepancies for manual review

---

## Error Responses

### 400 Bad Request
```json
{
  "success": false,
  "message": "Payment date cannot be in the future",
  "errors": ["paymentDate: Must be today or a past date"]
}
```

### 404 Not Found
```json
{
  "success": false,
  "message": "Offline payment not found"
}
```

### 409 Conflict
```json
{
  "success": false,
  "message": "Cannot void payment: already posted to ledger and reconciled"
}
```

---

## Best Practices

1. **Always use bulk endpoint for multiple payments** - More efficient and provides transaction integrity
2. **Post cheques to ledger only after clearance** - Prevents discrepancies from bounced cheques
3. **Run periodic reconciliation** - Identifies and fixes ledger discrepancies
4. **Track cheque bounce counts** - Helps identify problematic payers
5. **Generate receipts for all payments** - Provides audit trail and resident proof
6. **Use batch IDs for bulk operations** - Enables easy tracking and reversal if needed

---

## Integration Points

- **Unit Ledger**: All completed payments are posted as credit entries
- **Receipt System**: Optional receipt generation with PDF storage
- **Bill System**: Payments reduce outstanding bill amounts
- **Society Ledger**: Aggregated in society-level financial reports
