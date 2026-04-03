using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Society_Management.Models.Entities;

[Table("FailedLoginAttempt")]
public class FailedLoginAttempt
{
    [Key]
    public Guid FailedAttemptId { get; set; }
    
    [MaxLength(30)]
    public string? Mobile { get; set; }
    
    public Guid? SocietyId { get; set; }
    
    [MaxLength(50)]
    public string AttemptType { get; set; } = "LOGIN"; // LOGIN, OTP, PASSWORD
    
    [MaxLength(200)]
    public string? FailureReason { get; set; }
    
    [MaxLength(100)]
    public string? IpAddress { get; set; }
    
    [MaxLength(500)]
    public string? UserAgent { get; set; }
    
    public bool IsResolved { get; set; } = false; // Set to true when attempts are reset after successful login
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    [ForeignKey("SocietyId")]
    public virtual Society? Society { get; set; }
}