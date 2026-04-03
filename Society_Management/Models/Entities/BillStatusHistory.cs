using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Society_Management.Models.Entities;

[Table("BillStatusHistory")]
public class BillStatusHistory
{
    [Key]
    public Guid HistoryId { get; set; }

    [Required]
    public Guid BillId { get; set; }

    [Required]
    [StringLength(20)]
    public string PreviousStatus { get; set; } = string.Empty;

    [Required]
    [StringLength(20)]
    public string NewStatus { get; set; } = string.Empty;

    [Required]
    [StringLength(50)]
    public string UpdateMethod { get; set; } = string.Empty; // Automatic, Manual, Payment, System

    [StringLength(500)]
    public string? UpdateReason { get; set; }

    [Required]
    [Column(TypeName = "decimal(10,2)")]
    public decimal TotalAmount { get; set; }

    [Required]
    [Column(TypeName = "decimal(10,2)")]
    public decimal TotalPaid { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal RemainingAmount { get; set; }

    public int DaysOverdue { get; set; }

    [Required]
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public Guid? UpdatedBy { get; set; } // User who triggered the update

    [StringLength(100)]
    public string? UpdatedByName { get; set; }

    // Additional context
    [StringLength(50)]
    public string? TriggerEvent { get; set; } // PaymentReceived, DueDatePassed, AdminUpdate, etc.

    public bool IsSystemGenerated { get; set; } = true;

    // Navigation properties
    [ForeignKey("BillId")]
    public virtual Bill Bill { get; set; } = null!;

    [ForeignKey("UpdatedBy")]
    public virtual User? UpdatedByUser { get; set; }
}