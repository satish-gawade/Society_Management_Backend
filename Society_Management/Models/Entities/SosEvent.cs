using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Society_Management.Models.Entities;

[Table("SosEvent")]
public class SosEvent
{
    [Key]
    public Guid SosId { get; set; }
    
    public Guid? SocietyId { get; set; }
    
    public Guid? UnitId { get; set; }
    
    [MaxLength(50)]
    public string? Type { get; set; }
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    [ForeignKey("SocietyId")]
    public virtual Society? Society { get; set; }
    
    [ForeignKey("UnitId")]
    public virtual Unit? Unit { get; set; }
}