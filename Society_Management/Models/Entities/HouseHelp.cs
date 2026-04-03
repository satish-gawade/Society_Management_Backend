using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Society_Management.Models.Entities;

[Table("HouseHelp")]
public class HouseHelp
{
    [Key]
    public Guid HouseHelpId { get; set; }
    
    public Guid? SocietyId { get; set; }
    
    [MaxLength(150)]
    public string? Name { get; set; }
    
    [MaxLength(30)]
    public string? Mobile { get; set; }

    // Navigation properties
    [ForeignKey("SocietyId")]
    public virtual Society? Society { get; set; }
}