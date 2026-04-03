using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Society_Management.Models.Entities;

[Table("UnitOccupancyHistory")]
public class UnitOccupancyHistory
{
    [Key]
    public Guid OccupancyHistoryId { get; set; }

    [Required]
    public Guid UnitId { get; set; }

    public Guid? PreviousOwnerId { get; set; }

    public Guid? NewOwnerId { get; set; }

    public Guid? PreviousTenantId { get; set; }

    public Guid? NewTenantId { get; set; }

    [Required]
    [MaxLength(50)]
    public string PreviousOccupancyStatus { get; set; } = string.Empty;

    [Required]
    [MaxLength(50)]
    public string NewOccupancyStatus { get; set; } = string.Empty;

    [MaxLength(50)]
    public string ChangeType { get; set; } = string.Empty; // OwnerChange, TenantChange, StatusChange, NewOccupancy, Vacancy

    public DateTime? PreviousOccupiedSince { get; set; }

    public DateTime? NewOccupiedSince { get; set; }

    public decimal? PreviousMonthlyRent { get; set; }

    public decimal? NewMonthlyRent { get; set; }

    [MaxLength(500)]
    public string? ChangeReason { get; set; }

    [MaxLength(1000)]
    public string? Notes { get; set; }

    public DateTime ChangeDate { get; set; } = DateTime.UtcNow;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Guid? ChangedBy { get; set; }

    // Navigation properties
    [ForeignKey("UnitId")]
    public virtual Unit Unit { get; set; } = null!;

    [ForeignKey("PreviousOwnerId")]
    public virtual User? PreviousOwner { get; set; }

    [ForeignKey("NewOwnerId")]
    public virtual User? NewOwner { get; set; }

    [ForeignKey("PreviousTenantId")]
    public virtual User? PreviousTenant { get; set; }

    [ForeignKey("NewTenantId")]
    public virtual User? NewTenant { get; set; }

    [ForeignKey("ChangedBy")]
    public virtual User? ChangedByUser { get; set; }
}