using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Society_Management.Models.Entities;

[Table("Bills")]
public class Bill
{
    [Key]
    public Guid BillId { get; set; }

    [Required]
    public Guid SocietyId { get; set; }

    [Required]
    public Guid UnitId { get; set; }

    public Guid? MaintenanceSettingId { get; set; }

    [Required]
    [Column(TypeName = "decimal(10,2)")]
    public decimal Amount { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal? LateFeeAmount { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal TotalAmount { get; set; }

    [Required]
    public DateTime DueDate { get; set; }

    public DateTime? LateFeeApplicableDate { get; set; }

    [Required]
    [StringLength(20)]
    public string Status { get; set; } = "Pending"; // Pending, Paid, Overdue, Cancelled

    [StringLength(20)]
    public string BillType { get; set; } = "Maintenance"; // Maintenance, Penalty, Other

    [StringLength(500)]
    public string? Description { get; set; }

    [StringLength(50)]
    public string? BillNumber { get; set; }

    public DateTime GeneratedAt { get; set; }

    public DateTime? PaidAt { get; set; }

    // PDF Generation fields
    [StringLength(500)]
    public string? PdfUrl { get; set; }

    [StringLength(100)]
    public string? PdfFileName { get; set; }

    public DateTime? PdfGeneratedAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    // Navigation properties
    [ForeignKey("SocietyId")]
    public virtual Society Society { get; set; } = null!;

    [ForeignKey("UnitId")]
    public virtual Unit Unit { get; set; } = null!;

    [ForeignKey("MaintenanceSettingId")]
    public virtual MaintenanceSetting? MaintenanceSetting { get; set; }

    public virtual ICollection<Payment> Payments { get; set; } = new List<Payment>();
}