# Society-Level Ledger API Documentation

## Overview
The Society Ledger API provides comprehensive financial reporting and analytics at the society level. It aggregates individual unit ledger data to provide insights into overall financial performance, collection efficiency, risk analysis, and detailed financial reporting.

## Base URL
All endpoints are relative to: `/api/SocietyLedger`

## Authentication
All endpoints require valid JWT authentication with appropriate society-level permissions.

### Required Permissions by Endpoint Category
- **Financial Reports & Statistics**: Admin, Manager, Accountant, Viewer
- **Detailed Analysis & Risk**: Admin, Manager, Accountant  
- **Export Functions**: Admin, Manager, Accountant
- **Collection Analysis**: Admin, Manager, Accountant

---

## Endpoints

### 1. Society Ledger Summary and Aggregation

#### 1.1 Get Society Ledger Summary
**POST** `/api/SocietyLedger/{societyId}/summary`

Get aggregated society ledger summary with flexible filtering and grouping options.

**Parameters:**
- `societyId` (path, required): Society ID to get ledger summary for

**Request Body (SocietyLedgerSearchDto):**
```json
{
  "fromDate": "2024-01-01T00:00:00Z",
  "toDate": "2024-12-31T23:59:59Z",
  "groupBy": "month",
  "transactionTypes": ["Bill", "Payment", "LateFee"],
  "entryTypes": ["Debit", "Credit"],
  "buildingId": "guid-value",
  "wingId": "guid-value",
  "floors": [1, 2, 3],
  "unitTypes": ["1BHK", "2BHK"],
  "occupancyStatuses": ["Occupied", "Vacant"],
  "minAmount": 1000,
  "maxAmount": 50000,
  "includeReversed": false,
  "sortDescending": true,
  "page": 1,
  "pageSize": 20
}
```

**Group By Options:**
- `"day"` - Daily aggregation
- `"week"` - Weekly aggregation  
- `"month"` - Monthly aggregation (default)
- `"quarter"` - Quarterly aggregation
- `"year"` - Yearly aggregation
- `"unit"` - Per unit aggregation
- `"building"` - Per building aggregation
- `"wing"` - Per wing aggregation
- `"floor"` - Per floor aggregation
- `"transactiontype"` - Per transaction type aggregation

**Response (SocietyLedgerResponseDto):**
```json
{
  "success": true,
  "message": "Retrieved 12 ledger summaries",
  "summaries": [
    {
      "groupKey": "2024-01",
      "groupName": "Jan 2024",
      "periodStart": "2024-01-01T00:00:00Z",
      "periodEnd": "2024-01-31T23:59:59Z",
      "totalDebits": 150000.00,
      "totalCredits": 142000.00,
      "netAmount": -8000.00,
      "totalTransactions": 245,
      "debitTransactions": 125,
      "creditTransactions": 120,
      "formattedNetAmount": "$-8,000.00",
      "collectionEfficiency": 94.67,
      "totalUnits": 50,
      "unitsWithTransactions": 48,
      "amountsByTransactionType": {
        "Bill": 120000.00,
        "Payment": 142000.00,
        "LateFee": 30000.00
      },
      "countsByTransactionType": {
        "Bill": 50,
        "Payment": 120,
        "LateFee": 75
      }
    }
  ],
  "page": 1,
  "pageSize": 20,
  "totalRecords": 12,
  "totalPages": 1
}
```

#### 1.2 Get Unit Ledger Aggregates
**POST** `/api/SocietyLedger/{societyId}/units/aggregates`

Get unit-level ledger aggregates for detailed analysis across all units in a society.

**Parameters:**
- `societyId` (path, required): Society ID to get unit aggregates for

**Request Body:** Same as Society Ledger Summary

**Response:**
```json
{
  "success": true,
  "message": "Retrieved 50 unit aggregates",
  "unitAggregates": [
    {
      "unitId": "guid-value",
      "unitNumber": "A101",
      "unitAddress": "Unit A101, Wing A, Building 1",
      "buildingName": "Building 1",
      "wingName": "Wing A",
      "ownerName": "John Doe",
      "occupancyStatus": "Occupied",
      "periodDebits": 12000.00,
      "periodCredits": 11500.00,
      "periodNet": -500.00,
      "closingBalance": -1500.00,
      "totalTransactions": 8,
      "transactionCounts": {
        "Bill": 3,
        "Payment": 4,
        "LateFee": 1
      },
      "transactionAmounts": {
        "Bill": 9000.00,
        "Payment": 11500.00,
        "LateFee": 3000.00
      }
    }
  ],
  "page": 1,
  "pageSize": 20,
  "totalRecords": 50,
  "totalPages": 3
}
```

#### 1.3 Bulk Analyze Units
**POST** `/api/SocietyLedger/bulk-analysis`

Perform bulk analysis of units based on specified criteria across multiple societies or filtered unit sets.

**Request Body (BulkLedgerAnalysisDto):**
```json
{
  "societyIds": ["guid1", "guid2"],
  "analysisType": "OutstandingAnalysis",
  "filters": {
    "minOutstanding": 5000,
    "maxOutstanding": 50000,
    "occupancyStatuses": ["Occupied"],
    "buildingIds": ["guid1", "guid2"]
  },
  "includeTrends": true,
  "includeRiskScoring": true
}
```

### 2. Financial Reports

#### 2.1 Generate Financial Report
**GET** `/api/SocietyLedger/{societyId}/financial-report`

Generate comprehensive financial report for a society over a specified period.

**Parameters:**
- `societyId` (path, required): Society ID to generate report for
- `fromDate` (query, required): Report start date (YYYY-MM-DD)
- `toDate` (query, required): Report end date (YYYY-MM-DD)

**Constraints:**
- Maximum report period: 365 days
- `fromDate` must be before `toDate`

**Response (SocietyFinancialReportDto):**
```json
{
  "societyId": "guid-value",
  "societyName": "Green Valley Apartments",
  "reportDate": "2024-03-15T10:30:00Z",
  "fromDate": "2024-01-01T00:00:00Z",
  "toDate": "2024-03-31T23:59:59Z",
  "reportPeriod": "Jan 01, 2024 - Mar 31, 2024",
  "totalDebits": 450000.00,
  "totalCredits": 425000.00,
  "netCashFlow": -25000.00,
  "formattedTotalDebits": "$450,000.00",
  "formattedTotalCredits": "$425,000.00",
  "formattedNetCashFlow": "$-25,000.00",
  "totalOutstanding": 75000.00,
  "formattedTotalOutstanding": "$75,000.00",
  "collectionRate": 94.44,
  "totalUnits": 100,
  "activeUnits": 98,
  "occupiedUnits": 85,
  "unitsInDebit": 25,
  "unitsInCredit": 3,
  "averageOutstandingPerUnit": 750.00,
  "transactionAnalysis": {
    "Bill": {
      "transactionType": "Bill",
      "totalAmount": 360000.00,
      "transactionCount": 300,
      "averageAmount": 1200.00,
      "percentageOfTotal": 80.00,
      "monthlyAverage": 120000.00,
      "formattedTotalAmount": "$360,000.00"
    },
    "Payment": {
      "transactionType": "Payment", 
      "totalAmount": 425000.00,
      "transactionCount": 255,
      "averageAmount": 1666.67,
      "percentageOfTotal": 94.44,
      "monthlyAverage": 141666.67,
      "formattedTotalAmount": "$425,000.00"
    }
  },
  "monthlyTrends": [...],
  "buildingBreakdown": [...],
  "topPayingUnits": [...],
  "highestOutstandingUnits": [...],
  "collectionTrends": [...]
}
```

#### 2.2 Generate Cash Flow Statement
**GET** `/api/SocietyLedger/{societyId}/cash-flow-statement`

Generate cash flow statement showing inflows, outflows, and outstanding analysis.

**Parameters:**
- `societyId` (path, required): Society ID to generate statement for
- `fromDate` (query, required): Statement start date
- `toDate` (query, required): Statement end date

**Response (CashFlowStatementDto):**
```json
{
  "societyId": "guid-value",
  "societyName": "Green Valley Apartments",
  "fromDate": "2024-01-01T00:00:00Z",
  "toDate": "2024-03-31T23:59:59Z",
  "maintenanceFeeReceived": 380000.00,
  "lateFeeReceived": 25000.00,
  "otherIncome": 20000.00,
  "totalInflows": 425000.00,
  "outstandingAtStart": 50000.00,
  "newChargesDuringPeriod": 450000.00,
  "collectionsDuringPeriod": 425000.00,
  "outstandingAtEnd": 75000.00,
  "collectionEfficiencyRatio": 94.44,
  "outstandingToChargesRatio": 16.67,
  "averageCollectionPeriod": 28.5,
  "monthlyBreakdown": [
    {
      "year": 2024,
      "month": 1,
      "monthName": "Jan 2024",
      "charges": 150000.00,
      "collections": 145000.00,
      "netCashFlow": -5000.00,
      "endingOutstanding": 55000.00
    }
  ]
}
```

#### 2.3 Get Society Ledger Statistics
**GET** `/api/SocietyLedger/{societyId}/statistics`

Get comprehensive ledger statistics and key metrics for a society.

**Parameters:**
- `societyId` (path, required): Society ID to get statistics for

**Response (SocietyLedgerStatsDto):**
```json
{
  "societyId": "guid-value",
  "societyName": "Green Valley Apartments",
  "asOfDate": "2024-03-15T10:30:00Z",
  "totalUnits": 100,
  "unitsWithLedgerEntries": 95,
  "totalLedgerBalance": -25000.00,
  "totalOutstanding": 75000.00,
  "totalTransactions": 1250,
  "totalTransactionValue": 2500000.00,
  "transactionsByType": {
    "Bill": 300,
    "Payment": 850,
    "LateFee": 100
  },
  "amountsByType": {
    "Bill": 900000.00,
    "Payment": 1650000.00,
    "LateFee": 150000.00
  },
  "currentMonthCollection": 125000.00,
  "previousMonthCollection": 118000.00,
  "collectionGrowth": 5.93,
  "averageMonthlyCollection": 137500.00,
  "unitsInDebit": 25,
  "unitsInCredit": 5,
  "averageOutstandingPerUnit": 750.00,
  "unitsByOutstandingRange": {
    "0-5000": 70,
    "5001-10000": 15,
    "10001-25000": 10,
    "25001-50000": 3,
    "50000+": 2
  },
  "highRiskUnits": 5,
  "mediumRiskUnits": 12,
  "lowRiskUnits": 83,
  "totalHighRiskOutstanding": 125000.00,
  "transactionsLast30Days": 85,
  "amountLast30Days": 156000.00,
  "newChargesLast30Days": 15,
  "paymentsLast30Days": 70
}
```

### 3. Collection and Outstanding Analysis

#### 3.1 Get Collection Efficiency Trends
**GET** `/api/SocietyLedger/{societyId}/collection-efficiency`

Get collection efficiency trends over time to analyze payment patterns.

**Parameters:**
- `societyId` (path, required): Society ID to get trends for
- `months` (query, optional): Number of months to analyze (1-36, default: 12)

**Response:**
```json
[
  {
    "periodStart": "2024-01-01T00:00:00Z",
    "periodEnd": "2024-01-31T23:59:59Z", 
    "periodName": "Jan 2024",
    "billsGenerated": 150000.00,
    "paymentsReceived": 142000.00,
    "collectionRate": 94.67,
    "varianceFromTarget": 9.67
  },
  {
    "periodStart": "2024-02-01T00:00:00Z",
    "periodEnd": "2024-02-29T23:59:59Z",
    "periodName": "Feb 2024", 
    "billsGenerated": 150000.00,
    "paymentsReceived": 148500.00,
    "collectionRate": 99.00,
    "varianceFromTarget": 14.00
  }
]
```

#### 3.2 Get Top Outstanding Units  
**GET** `/api/SocietyLedger/{societyId}/top-outstanding`

Get units with highest outstanding amounts for collection follow-up.

**Parameters:**
- `societyId` (path, required): Society ID to analyze
- `count` (query, optional): Number of top units to return (1-100, default: 10)

**Response:**
```json
[
  {
    "unitId": "guid-value",
    "unitNumber": "B205",
    "unitAddress": "Unit B205, Wing B, Building 2",
    "buildingName": "Building 2",
    "wingName": "Wing B", 
    "floor": 2,
    "ownerName": "Jane Smith",
    "occupancyStatus": "Occupied",
    "currentBalance": -25000.00,
    "outstandingAmount": 25000.00,
    "totalDebits": 45000.00,
    "totalCredits": 20000.00,
    "formattedBalance": "$-25,000.00",
    "balanceStatus": "Debit",
    "riskCategory": "High",
    "lastPaymentDate": "2024-01-15T10:30:00Z",
    "lastPaymentAmount": 3000.00,
    "daysSinceLastPayment": 60
  }
]
```

#### 3.3 Get Top Paying Units
**GET** `/api/SocietyLedger/{societyId}/top-paying`

Get units with highest payment amounts (best performers).

**Parameters:**
- `societyId` (path, required): Society ID to analyze  
- `count` (query, optional): Number of top units to return (1-100, default: 10)

**Response:** Similar structure to Top Outstanding Units but with positive payment metrics

#### 3.4 Get High-Risk Units
**GET** `/api/SocietyLedger/{societyId}/high-risk-units`

Get units classified as high-risk based on outstanding amounts and payment history.

**Parameters:**
- `societyId` (path, required): Society ID to analyze

**Response:** Array of UnitFinancialSummaryDto (same structure as Top Outstanding)

#### 3.5 Calculate Collection Risk Score
**GET** `/api/SocietyLedger/{societyId}/collection-risk-score`

Calculate overall collection risk score for the society.

**Parameters:**
- `societyId` (path, required): Society ID to calculate risk score for

**Response:**
```json
{
  "societyId": "guid-value",
  "riskScore": 35.75,
  "riskLevel": "Medium",
  "calculatedAt": "2024-03-15T10:30:00Z"
}
```

**Risk Levels:**
- 80-100: Very High
- 60-79: High  
- 40-59: Medium
- 20-39: Low
- 0-19: Very Low

### 4. Building and Wing Analysis

#### 4.1 Get Building-Wise Financial Summary
**GET** `/api/SocietyLedger/{societyId}/building-summary`

Get financial breakdown by building for comparative analysis.

**Parameters:**
- `societyId` (path, required): Society ID to analyze
- `fromDate` (query, optional): Analysis start date
- `toDate` (query, optional): Analysis end date

**Response:**
```json
[
  {
    "buildingId": "guid-value",
    "buildingName": "Building A",
    "totalUnits": 25,
    "occupiedUnits": 23,
    "totalDebits": 75000.00,
    "totalCredits": 71000.00,
    "netAmount": -4000.00,
    "totalOutstanding": 12000.00,
    "collectionRate": 94.67,
    "averageOutstandingPerUnit": 480.00,
    "highRiskUnits": 2,
    "topOutstandingUnit": "A205",
    "bestPayingUnit": "A101"
  }
]
```

### 5. Trends and Projections

#### 5.1 Get Monthly Financial Trends
**GET** `/api/SocietyLedger/{societyId}/monthly-trends`

Get monthly financial trends for pattern analysis.

**Parameters:**
- `societyId` (path, required): Society ID to analyze
- `months` (query, optional): Number of months to analyze (1-36, default: 12)

**Response:**
```json
[
  {
    "year": 2024,
    "month": 1,
    "monthName": "Jan 2024",
    "totalCharges": 150000.00,
    "totalCollections": 142000.00,
    "netCashFlow": -8000.00,
    "endingOutstanding": 58000.00,
    "collectionRate": 94.67,
    "newUnitsOccupied": 2,
    "unitsVacated": 1,
    "averagePaymentAmount": 1420.00,
    "transactionCount": 100,
    "growthFromPreviousMonth": 5.2
  }
]
```

#### 5.2 Project Monthly Collection
**GET** `/api/SocietyLedger/{societyId}/collection-projection`

Project next month's collection based on historical data.

**Parameters:**
- `societyId` (path, required): Society ID to project for

**Response:**
```json
{
  "societyId": "guid-value",
  "projectedCollection": 145000.00,
  "projectionDate": "2024-03-15T10:30:00Z", 
  "forMonth": "Apr 2024"
}
```

### 6. Export and Download

#### 6.1 Export Financial Report
**GET** `/api/SocietyLedger/{societyId}/export/financial-report`

Export comprehensive financial report to file.

**Parameters:**
- `societyId` (path, required): Society ID to export
- `fromDate` (query, required): Report start date
- `toDate` (query, required): Report end date

**Response:** File download (JSON format, Excel format planned)

#### 6.2 Export Ledger Summary
**POST** `/api/SocietyLedger/{societyId}/export/ledger-summary`

Export filtered ledger summary to CSV.

**Parameters:**
- `societyId` (path, required): Society ID to export

**Request Body:** Same as Get Society Ledger Summary (automatically sets high page size for export)

**Response:** File download (JSON format, CSV format planned)

---

## Error Responses

All endpoints return consistent error responses:

```json
{
  "success": false,
  "message": "Error description",
  "errors": ["Detailed error 1", "Detailed error 2"]
}
```

**Common HTTP Status Codes:**
- `200 OK` - Success
- `400 Bad Request` - Invalid parameters or request data
- `401 Unauthorized` - Missing or invalid authentication
- `403 Forbidden` - Insufficient permissions
- `404 Not Found` - Society not found or no access
- `500 Internal Server Error` - Server error

---

## Rate Limiting

API endpoints have rate limiting based on complexity:
- **Simple queries** (statistics, trends): 100 requests/minute
- **Complex aggregations** (summary, reports): 20 requests/minute  
- **Export operations**: 5 requests/minute

---

## Performance Considerations

### Large Data Sets
- Use pagination for summary endpoints (`page` and `pageSize` parameters)
- Apply date filters to limit data scope
- Use specific building/wing filters when possible

### Caching
- Statistics and trends are cached for 5 minutes
- Financial reports are cached for 15 minutes
- Clear cache when new transactions are posted

### Recommended Practices
1. **Date Ranges**: Limit to reasonable periods (≤ 1 year for detailed analysis)
2. **Filtering**: Use building/wing filters for targeted analysis
3. **Pagination**: Use appropriate page sizes (≤ 100 records)
4. **Grouping**: Choose appropriate grouping level for your needs
5. **Exports**: Use during off-peak hours for large exports

---

## Integration Examples

### JavaScript/TypeScript Example
```javascript
// Get society financial statistics
const getFinancialStats = async (societyId) => {
  const response = await fetch(`/api/SocietyLedger/${societyId}/statistics`, {
    headers: {
      'Authorization': `Bearer ${token}`,
      'Content-Type': 'application/json'
    }
  });
  return await response.json();
};

// Get monthly collection trends
const getCollectionTrends = async (societyId, months = 12) => {
  const response = await fetch(
    `/api/SocietyLedger/${societyId}/collection-efficiency?months=${months}`,
    {
      headers: {
        'Authorization': `Bearer ${token}`,
        'Content-Type': 'application/json'  
      }
    }
  );
  return await response.json();
};

// Generate financial report
const generateReport = async (societyId, fromDate, toDate) => {
  const response = await fetch(
    `/api/SocietyLedger/${societyId}/financial-report?fromDate=${fromDate}&toDate=${toDate}`,
    {
      headers: {
        'Authorization': `Bearer ${token}`,
        'Content-Type': 'application/json'
      }
    }
  );
  return await response.json();
};
```

### C# Example
```csharp
// Using HttpClient to call the API
public class SocietyLedgerApiClient
{
    private readonly HttpClient _httpClient;

    public SocietyLedgerApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<SocietyLedgerStatsDto> GetStatisticsAsync(Guid societyId)
    {
        var response = await _httpClient.GetAsync($"/api/SocietyLedger/{societyId}/statistics");
        response.EnsureSuccessStatusCode();
        
        var json = await response.Content.ReadAsStringAsync();
        return JsonSerializer.Deserialize<SocietyLedgerStatsDto>(json);
    }

    public async Task<SocietyFinancialReportDto> GenerateFinancialReportAsync(
        Guid societyId, DateTime fromDate, DateTime toDate)
    {
        var url = $"/api/SocietyLedger/{societyId}/financial-report" +
                  $"?fromDate={fromDate:yyyy-MM-dd}&toDate={toDate:yyyy-MM-dd}";
        
        var response = await _httpClient.GetAsync(url);
        response.EnsureSuccessStatusCode();
        
        var json = await response.Content.ReadAsStringAsync();
        return JsonSerializer.Deserialize<SocietyFinancialReportDto>(json);
    }
}
```

---

This comprehensive API enables powerful financial analysis and reporting at the society level, providing insights into collection efficiency, risk management, and overall financial health.