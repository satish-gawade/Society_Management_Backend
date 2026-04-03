using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Society_Management.Models.Entities;

[Table("UnitMember")]
public class UnitMember
{
    [Key]
    public Guid UnitMemberId { get; set; }

    [Required]
    public Guid UnitId { get; set; }

    [Required]
    public Guid UserId { get; set; }

    [Required]
    [MaxLength(50)]
    public string RelationshipType { get; set; } = string.Empty; // Owner, Tenant, Spouse, Child, Parent, Relative, Guest

    public bool IsPrimary { get; set; } = false; // Primary owner or primary tenant

    public DateTime MoveInDate { get; set; } = DateTime.UtcNow;

    public DateTime? MoveOutDate { get; set; }

    public bool IsActive { get; set; } = true;

    [MaxLength(200)]
    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    public Guid? CreatedBy { get; set; }

    public Guid? UpdatedBy { get; set; }

    // Navigation properties
    [ForeignKey("UnitId")]
    public virtual Unit Unit { get; set; } = null!;

    [ForeignKey("UserId")]
    public virtual User User { get; set; } = null!;

    [ForeignKey("CreatedBy")]
    public virtual User? Creator { get; set; }

    [ForeignKey("UpdatedBy")]
    public virtual User? Updater { get; set; }
}