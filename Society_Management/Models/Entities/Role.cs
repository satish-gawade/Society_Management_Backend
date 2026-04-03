using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Society_Management.Models.Entities;

[Table("Role")]
public class Role
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int RoleId { get; set; }

    [Required]
    [MaxLength(50)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(200)]
    public string? Description { get; set; }

    /// <summary>
    /// Indicates if this is a system role that cannot be deleted or modified
    /// </summary>
    public bool IsSystemRole { get; set; } = false;

    /// <summary>
    /// If null, it's a system-wide role. If set, it's a society-specific custom role
    /// </summary>
    public Guid? SocietyId { get; set; }

    /// <summary>
    /// Comma-separated list of permissions (e.g., "read_users,write_users,manage_maintenance")
    /// </summary>
    [MaxLength(2000)]
    public string? Permissions { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAt { get; set; }

    // Navigation properties
    [ForeignKey("SocietyId")]
    public virtual Society? Society { get; set; }

    public virtual ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
}