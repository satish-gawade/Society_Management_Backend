using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Society_Management.Models.Entities;

[Table("OtpRequest")]
public class OtpRequest
{
    [Key]
    public Guid RequestId { get; set; }
    
    public Guid? SocietyId { get; set; }
    
    [MaxLength(30)]
    public string? Mobile { get; set; }
    
    public byte[]? OtpHash { get; set; }
    
    public byte[]? Salt { get; set; }
    
    public DateTime ExpiresAt { get; set; }
    
    public int AttemptsRemaining { get; set; }
    
    public byte Status { get; set; }
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    [ForeignKey("SocietyId")]
    public virtual Society? Society { get; set; }
}