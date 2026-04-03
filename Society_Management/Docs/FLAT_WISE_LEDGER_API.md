# FLAT-WISE LEDGER API DOCUMENTATION

## Overview

The Flat-wise Ledger API provides comprehensive unit-wise accounting trail functionality for Society Management systems. It automatically creates ledger entries from bills, payments, and late fees while also supporting manual entries, adjustments, and financial reporting.

## Features

- **Automatic Entry Generation**: Auto-creates ledger entries from bills, payments, and late fees
- **Manual Entries**: Support for manual debit/credit entries with approval workflows
- **Adjustments**: Adjustment system with approval process for corrections
- **Balance Management**: Real-time balance calculation and reconciliation
- **Comprehensive Reporting**: Statements, summaries, and statistical reports
- **Bulk Operations**: Efficient bulk entry creation with error handling
- **Audit Trail**: Complete transaction history with reversals and reconciliation logs

## Authentication & Authorization

All endpoints require:
- **Authentication**: Bearer JWT token
- **Authorization**: Appropriate permissions (Ledger:ViewEntries, Ledger:CreateEntry, etc.)
- **Society Scope**: Most operations are scoped to user's society

## Base URL
```
https://api.societymanagement.com/api/ledger
```

---

## LEDGER ENTRY OPERATIONS

### 1. Create Manual Ledger Entry

**POST** `/entries`

Creates a manual ledger entry for a unit.

**Request Body:**
```json
{
    "unitId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "entryType": "Debit", // or "Credit"
    "amount": 1500.00,
    "description": "Manual adjustment for water connection",
    "referenceNumber": "ADJ-2024-001",
    "notes": "Additional charges for new water connection",
    "transactionDate": "2024-01-15T10:30:00Z",
    "requireApproval": false
}
```

**Response:**
```json
{
    "success": true,
    "message": "Ledger entry created successfully",
    "entry": {
        "ledgerId": "uuid",
        "unitId": "uuid",
        "unitNumber": "A-101",
        "transactionType": "Manual",
        "entryType": "Debit",
        "amount": 1500.00,
        "runningBalance": -2500.00,
        "description": "Manual adjustment for water connection",
        "mode": "Manual",
        "referenceNumber": "ADJ-2024-001",
        "notes": "Additional charges for new water connection",
        "transactionDate": "2024-01-15T10:30:00Z",
        "createdAt": "2024-01-15T10:30:00Z",
        "formattedAmount": "-1500.00",
        "timeAgo": "2 hours ago"
    }
}
```

**Required Permission:** `Ledger:CreateEntry`

---

### 2. Get Ledger Entry

**GET** `/entries/{ledgerId}`

Retrieves a specific ledger entry by ID.

**Response:**
```json
{
    "success": true,
    "message": "Ledger entry retrieved successfully",
    "entry": {
        "ledgerId": "uuid",
        "unitId": "uuid",
        "unitNumber": "A-101",
        "societyName": "Green Valley Apartments",
        "transactionType": "Bill",
        "entryType": "Debit",
        "amount": 2500.00,
        "runningBalance": -2500.00,
        "description": "Bill Generated - Maintenance",
        "mode": "Auto",
        "billId": "uuid",
        "referenceNumber": "BILL-2024-001",
        "notes": "Bill for period: Jan 2024",
        "transactionDate": "2024-01-01T00:00:00Z",
        "createdAt": "2024-01-01T06:00:00Z",
        "isReversed": false,
        "formattedAmount": "-2500.00",
        "timeAgo": "2 weeks ago",
        "transactionTypeDisplay": "Bill Generated"
    }
}
```

**Required Permission:** `Ledger:ViewEntry`

---

### 3. Search Ledger Entries

**POST** `/entries/search`

Search and filter ledger entries with pagination.

**Request Body:**
```json
{
    "unitId": "3fa85f64-5717-4562-b3fc-2c963f66afa6", // optional
    "societyId": "3fa85f64-5717-4562-b3fc-2c963f66afa6", // optional
    "transactionType": "Bill", // optional: Bill, Payment, LateFee, Adjustment, Manual
    "entryType": "Debit", // optional: Debit, Credit
    "mode": "Auto", // optional: Auto, Manual
    "minAmount": 100.00, // optional
    "maxAmount": 5000.00, // optional
    "fromDate": "2024-01-01T00:00:00Z", // optional
    "toDate": "2024-01-31T23:59:59Z", // optional
    "billId": "uuid", // optional
    "paymentId": "uuid", // optional
    "referenceNumber": "BILL-2024", // optional
    "searchText": "maintenance", // optional
    "includeReversed": false, // optional, default false
    "sortBy": "TransactionDate", // optional: TransactionDate, Amount, RunningBalance, etc.
    "sortDescending": true, // optional, default true
    "page": 1, // optional, default 1
    "pageSize": 20 // optional, default 20, max 100
}
```

**Response:**
```json
{
    "success": true,
    "message": "Retrieved 15 ledger entries",
    "entries": [
        // Array of ledger entry objects
    ],
    "page": 1,
    "pageSize": 20,
    "totalRecords": 45,
    "totalPages": 3
}
```

**Required Permission:** `Ledger:ViewEntries`

---

### 4. Get Unit Ledger

**POST** `/units/{unitId}/entries`

Get all ledger entries for a specific unit with filtering.

**Request Body:** Same as search entries (unitId will be set automatically)

**Response:** Same as search entries

**Required Permission:** `Ledger:ViewUnitEntries`

---

### 5. Reverse Ledger Entry

**POST** `/entries/{ledgerId}/reverse`

Reverses a ledger entry (creates opposite entry).

**Request Body:**
```json
"Correction for duplicate entry"
```

**Response:**
```json
{
    "success": true,
    "message": "Ledger entry reversed successfully",
    "entry": {
        // Reversal entry details
        "transactionType": "Reversal",
        "entryType": "Credit", // Opposite of original
        "description": "Reversal of: Bill Generated - Maintenance"
    }
}
```

**Required Permission:** `Ledger:ReverseEntry`

---

## ADJUSTMENT OPERATIONS

### 6. Create Adjustment

**POST** `/adjustments`

Creates a ledger adjustment (requires approval).

**Request Body:**
```json
{
    "unitId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "adjustmentType": "Credit", // or "Debit"
    "amount": 500.00,
    "reason": "Overcharge correction",
    "description": "Refund for incorrectly charged amount in previous bill",
    "adjustmentDate": "2024-01-15T10:30:00Z", // optional, defaults to now
    "requireApproval": true // optional, defaults to true
}
```

**Response:**
```json
{
    "success": true,
    "message": "Adjustment created and pending approval",
    "adjustment": {
        "adjustmentId": "uuid",
        "unitId": "uuid",
        "unitNumber": "A-101",
        "adjustmentType": "Credit",
        "amount": 500.00,
        "reason": "Overcharge correction",
        "description": "Refund for incorrectly charged amount in previous bill",
        "adjustmentDate": "2024-01-15T10:30:00Z",
        "status": "Pending",
        "createdAt": "2024-01-15T10:30:00Z",
        "createdByName": "John Admin",
        "formattedAmount": "+500.00",
        "timeAgo": "Just now"
    }
}
```

**Required Permission:** `Ledger:CreateAdjustment`

---

### 7. Approve/Reject Adjustment

**POST** `/adjustments/approve`

Approves or rejects a pending adjustment.

**Request Body:**
```json
{
    "adjustmentId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "action": "Approve", // or "Reject"
    "comments": "Approved after verification with resident" // optional
}
```

**Response:**
```json
{
    "success": true,
    "message": "Adjustment approved successfully",
    "adjustment": {
        "adjustmentId": "uuid",
        "status": "Approved",
        "approvedBy": "Jane Manager",
        "approvedAt": "2024-01-15T11:00:00Z"
        // ... other fields
    }
}
```

**Required Permission:** `Ledger:ApproveAdjustment`

---

### 8. Get Pending Adjustments

**GET** `/adjustments/pending?societyId={societyId}`

Retrieves all pending adjustments for approval.

**Response:**
```json
{
    "success": true,
    "message": "Retrieved 3 pending adjustments",
    "adjustments": [
        {
            "adjustmentId": "uuid",
            "unitId": "uuid",
            "unitNumber": "A-101",
            "adjustmentType": "Credit",
            "amount": 500.00,
            "reason": "Overcharge correction",
            "status": "Pending",
            "createdAt": "2024-01-15T10:30:00Z",
            "createdByName": "John Admin"
        }
        // ... more adjustments
    ]
}
```

**Required Permission:** `Ledger:ViewAdjustments`

---

## STATEMENTS AND REPORTS

### 9. Generate Unit Statement

**GET** `/units/{unitId}/statement?fromDate={fromDate}&toDate={toDate}`

Generates a comprehensive ledger statement for a unit.

**Query Parameters:**
- `fromDate`: Statement start date (required)
- `toDate`: Statement end date (required)
- Maximum period: 365 days

**Response:**
```json
{
    "unitId": "uuid",
    "unitNumber": "A-101",
    "societyName": "Green Valley Apartments",
    "ownerName": "John Doe",
    "statementDate": "2024-01-15T12:00:00Z",
    "fromDate": "2024-01-01T00:00:00Z",
    "toDate": "2024-01-31T23:59:59Z",
    "openingBalance": -1000.00,
    "closingBalance": -2500.00,
    "totalDebits": 3000.00,
    "totalCredits": 1500.00,
    "totalTransactions": 8,
    "transactions": [
        // Array of transaction objects for the period
    ],
    "summary": {
        "currentBalance": -2500.00,
        "totalDebits": 15000.00,
        "totalCredits": 12500.00,
        "billTransactions": 12,
        "paymentTransactions": 8,
        "recentTransactions": [
            // Last 5 transactions
        ],
        "monthlySummaries": [
            {
                "year": 2024,
                "month": 1,
                "monthName": "Jan 2024",
                "openingBalance": -1000.00,
                "closingBalance": -2500.00,
                "totalDebits": 3000.00,
                "totalCredits": 1500.00,
                "transactionCount": 8,
                "netMovement": -1500.00
            }
        ]
    }
}
```

**Required Permission:** `Ledger:ViewStatement`

---

### 10. Get Unit Summary

**GET** `/units/{unitId}/summary`

Gets comprehensive ledger summary with statistics for a unit.

**Response:**
```json
{
    "unitId": "uuid",
    "unitNumber": "A-101",
    "currentBalance": -2500.00,
    "totalDebits": 15000.00,
    "totalCredits": 12500.00,
    "totalTransactions": 20,
    "lastTransactionDate": "2024-01-15T10:30:00Z",
    "lastCalculatedAt": "2024-01-15T12:00:00Z",
    "billTransactions": 12,
    "paymentTransactions": 8,
    "lateFeeTransactions": 2,
    "adjustmentTransactions": 1,
    "manualTransactions": 3,
    "totalBillAmount": 15000.00,
    "totalPaymentAmount": 12000.00,
    "totalLateFeeAmount": 500.00,
    "totalAdjustmentAmount": -200.00,
    "totalManualAmount": 300.00,
    "balanceStatus": "Debit",
    "formattedBalance": "-2500.00",
    "recentTransactions": [
        // Last 5 transactions
    ],
    "monthlySummaries": [
        // Last 12 months data
    ]
}
```

**Required Permission:** `Ledger:ViewSummary`

---

### 11. Get Ledger Statistics

**GET** `/statistics?societyId={societyId}`

Gets overall ledger statistics and metrics.

**Response:**
```json
{
    "totalUnitsWithLedger": 150,
    "totalLedgerBalance": -125000.00,
    "totalDebitsThisMonth": 45000.00,
    "totalCreditsThisMonth": 38000.00,
    "totalTransactionsThisMonth": 320,
    "unreconciledUnits": 5,
    "pendingAdjustments": 3,
    "transactionsByType": {
        "Bill": 1200,
        "Payment": 980,
        "LateFee": 45,
        "Manual": 25,
        "Adjustment": 8
    },
    "amountsByType": {
        "Bill": 1500000.00,
        "Payment": 1200000.00,
        "LateFee": 15000.00,
        "Manual": 8000.00,
        "Adjustment": -2000.00
    },
    "monthlyBalancesByFloor": {
        "1": -25000.00,
        "2": -30000.00,
        "3": -35000.00,
        "4": -35000.00
    }
}
```

**Required Permission:** `Ledger:ViewStatistics`

---

## BALANCE OPERATIONS

### 12. Get Unit Balance

**GET** `/units/{unitId}/balance`

Gets current balance information with warnings.

**Response:**
```json
{
    "unitId": "uuid",
    "unitNumber": "A-101",
    "currentBalance": -2500.00,
    "pendingDebits": 500.00,
    "pendingCredits": 200.00,
    "availableBalance": -2800.00,
    "lastCalculated": "2024-01-15T12:00:00Z",
    "isReconciled": true,
    "warnings": [
        "Pending adjustments: 500.00 debits, 200.00 credits"
    ]
}
```

**Required Permission:** `Ledger:ViewBalance`

---

### 13. Recalculate Balance

**POST** `/units/{unitId}/balance/recalculate`

Recalculates and updates unit ledger balance.

**Response:**
```json
{
    "success": true,
    "message": "Balance recalculated successfully"
}
```

**Required Permission:** `Ledger:RecalculateBalance`

---

### 14. Reconcile Ledger

**POST** `/units/{unitId}/reconcile`

Performs ledger reconciliation and identifies discrepancies.

**Response:**
```json
{
    "unitId": "uuid",
    "calculatedBalance": -2500.00,
    "recordedBalance": -2500.00,
    "variance": 0.00,
    "isReconciled": true,
    "discrepancyReasons": [],
    "reconciliationDate": "2024-01-15T12:00:00Z"
}
```

**Required Permission:** `Ledger:ReconcileLedger`

---

## BULK OPERATIONS

### 15. Bulk Create Entries

**POST** `/entries/bulk`

Creates multiple ledger entries in a single operation.

**Request Body:**
```json
{
    "entries": [
        {
            "unitId": "uuid1",
            "entryType": "Debit",
            "amount": 100.00,
            "description": "Bulk entry 1"
        },
        {
            "unitId": "uuid2",
            "entryType": "Credit",
            "amount": 200.00,
            "description": "Bulk entry 2"
        }
    ],
    "continueOnError": true,
    "batchDescription": "Monthly maintenance adjustments"
}
```

**Response:**
```json
{
    "success": true,
    "message": "Processed 2 entries: 2 successful, 0 failed",
    "totalRequested": 2,
    "processedSuccessfully": 2,
    "failed": 0,
    "processingTime": "00:00:01.2345678",
    "results": [
        {
            "index": 0,
            "unitId": "uuid1",
            "success": true,
            "message": "Ledger entry created successfully",
            "ledgerId": "uuid"
        },
        {
            "index": 1,
            "unitId": "uuid2",
            "success": true,
            "message": "Ledger entry created successfully",
            "ledgerId": "uuid"
        }
    ]
}
```

**Limits:**
- Maximum 100 entries per request
- Batch processing with error handling

**Required Permission:** `Ledger:BulkCreateEntries`

---

## AUTO-GENERATION ENDPOINTS

### 16. Create Bill Ledger Entry

**POST** `/auto/bill/{billId}`

Triggers automatic ledger entry creation for a bill.

**Response:**
```json
{
    "success": true,
    "message": "Bill ledger entry created"
}
```

**Required Permission:** `Ledger:CreateAutoEntry`

---

### 17. Create Payment Ledger Entry

**POST** `/auto/payment/{paymentId}`

Triggers automatic ledger entry creation for a payment.

**Response:**
```json
{
    "success": true,
    "message": "Payment ledger entry created"
}
```

**Required Permission:** `Ledger:CreateAutoEntry`

---

### 18. Create Late Fee Ledger Entry

**POST** `/auto/latefee/{lateFeeHistoryId}`

Triggers automatic ledger entry creation for a late fee.

**Response:**
```json
{
    "success": true,
    "message": "Late fee ledger entry created"
}
```

**Required Permission:** `Ledger:CreateAutoEntry`

---

## UTILITY ENDPOINTS

### 19. Check Unit Has Entries

**GET** `/units/{unitId}/exists`

Checks if unit has any ledger entries.

**Response:**
```json
true
```

**Required Permission:** `Ledger:ViewEntries`

---

### 20. Get Current Balance (Simple)

**GET** `/units/{unitId}/balance/current`

Gets quick current balance as decimal value.

**Response:**
```json
-2500.00
```

**Required Permission:** `Ledger:ViewBalance`

---

## ERROR HANDLING

All endpoints return consistent error responses:

```json
{
    "success": false,
    "message": "Error description",
    "errors": [
        "Specific validation error messages"
    ]
}
```

**Common HTTP Status Codes:**
- `200 OK`: Successful operation
- `201 Created`: Resource created successfully
- `400 Bad Request`: Validation errors or invalid parameters
- `401 Unauthorized`: Authentication required
- `403 Forbidden`: Insufficient permissions
- `404 Not Found`: Resource not found
- `500 Internal Server Error`: Server error

---

## PERMISSIONS REFERENCE

| Permission | Description |
|------------|-------------|
| `Ledger:ViewEntries` | View ledger entries |
| `Ledger:ViewUnitEntries` | View specific unit's entries |
| `Ledger:CreateEntry` | Create manual entries |
| `Ledger:ReverseEntry` | Reverse entries |
| `Ledger:CreateAdjustment` | Create adjustments |
| `Ledger:ApproveAdjustment` | Approve/reject adjustments |
| `Ledger:ViewAdjustments` | View adjustments |
| `Ledger:ViewStatement` | Generate statements |
| `Ledger:ViewSummary` | View unit summaries |
| `Ledger:ViewStatistics` | View ledger statistics |
| `Ledger:ViewBalance` | View balance information |
| `Ledger:RecalculateBalance` | Recalculate balances |
| `Ledger:ReconcileLedger` | Perform reconciliation |
| `Ledger:BulkCreateEntries` | Bulk operations |
| `Ledger:CreateAutoEntry` | Auto-generation triggers |

---

## INTEGRATION NOTES

### Automatic Entry Generation

The system automatically creates ledger entries for:

1. **Bills**: When a bill is generated
   - Entry Type: Debit
   - Transaction Type: Bill
   - Mode: Auto
   - Reference: Bill Number

2. **Payments**: When payment is completed
   - Entry Type: Credit
   - Transaction Type: Payment
   - Mode: Auto
   - Reference: Payment/Transaction ID

3. **Late Fees**: When late fee is applied
   - Entry Type: Debit
   - Transaction Type: LateFee
   - Mode: Auto
   - Reference: Bill Number

### Background Processing

The `AutoLedgerGenerationService` runs every 5 minutes to:
- Process bills without ledger entries
- Process completed payments without ledger entries
- Process late fees without ledger entries
- Handle failed entry creations with retry logic

### Balance Calculation

- **Running Balance**: Calculated with each entry (Credits increase, Debits decrease)
- **Balance Snapshots**: Stored in `UnitLedgerBalance` for performance
- **Reconciliation**: Verifies calculated vs recorded balances
- **Recalculation**: Rebuilds balance from scratch when needed

---

## USAGE EXAMPLES

### Example 1: Create Manual Entry
```bash
curl -X POST "https://api.societymanagement.com/api/ledger/entries" \
  -H "Authorization: Bearer {token}" \
  -H "Content-Type: application/json" \
  -d '{
    "unitId": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
    "entryType": "Credit",
    "amount": 1000.00,
    "description": "Security deposit refund",
    "referenceNumber": "REF-001"
  }'
```

### Example 2: Get Unit Statement
```bash
curl -X GET "https://api.societymanagement.com/api/ledger/units/3fa85f64-5717-4562-b3fc-2c963f66afa6/statement?fromDate=2024-01-01&toDate=2024-01-31" \
  -H "Authorization: Bearer {token}"
```

### Example 3: Search Entries
```bash
curl -X POST "https://api.societymanagement.com/api/ledger/entries/search" \
  -H "Authorization: Bearer {token}" \
  -H "Content-Type: application/json" \
  -d '{
    "transactionType": "Payment",
    "fromDate": "2024-01-01T00:00:00Z",
    "toDate": "2024-01-31T23:59:59Z",
    "page": 1,
    "pageSize": 20
  }'
```

---

This comprehensive ledger system provides complete unit-wise accounting trails with automatic entry generation, manual entry capabilities, adjustment workflows, and detailed financial reporting - fulfilling all requirements for flat-wise ledger management in society management systems.