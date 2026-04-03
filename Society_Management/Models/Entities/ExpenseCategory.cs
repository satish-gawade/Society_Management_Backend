using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Society_Management.Models.Entities;

[Table("ExpenseCategories")]
public class ExpenseCategory
{
    [Key]
    public Guid CategoryId { get; set; }

    [Required]
    public Guid SocietyId { get; set; }

    [Required]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    [Required]
    [StringLength(20)]
    public string CategoryCode { get; set; } = string.Empty;

    [StringLength(50)]
    public string? CategoryType { get; set; } // Administrative, Maintenance, Utility, Emergency, etc.

    [StringLength(20)]
    public string? AccountingCode { get; set; } // For integration with accounting systems

    [Column(TypeName = "decimal(10,2)")]
    public decimal? DefaultAmount { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal? MinAmount { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal? MaxAmount { get; set; }

    public bool IsActive { get; set; } = true;

    public bool IsSystemDefined { get; set; } = false; // Cannot be deleted if true

    public bool RequiresApproval { get; set; } = false;

    public int DisplayOrder { get; set; } = 0;

    [StringLength(500)]
    public string? ApprovalWorkflow { get; set; }

    [StringLength(1000)]
    public string? UsageGuidelines { get; set; }

    // Audit fields
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Guid? CreatedBy { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public Guid? UpdatedBy { get; set; }

    // Navigation properties
    [ForeignKey("SocietyId")]
    public virtual Society? Society { get; set; }

    [ForeignKey("CreatedBy")]
    public virtual User? CreatedByUser { get; set; }

    [ForeignKey("UpdatedBy")]
    public virtual User? UpdatedByUser { get; set; }

    // Reverse navigation
    public virtual ICollection<UnitLedger> LedgerEntries { get; set; } = new List<UnitLedger>();
}