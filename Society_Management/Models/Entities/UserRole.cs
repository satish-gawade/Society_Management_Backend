using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Society_Management.Models.Entities;

[Table("UserRole")]
public class UserRole
{
    [Key]
    public Guid UserRoleId { get; set; }
    
    [Required]
    public Guid UserId { get; set; }
    
    [Required]
    public int RoleId { get; set; }
    
    public Guid? SocietyId { get; set; }

    // Navigation properties
    [ForeignKey("UserId")]
    public virtual User User { get; set; } = null!;
    
    [ForeignKey("RoleId")]
    public virtual Role Role { get; set; } = null!;
    
    [ForeignKey("SocietyId")]
    public virtual Society? Society { get; set; }
}