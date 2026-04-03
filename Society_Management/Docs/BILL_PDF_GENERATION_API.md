# Bill PDF Generation API Documentation

## Overview
The Bill PDF Generation API provides comprehensive functionality to generate, manage, and deliver PDF invoices for maintenance bills. The system supports multiple templates, bulk generation, cloud storage integration, and automated processing.

## Base URL
```
/api/bills
```

## Authentication
All endpoints require JWT authentication and society-scoped authorization.

## Endpoints Summary

| Method | Endpoint | Description | Roles |
|--------|----------|-------------|--------|
| POST | `/{billId}/pdf` | Generate PDF for specific bill | Society Users |
| POST | `/bulk/pdf` | Generate PDFs for multiple bills | Society Users |
| GET | `/{billId}/pdf/download` | Download bill PDF | Society Users |
| GET | `/{billId}/pdf/url` | Get bill PDF URL | Society Users |
| DELETE | `/{billId}/pdf` | Delete bill PDF | Managers |
| GET | `/pdf/templates` | Get available templates | Society Users |
| GET | `/pdf/templates/{name}/config` | Get template configuration | Society Users |
| GET | `/pdf/statistics` | Get PDF generation stats | Managers |
| GET | `/{billId}/pdf/preview-data` | Get bill data for preview | Society Users |
| POST | `/society/{societyId}/pdf/regenerate` | Regenerate all society PDFs | Managers |
| POST | `/pdf/process-pending` | Process pending generations | Super Admin |
| POST | `/pdf/cleanup` | Cleanup expired PDFs | Super Admin |
| GET | `/{billId}/info` | Get bill info with PDF status | Society Users |

---

## 1. Generate Bill PDF

Generates a PDF document for a specific bill with customizable templates.

### Request
```http
POST /api/bills/{billId}/pdf
Authorization: Bearer {token}
Content-Type: application/json
```

### Request Body
```json
{
    "regenerateIfExists": false,
    "customTemplate": "Standard",
    "customFields": {
        "watermark": "PAID",
        "showQrCode": true,
        "colorScheme": "Blue"
    }
}
```

### Field Descriptions
- **regenerateIfExists**: Force regeneration even if PDF exists
- **customTemplate**: Template name (Standard/Minimal/Detailed/Modern)
- **customFields**: Additional customization options

### Response
```json
{
    "success": true,
    "message": "PDF generated successfully",
    "pdfUrl": "https://storage.blob.core.windows.net/bill-pdfs/bills/society-id/bill-id/Bill_BILL202401010001_20240115_103045.pdf",
    "fileName": "Bill_BILL202401010001_20240115_103045.pdf",
    "generatedAt": "2024-01-15T10:30:45Z",
    "fileSizeBytes": 245760,
    "contentType": "application/pdf",
    "isNewGeneration": true
}
```

---

## 2. Bulk PDF Generation

Generates PDFs for multiple bills simultaneously with optional ZIP file creation.

### Request
```http
POST /api/bills/bulk/pdf
Authorization: Bearer {token}
Content-Type: application/json
```

### Request Body
```json
{
    "billIds": [
        "123e4567-e89b-12d3-a456-426614174001",
        "123e4567-e89b-12d3-a456-426614174002",
        "123e4567-e89b-12d3-a456-426614174003"
    ],
    "regenerateIfExists": false,
    "generateZipFile": true,
    "customTemplate": "Standard"
}
```

### Response
```json
{
    "success": true,
    "message": "Processed 3 bills. Success: 3, Failed: 0",
    "generatedPdfs": [
        {
            "success": true,
            "message": "PDF generated successfully",
            "pdfUrl": "https://storage.blob.core.windows.net/bill-pdfs/bills/society-id/bill-1/Bill_001.pdf",
            "fileName": "Bill_BILL202401010001_20240115_103045.pdf",
            "generatedAt": "2024-01-15T10:30:45Z",
            "fileSizeBytes": 245760,
            "contentType": "application/pdf",
            "isNewGeneration": true
        }
    ],
    "zipFileUrl": "https://storage.blob.core.windows.net/bulk-pdfs/bulk/2024/01/Bills_Bulk_20240115_103045.zip",
    "zipFileName": "Bills_Bulk_20240115_103045.zip",
    "successCount": 3,
    "failureCount": 0,
    "errorMessages": []
}
```

---

## 3. Download Bill PDF

Downloads the PDF file for a specific bill.

### Request
```http
GET /api/bills/{billId}/pdf/download
Authorization: Bearer {token}
```

### Response
- **Content-Type**: `application/pdf`
- **Content-Disposition**: `attachment; filename="Bill_{billId}.pdf"`
- **Body**: PDF file stream

### Example Usage
```javascript
// JavaScript example for downloading PDF
const response = await fetch(`/api/bills/${billId}/pdf/download`, {
    headers: {
        'Authorization': `Bearer ${token}`
    }
});

if (response.ok) {
    const blob = await response.blob();
    const url = window.URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = `Bill_${billId}.pdf`;
    a.click();
}
```

---

## 4. Get Bill PDF URL

Retrieves the direct URL to the PDF file without downloading.

### Request
```http
GET /api/bills/{billId}/pdf/url
Authorization: Bearer {token}
```

### Response
```json
{
    "success": true,
    "message": "PDF URL retrieved successfully",
    "pdfUrl": "https://storage.blob.core.windows.net/bill-pdfs/bills/society-id/bill-id/Bill_001.pdf",
    "billId": "123e4567-e89b-12d3-a456-426614174001"
}
```

---

## 5. Delete Bill PDF

Deletes the PDF file from storage and removes the reference from the bill record.

### Request
```http
DELETE /api/bills/{billId}/pdf
Authorization: Bearer {token}
```

### Response
```json
{
    "success": true,
    "message": "PDF deleted successfully"
}
```

---

## 6. Get Available Templates

Retrieves list of available PDF templates with descriptions.

### Request
```http
GET /api/bills/pdf/templates
Authorization: Bearer {token}
```

### Response
```json
{
    "success": true,
    "message": "PDF templates retrieved successfully",
    "templates": [
        {
            "templateName": "Standard",
            "displayName": "Standard Template",
            "description": "Default professional bill template with society branding",
            "isDefault": true
        },
        {
            "templateName": "Minimal",
            "displayName": "Minimal Template",
            "description": "Clean and simple bill layout with essential information",
            "isDefault": false
        },
        {
            "templateName": "Detailed",
            "displayName": "Detailed Template",
            "description": "Comprehensive template with payment history and breakdown",
            "isDefault": false
        },
        {
            "templateName": "Modern",
            "displayName": "Modern Template",
            "description": "Contemporary design with enhanced visual appeal",
            "isDefault": false
        }
    ]
}
```

---

## 7. Get Template Configuration

Retrieves configuration details for a specific template.

### Request
```http
GET /api/bills/pdf/templates/{templateName}/config
Authorization: Bearer {token}
```

### Response
```json
{
    "success": true,
    "message": "Template configuration retrieved successfully",
    "config": {
        "templateName": "Standard",
        "showSocietyLogo": true,
        "showQrCode": true,
        "showPaymentHistory": false,
        "showWatermark": false,
        "watermarkText": null,
        "colorScheme": "Blue",
        "fontFamily": "Arial",
        "fontSize": 10,
        "customSettings": {}
    }
}
```

---

## 8. Get PDF Generation Statistics

Retrieves comprehensive statistics about PDF generation activities.

### Request
```http
GET /api/bills/pdf/statistics?societyId={societyId}
Authorization: Bearer {token}
```

### Response
```json
{
    "success": true,
    "message": "PDF generation statistics retrieved successfully",
    "statistics": {
        "totalPdfsGenerated": 1250,
        "pdfsGeneratedToday": 45,
        "pdfsGeneratedThisMonth": 380,
        "totalStorageUsedBytes": 52428800,
        "averageGenerationTimeMs": 850.5,
        "pendingGenerationRequests": 3,
        "templateUsageStats": {
            "Standard": 800,
            "Minimal": 200,
            "Detailed": 180,
            "Modern": 70
        },
        "recentActivity": [
            {
                "billId": "123e4567-e89b-12d3-a456-426614174001",
                "billNumber": "BILL202401010001",
                "unitNumber": "A-101",
                "generatedAt": "2024-01-15T10:30:45Z",
                "template": "Standard",
                "fileSizeBytes": 245760,
                "status": "Generated"
            }
        ]
    }
}
```

---

## 9. Get Bill PDF Preview Data

Retrieves formatted bill data that would be used for PDF generation (useful for preview).

### Request
```http
GET /api/bills/{billId}/pdf/preview-data
Authorization: Bearer {token}
```

### Response
```json
{
    "success": true,
    "message": "Bill PDF data prepared successfully",
    "data": {
        "billNumber": "BILL202401010001",
        "billDate": "2024-01-01T00:00:00Z",
        "dueDate": "2024-01-05T00:00:00Z",
        "status": "Pending",
        "billType": "Maintenance",
        "amount": 2500.00,
        "lateFeeAmount": null,
        "totalAmount": 2500.00,
        "description": "Monthly Maintenance - Monthly bill for A-101",
        "societyName": "Green Valley Society",
        "societyAddress": "123 Main Street, City, State 12345",
        "societyPhone": "+91-9876543210",
        "societyEmail": "admin@greenvalley.com",
        "unitNumber": "A-101",
        "buildingName": "Building A",
        "wingName": "East Wing",
        "unitArea": 1200.50,
        "unitType": "2BHK",
        "ownerName": "John Doe",
        "ownerPhone": "+91-9876543211",
        "ownerEmail": "john.doe@email.com",
        "maintenanceSettingName": "Monthly Maintenance",
        "chargeFrequency": "Monthly",
        "chargeType": "Fixed",
        "baseAmount": 2500.00,
        "ratePerSqFt": null,
        "lineItems": [
            {
                "description": "Monthly Maintenance",
                "quantity": 1,
                "unitPrice": 2500.00,
                "amount": 2500.00,
                "itemType": "Maintenance"
            }
        ],
        "paymentHistory": [],
        "qrCodeData": "BILL:BILL202401010001|AMOUNT:2500.00|DUE:2024-01-05|UNIT:A-101",
        "customFields": {}
    }
}
```

---

## 10. Regenerate Society PDFs

Regenerates all PDF files for bills in a specific society.

### Request
```http
POST /api/bills/society/{societyId}/pdf/regenerate
Authorization: Bearer {token}
```

### Response
```json
{
    "success": true,
    "message": "PDF regeneration initiated successfully"
}
```

---

## 11. Process Pending PDF Generation

Processes bills that need PDF generation (background task endpoint).

### Request
```http
POST /api/bills/pdf/process-pending
Authorization: Bearer {token}
```

### Response
```json
{
    "success": true,
    "message": "Pending PDF generation processed successfully"
}
```

---

## 12. Cleanup Expired PDFs

Removes PDF files older than specified retention period.

### Request
```http
POST /api/bills/pdf/cleanup?retentionDays=365
Authorization: Bearer {token}
```

### Response
```json
{
    "success": true,
    "message": "Expired PDF cleanup completed successfully"
}
```

---

## 13. Get Bill Information with PDF Status

Retrieves bill information including PDF availability status.

### Request
```http
GET /api/bills/{billId}/info
Authorization: Bearer {token}
```

### Response
```json
{
    "success": true,
    "message": "Bill information retrieved successfully",
    "billInfo": {
        "billId": "123e4567-e89b-12d3-a456-426614174001",
        "billNumber": "BILL202401010001",
        "amount": 2500.00,
        "dueDate": "2024-01-05T00:00:00Z",
        "status": "Pending",
        "hasPdf": true,
        "pdfUrl": "https://storage.blob.core.windows.net/bill-pdfs/bills/society-id/bill-id/Bill_001.pdf",
        "unitNumber": "A-101",
        "ownerName": "John Doe"
    }
}
```

---

## PDF Templates

### Standard Template
- Professional layout with society branding
- Complete bill information and breakdown
- QR code for digital verification
- Suitable for official communications

### Minimal Template
- Clean, simple design
- Essential information only
- Reduced file size
- Good for bulk operations

### Detailed Template
- Comprehensive information display
- Payment history section
- Itemized breakdown
- Watermark support

### Modern Template
- Contemporary visual design
- Enhanced typography
- Color-coded sections
- Professional appearance

---

## Error Responses

### Bill Not Found (404)
```json
{
    "success": false,
    "message": "Bill not found"
}
```

### PDF Not Found (404)
```json
{
    "message": "Bill PDF not found"
}
```

### Storage Upload Failed (400)
```json
{
    "success": false,
    "message": "Failed to upload PDF to storage"
}
```

### Invalid Template (400)
```json
{
    "success": false,
    "message": "Invalid template specified"
}
```

### Insufficient Permissions (403)
```json
{
    "message": "Access denied to this society's bills"
}
```

---

## Integration Examples

### Frontend Integration (React/JavaScript)

#### Generate and Display PDF
```javascript
const generateBillPdf = async (billId) => {
    try {
        const response = await fetch(`/api/bills/${billId}/pdf`, {
            method: 'POST',
            headers: {
                'Authorization': `Bearer ${token}`,
                'Content-Type': 'application/json'
            },
            body: JSON.stringify({
                regenerateIfExists: false,
                customTemplate: 'Standard'
            })
        });
        
        const result = await response.json();
        
        if (result.success) {
            // Open PDF in new tab
            window.open(result.pdfUrl, '_blank');
        }
    } catch (error) {
        console.error('Error generating PDF:', error);
    }
};
```

#### Bulk PDF Generation with Progress
```javascript
const generateBulkPdfs = async (billIds) => {
    try {
        const response = await fetch('/api/bills/bulk/pdf', {
            method: 'POST',
            headers: {
                'Authorization': `Bearer ${token}`,
                'Content-Type': 'application/json'
            },
            body: JSON.stringify({
                billIds: billIds,
                generateZipFile: true,
                customTemplate: 'Standard'
            })
        });
        
        const result = await response.json();
        
        if (result.success && result.zipFileUrl) {
            // Download ZIP file
            const link = document.createElement('a');
            link.href = result.zipFileUrl;
            link.download = result.zipFileName;
            link.click();
        }
        
        return result;
    } catch (error) {
        console.error('Error generating bulk PDFs:', error);
    }
};
```

### Mobile App Integration (React Native)

#### Download PDF to Device
```javascript
import { Linking } from 'react-native';

const downloadBillPdf = async (billId) => {
    try {
        const response = await fetch(`/api/bills/${billId}/pdf/url`, {
            headers: {
                'Authorization': `Bearer ${token}`
            }
        });
        
        const result = await response.json();
        
        if (result.success) {
            // Open PDF URL in external browser/PDF viewer
            await Linking.openURL(result.pdfUrl);
        }
    } catch (error) {
        console.error('Error downloading PDF:', error);
    }
};
```

---

## Security Considerations

### Access Control
- All endpoints require authentication
- Society-scoped authorization prevents cross-society access
- Role-based access for administrative operations

### File Security
- PDFs stored in secure Azure Blob Storage
- Temporary URLs with expiration for direct access
- No sensitive information in file names

### Data Privacy
- Personal information properly formatted in PDFs
- Secure transmission over HTTPS
- Audit trail for all PDF operations

---

## Performance Optimization

### Batch Processing
- Bulk generation optimized for multiple bills
- Asynchronous processing for large operations
- ZIP file creation for efficient download

### Storage Management
- Automatic cleanup of expired PDFs
- Configurable retention policies
- Compression and optimization

### Caching Strategy
- Template configurations cached
- Bill data prepared once per PDF
- Reuse of generated PDFs when possible

---

## Monitoring and Analytics

### Generation Metrics
- PDF creation success/failure rates
- Generation time tracking
- Template usage statistics

### Storage Analytics
- Total storage consumption
- File size distribution
- Access patterns

### Error Tracking
- Failed generation attempts
- Storage upload failures
- Template rendering errors

This comprehensive API provides complete PDF generation capabilities for the Society Management system, enabling professional invoice delivery and management.