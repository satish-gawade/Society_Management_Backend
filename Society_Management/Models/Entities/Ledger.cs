using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Society_Management.Models.Entities;

[Table("Ledger")]
public class Ledger
{
    [Key]
    public Guid LedgerId { get; set; }
    
    public Guid? UnitId { get; set; }
    
    [Column(TypeName = "decimal(10,2)")]
    public decimal? Amount { get; set; }
    
    public byte Type { get; set; }
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    [ForeignKey("UnitId")]
    public virtual Unit? Unit { get; set; }
}