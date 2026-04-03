using System.ComponentModel.DataAnnotations;

namespace Society_Management.Models.DTOs.User;

/// <summary>
/// DTO for bulk user import operation
/// </summary>
public class UserImportDto
{
    [Required(ErrorMessage = "Society ID is required")]
    public Guid SocietyId { get; set; }

    [Required(ErrorMessage = "CSV file is required")]
    public IFormFile CsvFile { get; set; } = null!;

    /// <summary>
    /// Whether to update existing users if mobile/email already exists
    /// </summary>
    public bool UpdateExistingUsers { get; set; } = false;

    /// <summary>
    /// Whether to send welcome notifications to imported users
    /// </summary>
    public bool SendWelcomeNotifications { get; set; } = true;

    /// <summary>
    /// Whether to assign default resident role to imported users
    /// </summary>
    public bool AssignDefaultRole { get; set; } = true;
}

/// <summary>
/// DTO for bulk user export operation
/// </summary>
public class UserExportDto
{
    public Guid? SocietyId { get; set; }
    public Guid? WingId { get; set; }
    public string? BuildingName { get; set; }
    public List<string> UserStatuses { get; set; } = new List<string>();
    public List<string> RoleNames { get; set; } = new List<string>();
    public bool IncludeInactiveUsers { get; set; } = false;
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
}

/// <summary>
/// Individual user record for CSV import/export
/// </summary>
public class UserCsvRecord
{
    public string? FullName { get; set; }
    public string? Mobile { get; set; }
    public string? Email { get; set; }
    public string? BuildingName { get; set; }
    public string? WingName { get; set; }
    public string? FlatNumber { get; set; }
    public string? Floor { get; set; }
    public string? Status { get; set; }
    public string? Roles { get; set; } // Comma-separated role names
    public string? Username { get; set; } // For credential login
    public string? Notes { get; set; }
}

/// <summary>
/// Result of user import operation
/// </summary>
public class UserImportResultDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public int TotalRecords { get; set; }
    public int SuccessfulImports { get; set; }
    public int FailedImports { get; set; }
    public int UpdatedUsers { get; set; }
    public List<UserImportError> Errors { get; set; } = new List<UserImportError>();
    public List<UserImportSuccess> ImportedUsers { get; set; } = new List<UserImportSuccess>();
    public string? ImportId { get; set; }
}

/// <summary>
/// Individual import error details
/// </summary>
public class UserImportError
{
    public int RowNumber { get; set; }
    public string FieldName { get; set; } = string.Empty;
    public string FieldValue { get; set; } = string.Empty;
    public string ErrorMessage { get; set; } = string.Empty;
    public UserCsvRecord? Record { get; set; }
}

/// <summary>
/// Individual import success details
/// </summary>
public class UserImportSuccess
{
    public int RowNumber { get; set; }
    public Guid UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Mobile { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? FlatNumber { get; set; }
    public bool IsUpdate { get; set; }
    public List<string> AssignedRoles { get; set; } = new List<string>();
}

/// <summary>
/// Result of user export operation
/// </summary>
public class UserExportResultDto
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public int TotalRecords { get; set; }
    public byte[]? CsvData { get; set; }
    public string? FileName { get; set; }
    public DateTime ExportedAt { get; set; }
    public string ExportedBy { get; set; } = string.Empty;
}

/// <summary>
/// Import progress tracking
/// </summary>
public class ImportProgressDto
{
    public string ImportId { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty; // PROCESSING, COMPLETED, FAILED
    public int TotalRecords { get; set; }
    public int ProcessedRecords { get; set; }
    public int SuccessfulImports { get; set; }
    public int FailedImports { get; set; }
    public DateTime StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? ErrorMessage { get; set; }
    public double ProgressPercentage => TotalRecords > 0 ? (double)ProcessedRecords / TotalRecords * 100 : 0;
}

/// <summary>
/// CSV template information
/// </summary>
public class CsvTemplateDto
{
    public string FileName { get; set; } = string.Empty;
    public byte[] FileContent { get; set; } = Array.Empty<byte>();
    public List<CsvColumnInfo> Columns { get; set; } = new List<CsvColumnInfo>();
    public List<string> SampleData { get; set; } = new List<string>();
}

/// <summary>
/// CSV column information
/// </summary>
public class CsvColumnInfo
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public bool IsRequired { get; set; }
    public string? SampleValue { get; set; }
    public List<string>? AllowedValues { get; set; }
}