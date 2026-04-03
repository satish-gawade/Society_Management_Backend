# Expense Categories CRUD API

## Overview
The Expense Categories API provides comprehensive CRUD operations for managing expense categories in the Society Management System. This API enables administrators to define, standardize, and categorize expenses for better financial tracking and reporting.

## Features
- ✅ Full CRUD operations for expense categories
- ✅ Category validation and uniqueness checks
- ✅ Bulk operations support
- ✅ Category status management (active/inactive)
- ✅ Display order management for UI presentation
- ✅ Category usage statistics and reporting
- ✅ Export functionality for data management
- ✅ Integration with ledger system for expense tracking
- ✅ Support for custom approval workflows
- ✅ Financial constraints (min/max/default amounts)

## Authentication & Authorization
All endpoints require authentication and proper permissions:
- `ExpenseCategory:Create` - Create new expense categories
- `ExpenseCategory:View` - View expense categories
- `ExpenseCategory:Update` - Update existing expense categories
- `ExpenseCategory:Delete` - Delete expense categories
- `ExpenseCategory:BulkUpdate` - Perform bulk operations
- `ExpenseCategory:ViewStats` - View statistics and analytics
- `ExpenseCategory:Export` - Export data

## Base URL
```
/api/ExpenseCategories
```

## Data Models

### CreateExpenseCategoryDto
```json
{
  "name": "Maintenance & Repairs",
  "description": "General maintenance and repair expenses",
  "categoryCode": "MAINT_REP",
  "categoryType": "Maintenance",
  "accountingCode": "5010",
  "defaultAmount": 5000.00,
  "minAmount": 100.00,
  "maxAmount": 50000.00,
  "isActive": true,
  "requiresApproval": true,
  "displayOrder": 10,
  "approvalWorkflow": "Manager > Admin",
  "usageGuidelines": "For routine maintenance and emergency repairs"
}
```

### UpdateExpenseCategoryDto
```json
{
  "categoryId": "123e4567-e89b-12d3-a456-426614174000",
  "name": "Maintenance & Repairs",
  "description": "General maintenance and repair expenses",
  "categoryType": "Maintenance",
  "accountingCode": "5010",
  "defaultAmount": 5000.00,
  "minAmount": 100.00,
  "maxAmount": 50000.00,
  "isActive": true,
  "requiresApproval": true,
  "displayOrder": 10,
  "approvalWorkflow": "Manager > Admin",
  "usageGuidelines": "For routine maintenance and emergency repairs"
}
```

### ExpenseCategorySearchDto
```json
{
  "searchTerm": "maintenance",
  "categoryType": "Maintenance",
  "isActive": true,
  "requiresApproval": false,
  "isSystemDefined": false,
  "minDefaultAmount": 1000.00,
  "maxDefaultAmount": 10000.00,
  "createdAfter": "2024-01-01T00:00:00Z",
  "createdBefore": "2024-12-31T23:59:59Z",
  "sortBy": "displayOrder",
  "sortDescending": false,
  "pageSize": 20,
  "pageNumber": 1
}
```

### ExpenseCategoryDto (Response)
```json
{
  "categoryId": "123e4567-e89b-12d3-a456-426614174000",
  "societyId": "456e7890-e89b-12d3-a456-426614174001",
  "name": "Maintenance & Repairs",
  "description": "General maintenance and repair expenses",
  "categoryCode": "MAINT_REP",
  "categoryType": "Maintenance",
  "accountingCode": "5010",
  "defaultAmount": 5000.00,
  "minAmount": 100.00,
  "maxAmount": 50000.00,
  "isActive": true,
  "isSystemDefined": false,
  "requiresApproval": true,
  "displayOrder": 10,
  "approvalWorkflow": "Manager > Admin",
  "usageGuidelines": "For routine maintenance and emergency repairs",
  "createdAt": "2024-01-15T10:30:00Z",
  "createdBy": "789e0123-e89b-12d3-a456-426614174002",
  "createdByName": "John Administrator",
  "updatedAt": "2024-01-16T14:20:00Z",
  "updatedBy": "789e0123-e89b-12d3-a456-426614174002",
  "updatedByName": "John Administrator",
  "societyName": "Green Valley Apartments",
  "usageCount": 25,
  "totalAmount": 125000.00
}
```

## API Endpoints

### 1. Create Expense Category
**POST** `/api/ExpenseCategories`

Creates a new expense category for the current society.

**Request Body:**
```json
{
  "name": "Security Services",
  "description": "Security guard and surveillance expenses",
  "categoryCode": "SECURITY",
  "categoryType": "Security",
  "defaultAmount": 15000.00,
  "isActive": true,
  "requiresApproval": true,
  "displayOrder": 5
}
```

**Response:** `201 Created`
```json
{
  "success": true,
  "message": "Expense category created successfully",
  "category": {
    "categoryId": "123e4567-e89b-12d3-a456-426614174000",
    "name": "Security Services",
    "categoryCode": "SECURITY",
    // ... full category details
  }
}
```

**Validation Rules:**
- Name: Required, max 100 characters, unique per society
- CategoryCode: Required, max 20 characters, uppercase alphanumeric with underscores, unique per society
- DefaultAmount: Optional, must be between MinAmount and MaxAmount if specified
- MinAmount/MaxAmount: Optional, MinAmount must be ≤ MaxAmount

### 2. Get Expense Category
**GET** `/api/ExpenseCategories/{categoryId}`

Retrieves a specific expense category by ID.

**Response:** `200 OK`
```json
{
  "success": true,
  "message": "Expense category retrieved successfully",
  "category": {
    // Full category details including usage statistics
  }
}
```

### 3. Update Expense Category
**PUT** `/api/ExpenseCategories/{categoryId}`

Updates an existing expense category.

**Request Body:** UpdateExpenseCategoryDto

**Response:** `200 OK`
```json
{
  "success": true,
  "message": "Expense category updated successfully",
  "category": {
    // Updated category details
  }
}
```

**Notes:**
- System-defined categories cannot be updated
- Category code cannot be changed after creation
- Usage count and total amount are automatically calculated

### 4. Delete Expense Category
**DELETE** `/api/ExpenseCategories/{categoryId}`

Deletes an expense category if it's not in use.

**Response:** `200 OK`
```json
{
  "success": true,
  "message": "Expense category deleted successfully"
}
```

**Business Rules:**
- Cannot delete system-defined categories
- Cannot delete categories that are referenced in ledger entries
- Use `GET /api/ExpenseCategories/{categoryId}/can-delete` to check eligibility

### 5. Search Expense Categories
**POST** `/api/ExpenseCategories/search`

Searches expense categories with advanced filtering and pagination.

**Request Body:** ExpenseCategorySearchDto

**Response:** `200 OK`
```json
{
  "success": true,
  "message": "Expense categories retrieved successfully",
  "categories": [
    // Array of category objects
  ],
  "totalCount": 45,
  "pageNumber": 1,
  "pageSize": 20,
  "totalPages": 3,
  "hasNextPage": true,
  "hasPreviousPage": false
}
```

**Search Features:**
- Text search across name, code, and description
- Filter by category type, status, approval requirement
- Date range filtering
- Amount range filtering
- Multiple sorting options
- Pagination support

### 6. Get Society Categories
**GET** `/api/ExpenseCategories?includeInactive=false`

Retrieves all expense categories for the current user's society.

**Query Parameters:**
- `includeInactive` (boolean): Include inactive categories (default: false)

**Response:** `200 OK`
```json
{
  "success": true,
  "message": "Society expense categories retrieved successfully",
  "categories": [
    // Ordered by displayOrder, then by name
  ],
  "totalCount": 12
}
```

### 7. Get Active Categories (Dropdown)
**GET** `/api/ExpenseCategories/active`

Retrieves active expense categories in summary format for dropdowns/selection.

**Response:** `200 OK`
```json
[
  {
    "categoryId": "123e4567-e89b-12d3-a456-426614174000",
    "name": "Maintenance & Repairs",
    "categoryCode": "MAINT_REP",
    "categoryType": "Maintenance",
    "defaultAmount": 5000.00,
    "displayOrder": 10,
    "usageCount": 25
  }
]
```

### 8. Bulk Operations
**POST** `/api/ExpenseCategories/bulk`

Performs bulk operations on multiple expense categories.

**Request Body:**
```json
{
  "categoryIds": [
    "123e4567-e89b-12d3-a456-426614174000",
    "456e7890-e89b-12d3-a456-426614174001"
  ],
  "operationType": "activate",
  "newCategoryType": "Administrative",
  "reason": "Quarterly review update"
}
```

**Supported Operations:**
- `activate` - Activate categories
- `deactivate` - Deactivate categories  
- `delete` - Delete categories (if eligible)
- `updatetype` - Update category type

**Response:** `200 OK`
```json
{
  "success": true,
  "message": "Bulk operation completed. 2 out of 2 categories processed successfully",
  "totalRequested": 2,
  "processedSuccessfully": 2,
  "failed": 0,
  "results": [
    {
      "categoryId": "123e4567-e89b-12d3-a456-426614174000",
      "success": true,
      "categoryName": "Maintenance & Repairs"
    }
  ]
}
```

### 9. Toggle Category Status
**POST** `/api/ExpenseCategories/{categoryId}/toggle-status`

Toggles a category between active and inactive status.

**Response:** `200 OK`
```json
{
  "success": true,
  "message": "Expense category activated successfully",
  "category": {
    // Updated category with new status
  }
}
```

### 10. Reorder Categories
**POST** `/api/ExpenseCategories/reorder`

Updates the display order of multiple categories for UI presentation.

**Request Body:**
```json
[
  {
    "categoryId": "123e4567-e89b-12d3-a456-426614174000",
    "displayOrder": 1
  },
  {
    "categoryId": "456e7890-e89b-12d3-a456-426614174001", 
    "displayOrder": 2
  }
]
```

**Response:** `200 OK`
```json
{
  "success": true,
  "message": "Expense categories reordered successfully"
}
```

## Validation & Utility Endpoints

### 11. Validate Category Creation
**POST** `/api/ExpenseCategories/validate`

Validates expense category data before creation.

**Request Body:** CreateExpenseCategoryDto

**Response:** `200 OK`
```json
{
  "isValid": true,
  "validationErrors": [],
  "warnings": [],
  "codeExists": false,
  "nameExists": false,
  "amountRangeValid": true,
  "suggestedCategoryCode": null
}
```

### 12. Validate Category Update
**POST** `/api/ExpenseCategories/validate-update`

Validates expense category data before update.

**Request Body:** UpdateExpenseCategoryDto

**Response:** Similar to validation endpoint with additional fields:
```json
{
  "isValid": true,
  "canDelete": false,
  "usageCount": 15,
  "warnings": ["This is a system-defined category. Some restrictions may apply."]
}
```

### 13. Check Category Code Uniqueness
**GET** `/api/ExpenseCategories/check-code/{categoryCode}?excludeCategoryId={guid}`

Checks if a category code is unique within the society.

**Response:** `200 OK`
```json
true
```

### 14. Check Category Name Uniqueness  
**GET** `/api/ExpenseCategories/check-name/{categoryName}?excludeCategoryId={guid}`

Checks if a category name is unique within the society.

**Response:** `200 OK`
```json
false
```

### 15. Check Deletion Eligibility
**GET** `/api/ExpenseCategories/{categoryId}/can-delete`

Checks if a category can be deleted (not referenced in ledger entries).

**Response:** `200 OK`
```json
true
```

## Statistics & Analytics

### 16. Get Category Statistics
**GET** `/api/ExpenseCategories/statistics?societyId={guid}`

Retrieves comprehensive expense category statistics.

**Response:** `200 OK`
```json
{
  "totalCategories": 25,
  "activeCategories": 20,
  "inactiveCategories": 5,
  "systemDefinedCategories": 8,
  "customCategories": 17,
  "categoriesRequiringApproval": 12,
  "totalExpenseAmount": 2500000.00,
  "lastCategoryCreated": "2024-01-20T15:30:00Z",
  "lastCategoryUpdated": "2024-01-21T09:15:00Z",
  "topUsedCategories": [
    {
      "categoryId": "123e4567-e89b-12d3-a456-426614174000",
      "categoryName": "Maintenance & Repairs",
      "categoryCode": "MAINT_REP", 
      "usageCount": 45,
      "totalAmount": 225000.00,
      "averageAmount": 5000.00,
      "lastUsed": "2024-01-21T10:00:00Z"
    }
  ],
  "categoryTypeBreakdown": [
    {
      "categoryType": "Maintenance",
      "count": 5,
      "totalAmount": 150000.00,
      "averageAmount": 30000.00,
      "usageCount": 85
    }
  ]
}
```

## Utility Endpoints

### 17. Get Category Types
**GET** `/api/ExpenseCategories/types`

Retrieves available category types for selection.

**Response:** `200 OK`
```json
[
  "Administrative",
  "Maintenance", 
  "Utility",
  "Security",
  "Cleaning",
  "Landscaping",
  "Insurance",
  "Legal",
  "Emergency",
  "Capital Expenditure",
  "Repairs",
  "Supplies",
  "Services", 
  "Equipment",
  "Other"
]
```

### 18. Export Categories
**GET** `/api/ExpenseCategories/export?includeInactive=false`

Exports expense categories to CSV format.

**Response:** `200 OK` (File Download)
- Content-Type: `text/csv`
- Filename: `expense_categories_yyyyMMdd_HHmmss.csv`

**CSV Columns:**
- CategoryId, Name, CategoryCode, CategoryType, AccountingCode
- DefaultAmount, MinAmount, MaxAmount, IsActive, IsSystemDefined
- RequiresApproval, DisplayOrder, UsageCount, TotalAmount
- CreatedAt, CreatedByName

## Integration with Ledger System

The expense categories integrate seamlessly with the ledger system:

### Creating Ledger Entries with Categories
When creating ledger entries, you can specify an expense category:

```json
{
  "unitId": "123e4567-e89b-12d3-a456-426614174000",
  "amount": 5000.00,
  "description": "Monthly maintenance charge",
  "expenseCategoryId": "456e7890-e89b-12d3-a456-426614174001",
  "transactionType": "Bill"
}
```

### Category Usage Tracking
- Usage statistics are automatically maintained
- Categories track total amount and transaction count
- Usage data influences category analytics and reporting

### Expense Reporting
Categories enable detailed expense reporting:
- Expenses by category type
- Category-wise budget analysis  
- Trending analysis by category
- Compliance reporting for approval workflows

## Error Handling

### Common Error Responses

**400 Bad Request - Validation Error**
```json
{
  "success": false,
  "message": "Category code already exists in this society"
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
  "message": "Expense category not found"
}
```

**500 Internal Server Error**
```json
{
  "success": false,
  "message": "An unexpected error occurred while processing the request"
}
```

## Best Practices

### 1. Category Code Naming
- Use uppercase letters, numbers, and underscores
- Keep codes short but descriptive (e.g., `MAINT_REP`, `SECURITY`)
- Follow consistent naming conventions across your organization

### 2. Category Organization
- Use display order to organize categories logically
- Group related categories by type
- Keep active categories list manageable (10-20 categories)

### 3. Financial Constraints
- Set realistic min/max amounts based on historical data
- Use default amounts to speed up data entry
- Review and adjust amounts periodically

### 4. Approval Workflows
- Define clear approval processes for high-value categories
- Document workflow steps in the approvalWorkflow field
- Train users on approval requirements

### 5. Category Maintenance
- Regularly review usage statistics
- Deactivate unused categories instead of deleting
- Merge similar categories to reduce complexity
- Update guidelines based on user feedback

## Migration and Setup

### Initial Setup
1. Create system-defined categories for common expenses
2. Import existing expense categories if migrating
3. Set up approval workflows for high-value categories
4. Train administrators on category management
5. Configure category types based on organizational needs

### Data Migration
When migrating from existing systems:
1. Export existing expense categories
2. Map to new category structure
3. Import using bulk creation APIs
4. Verify category relationships and constraints
5. Test integration with ledger system

This comprehensive API enables full lifecycle management of expense categories, providing the foundation for standardized expense tracking and financial reporting in the Society Management System.