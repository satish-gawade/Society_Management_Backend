using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Society_Management.Models.Entities;

[Table("LoginHistory")]
public class LoginHistory
{
    [Key]
    public Guid LoginHistoryId { get; set; }
    
    public Guid? UserId { get; set; }
    
    public Guid? SocietyId { get; set; }
    
    [MaxLength(30)]
    public string? Mobile { get; set; }
    
    [MaxLength(200)]
    public string? Email { get; set; }
    
    [MaxLength(50)]
    public string LoginStatus { get; set; } = string.Empty; // SUCCESS, FAILED, BLOCKED
    
    [MaxLength(100)]
    public string? FailureReason { get; set; }
    
    [MaxLength(100)]
    public string? IpAddress { get; set; }
    
    [MaxLength(500)]
    public string? UserAgent { get; set; }
    
    [MaxLength(50)]
    public string LoginMethod { get; set; } = "OTP"; // OTP, PASSWORD, SSO
    
    [MaxLength(50)]
    public string? DeviceType { get; set; } // WEB, MOBILE_ANDROID, MOBILE_IOS
    
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    // Navigation properties
    [ForeignKey("UserId")]
    public virtual User? User { get; set; }
    
    [ForeignKey("SocietyId")]
    public virtual Society? Society { get; set; }
}