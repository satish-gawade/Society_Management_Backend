using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Society_Management.Models.Entities;

[Table("ImportHistory")]
public class ImportHistory
{
    [Key]
    public Guid ImportHistoryId { get; set; }
    
    [Required]
    [MaxLength(100)]
    public string ImportId { get; set; } = string.Empty;
    
    [Required]
    public Guid SocietyId { get; set; }
    
    [Required]
    public Guid ImportedBy { get; set; }
    
    [Required]
    [MaxLength(50)]
    public string ImportType { get; set; } = "USER_IMPORT"; // USER_IMPORT, USER_EXPORT
    
    [MaxLength(255)]
    public string? FileName { get; set; }
    
    public long? FileSize { get; set; }
    
    [Required]
    [MaxLength(50)]
    public string Status { get; set; } = "PROCESSING"; // PROCESSING, COMPLETED, FAILED, CANCELLED
    
    public int TotalRecords { get; set; }
    public int ProcessedRecords { get; set; }
    public int SuccessfulRecords { get; set; }
    public int FailedRecords { get; set; }
    
    [Column(TypeName = "nvarchar(max)")]
    public string? ErrorDetails { get; set; } // JSON string of errors
    
    [Column(TypeName = "nvarchar(max)")]
    public string? ImportSettings { get; set; } // JSON string of import settings
    
    [Column(TypeName = "nvarchar(max)")]
    public string? ImportResults { get; set; } // JSON string of detailed results
    
    public DateTime StartedAt { get; set; } = DateTime.UtcNow;
    public DateTime? CompletedAt { get; set; }
    
    public TimeSpan? Duration => CompletedAt.HasValue ? CompletedAt.Value - StartedAt : null;
    
    // Navigation properties
    [ForeignKey("SocietyId")]
    public virtual Society Society { get; set; } = null!;
    
    [ForeignKey("ImportedBy")]
    public virtual User ImportedByUser { get; set; } = null!;
}