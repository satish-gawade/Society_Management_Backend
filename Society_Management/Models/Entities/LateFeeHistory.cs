using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Society_Management.Models.Entities;

[Table("LateFeeHistory")]
public class LateFeeHistory
{
    [Key]
    public Guid HistoryId { get; set; }

    [Required]
    public Guid BillId { get; set; }

    [Required]
    [Column(TypeName = "decimal(10,2)")]
    public decimal PreviousLateFee { get; set; }

    [Required]
    [Column(TypeName = "decimal(10,2)")]
    public decimal CalculatedLateFee { get; set; }

    [Required]
    [Column(TypeName = "decimal(10,2)")]
    public decimal LateFeeApplied { get; set; }

    public int DaysOverdue { get; set; }

    [Required]
    public DateTime CalculationDate { get; set; }

    [Required]
    [StringLength(50)]
    public string CalculationMethod { get; set; } = string.Empty; // Automatic Calculation, Manual Adjustment

    [StringLength(500)]
    public string? Notes { get; set; }

    public bool IsManualAdjustment { get; set; } = false;

    public Guid? ProcessedBy { get; set; } // User ID who made manual adjustment

    [StringLength(100)]
    public string? ProcessedByName { get; set; }

    // Audit fields
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    [ForeignKey("BillId")]
    public virtual Bill Bill { get; set; } = null!;

    [ForeignKey("ProcessedBy")]
    public virtual User? ProcessedByUser { get; set; }
}