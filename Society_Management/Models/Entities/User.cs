using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Society_Management.Models.Entities;

[Table("User")]
public class User
{
    [Key]
    public Guid UserId { get; set; }

    public Guid? SocietyId { get; set; }

    [MaxLength(150)]
    public string? FullName { get; set; }

    [MaxLength(30)]
    public string? Mobile { get; set; }

    [MaxLength(200)]
    public string? Email { get; set; }

    [MaxLength(500)]
    public string? ProfilePhotoUrl { get; set; } // URL to profile photo

    // Password authentication fields (optional for admin users)
    [MaxLength(100)]
    public string? Username { get; set; } // Optional username for admin login

    public byte[]? PasswordHash { get; set; } // Hashed password

    public byte[]? PasswordSalt { get; set; } // Password salt

    public DateTime? LastPasswordChange { get; set; } // Track password changes

    public bool RequirePasswordChange { get; set; } = false; // Force password change on next login

    public byte Status { get; set; } = 1;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    [ForeignKey("SocietyId")]
    public virtual Society? Society { get; set; }

    public virtual ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
    public virtual ICollection<Unit> OwnedUnits { get; set; } = new List<Unit>();
    public virtual ICollection<UnitMember> UnitMemberships { get; set; } = new List<UnitMember>();
    public virtual ICollection<Complaint> Complaints { get; set; } = new List<Complaint>();
}