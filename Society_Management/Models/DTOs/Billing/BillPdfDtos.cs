using System.ComponentModel.DataAnnotations;

namespace Society_Management.Models.DTOs.Billing;

// PDF Generation DTOs
public class BillPdfRequestDto
{
    [Required]
    public Guid BillId { get; set; }
    
    public bool RegenerateIfExists { get; set; } = false;
    
    public string? CustomTemplate { get; set; }
    
    public Dictionary<string, object>? CustomFields { get; set; }
}

public class BillPdfResponseDto : BillPdfBaseResponseDto
{
    public string? PdfUrl { get; set; }
    
    public string? FileName { get; set; }
    
    public DateTime? GeneratedAt { get; set; }
    
    public long? FileSizeBytes { get; set; }
    
    public string? ContentType { get; set; }
    
    public bool IsNewGeneration { get; set; }
}

public class BulkBillPdfRequestDto
{
    [Required]
    public List<Guid> BillIds { get; set; } = new();
    
    public bool RegenerateIfExists { get; set; } = false;
    
    public bool GenerateZipFile { get; set; } = true;
    
    public string? CustomTemplate { get; set; }
}

public class BulkBillPdfResponseDto : BillPdfBaseResponseDto
{
    public List<BillPdfResponseDto> GeneratedPdfs { get; set; } = new();
    
    public string? ZipFileUrl { get; set; }
    
    public string? ZipFileName { get; set; }
    
    public int SuccessCount { get; set; }
    
    public int FailureCount { get; set; }
    
    public List<string> ErrorMessages { get; set; } = new();
}

public class BillPdfTemplateDto
{
    public string TemplateName { get; set; } = string.Empty;
    
    public string DisplayName { get; set; } = string.Empty;
    
    public string Description { get; set; } = string.Empty;
    
    public bool IsDefault { get; set; }
    
    public Dictionary<string, object> SampleData { get; set; } = new();
}

// Bill PDF Data Models for rendering
public class BillPdfDataDto
{
    // Bill Information
    public string BillNumber { get; set; } = string.Empty;
    public DateTime BillDate { get; set; }
    public DateTime DueDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public string BillType { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal? LateFeeAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public string? Description { get; set; }
    
    // Society Information
    public string SocietyName { get; set; } = string.Empty;
    public string? SocietyAddress { get; set; }
    public string? SocietyPhone { get; set; }
    public string? SocietyEmail { get; set; }
    public string? SocietyRegistrationNumber { get; set; }
    
    // Unit Information
    public string UnitNumber { get; set; } = string.Empty;
    public string? BuildingName { get; set; }
    public string? WingName { get; set; }
    public decimal? UnitArea { get; set; }
    public string? UnitType { get; set; }
    
    // Owner Information
    public string OwnerName { get; set; } = string.Empty;
    public string? OwnerPhone { get; set; }
    public string? OwnerEmail { get; set; }
    public string? OwnerAddress { get; set; }
    
    // Maintenance Setting Information
    public string? MaintenanceSettingName { get; set; }
    public string? ChargeFrequency { get; set; }
    public string? ChargeType { get; set; }
    public decimal? BaseAmount { get; set; }
    public decimal? RatePerSqFt { get; set; }
    
    // Additional Information
    public List<BillLineItemDto> LineItems { get; set; } = new();
    public List<PaymentHistoryDto> PaymentHistory { get; set; } = new();
    public string? QrCodeData { get; set; }
    public Dictionary<string, object> CustomFields { get; set; } = new();
}

public class BillLineItemDto
{
    public string Description { get; set; } = string.Empty;
    public decimal Quantity { get; set; } = 1;
    public decimal UnitPrice { get; set; }
    public decimal Amount { get; set; }
    public string? ItemType { get; set; }
}

public class PaymentHistoryDto
{
    public DateTime PaymentDate { get; set; }
    public decimal Amount { get; set; }
    public string PaymentMethod { get; set; } = string.Empty;
    public string? TransactionId { get; set; }
    public string Status { get; set; } = string.Empty;
}

// PDF Generation Statistics
public class BillPdfStatsDto
{
    public int TotalPdfsGenerated { get; set; }
    public int PdfsGeneratedToday { get; set; }
    public int PdfsGeneratedThisMonth { get; set; }
    public long TotalStorageUsedBytes { get; set; }
    public decimal AverageGenerationTimeMs { get; set; }
    public int PendingGenerationRequests { get; set; }
    public Dictionary<string, int> TemplateUsageStats { get; set; } = new();
    public List<BillPdfRecentActivityDto> RecentActivity { get; set; } = new();
}

public class BillPdfRecentActivityDto
{
    public Guid BillId { get; set; }
    public string BillNumber { get; set; } = string.Empty;
    public string UnitNumber { get; set; } = string.Empty;
    public DateTime GeneratedAt { get; set; }
    public string Template { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public string Status { get; set; } = string.Empty;
}

// Template Configuration
public class BillPdfTemplateConfigDto
{
    public string TemplateName { get; set; } = string.Empty;
    public bool ShowSocietyLogo { get; set; } = true;
    public bool ShowQrCode { get; set; } = true;
    public bool ShowPaymentHistory { get; set; } = false;
    public bool ShowWatermark { get; set; } = false;
    public string? WatermarkText { get; set; }
    public string ColorScheme { get; set; } = "Blue"; // Blue, Green, Red, Gray
    public string FontFamily { get; set; } = "Arial";
    public int FontSize { get; set; } = 10;
    public Dictionary<string, object> CustomSettings { get; set; } = new();
}

// Base Response DTO (remove if already exists in another file)
public class BillPdfBaseResponseDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public List<string> Errors { get; set; } = new();
}