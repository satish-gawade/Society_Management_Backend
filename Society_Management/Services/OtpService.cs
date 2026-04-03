using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Society_Management.Data;
using Society_Management.Models.Configuration;
using Society_Management.Models.DTOs.Auth;
using Society_Management.Models.Entities;
using Society_Management.Models.Enums;

namespace Society_Management.Services;

public interface IOtpService
{
    Task<OtpResponseDto> SendOtpAsync(RequestOtpDto request);
    Task<OtpResponseDto> SendOtpAsync(string mobile, Guid? societyId);
    Task<(bool IsValid, int RemainingAttempts)> VerifyOtpAsync(string mobile, Guid? societyId, string otp);
    Task<bool> IsOtpValidAsync(string mobile, Guid? societyId);
    Task CleanupExpiredOtpAsync();
}

public class OtpService : IOtpService
{
    private readonly SocietyManagementDbContext _context;
    private readonly OtpSettings _otpSettings;
    private readonly ILogger<OtpService> _logger;

    public OtpService(
        SocietyManagementDbContext context,
        IOptions<OtpSettings> otpSettings,
        ILogger<OtpService> logger)
    {
        _context = context;
        _otpSettings = otpSettings.Value;
        _logger = logger;
    }

    public async Task<OtpResponseDto> SendOtpAsync(RequestOtpDto request)
    {
        try
        {
            // Validate that either mobile or email is provided
            if (string.IsNullOrEmpty(request.Mobile) && string.IsNullOrEmpty(request.Email))
            {
                return new OtpResponseDto
                {
                    Success = false,
                    Message = "Either mobile number or email is required"
                };
            }

            // For now, we'll focus on mobile OTP. Email OTP can be added later.
            if (string.IsNullOrEmpty(request.Mobile))
            {
                return new OtpResponseDto
                {
                    Success = false,
                    Message = "Mobile number is required for OTP"
                };
            }

            return await SendOtpAsync(request.Mobile, request.SocietyId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in SendOtpAsync with RequestOtpDto");
            return new OtpResponseDto
            {
                Success = false,
                Message = "An error occurred while sending OTP"
            };
        }
    }

    public async Task<OtpResponseDto> SendOtpAsync(string mobile, Guid? societyId)
    {
        try
        {
            // Validate mobile number format
            if (string.IsNullOrEmpty(mobile) || mobile.Length < 10)
            {
                return new OtpResponseDto
                {
                    Success = false,
                    Message = "Invalid mobile number format"
                };
            }

            // Clean mobile number (remove spaces, dashes, etc.)
            mobile = CleanMobileNumber(mobile);

            // Check rate limiting - find recent requests
            var cooldownTime = DateTime.UtcNow.AddMinutes(-_otpSettings.CooldownMinutes);
            var recentRequest = await _context.OtpRequests
                .Where(o => o.Mobile == mobile && o.SocietyId == societyId)
                .Where(o => o.CreatedAt > cooldownTime)
                .OrderByDescending(o => o.CreatedAt)
                .FirstOrDefaultAsync();

            if (recentRequest != null)
            {
                // Check if user has exceeded attempts
                if (recentRequest.AttemptsRemaining <= 0)
                {
                    var cooldownUntil = recentRequest.CreatedAt.AddMinutes(_otpSettings.CooldownMinutes);
                    return new OtpResponseDto
                    {
                        Success = false,
                        Message = $"Too many attempts. Please try again after {cooldownUntil:HH:mm} UTC",
                        CooldownUntil = cooldownUntil
                    };
                }

                // Check if there's an active OTP that hasn't expired
                if (recentRequest.Status == (byte)OtpStatus.Active && 
                    recentRequest.ExpiresAt > DateTime.UtcNow)
                {
                    return new OtpResponseDto
                    {
                        Success = false,
                        Message = "OTP already sent. Please wait before requesting a new one.",
                        RemainingAttempts = recentRequest.AttemptsRemaining
                    };
                }
            }

            // Generate new OTP
            var otp = GenerateOtp();
            var (hash, salt) = HashOtp(otp);
            var requestId = Guid.NewGuid();

            // Create OTP request
            var otpRequest = new OtpRequest
            {
                RequestId = requestId,
                Mobile = mobile,
                SocietyId = societyId,
                OtpHash = hash,
                Salt = salt,
                ExpiresAt = DateTime.UtcNow.AddMinutes(_otpSettings.ExpiryMinutes),
                AttemptsRemaining = _otpSettings.MaxAttempts,
                Status = (byte)OtpStatus.Active,
                CreatedAt = DateTime.UtcNow
            };

            _context.OtpRequests.Add(otpRequest);
            await _context.SaveChangesAsync();

            // TODO: Integrate with SMS service to send OTP
            // For development, log the OTP
            _logger.LogInformation("OTP generated for mobile: {Mobile}, OTP: {Otp} (DEV MODE)", mobile, otp);

            return new OtpResponseDto
            {
                Success = true,
                Message = "OTP sent successfully",
                RequestId = requestId.ToString(),
                RemainingAttempts = _otpSettings.MaxAttempts
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending OTP for mobile: {Mobile}", mobile);
            return new OtpResponseDto
            {
                Success = false,
                Message = "Failed to send OTP. Please try again."
            };
        }
    }

    public async Task<(bool IsValid, int RemainingAttempts)> VerifyOtpAsync(string mobile, Guid? societyId, string otp)
    {
        try
        {
            mobile = CleanMobileNumber(mobile);

            var otpRequest = await _context.OtpRequests
                .Where(o => o.Mobile == mobile && o.SocietyId == societyId)
                .Where(o => o.Status == (byte)OtpStatus.Active)
                .Where(o => o.ExpiresAt > DateTime.UtcNow)
                .OrderByDescending(o => o.CreatedAt)
                .FirstOrDefaultAsync();

            if (otpRequest == null)
            {
                _logger.LogWarning("No active OTP found for mobile: {Mobile}", mobile);
                return (false, 0);
            }

            if (otpRequest.AttemptsRemaining <= 0)
            {
                _logger.LogWarning("No attempts remaining for OTP verification, mobile: {Mobile}", mobile);
                return (false, 0);
            }

            // Verify OTP
            var isValid = VerifyOtpHash(otp, otpRequest.OtpHash!, otpRequest.Salt!);

            otpRequest.AttemptsRemaining--;

            if (isValid)
            {
                otpRequest.Status = (byte)OtpStatus.Used;
                _logger.LogInformation("OTP verified successfully for mobile: {Mobile}", mobile);
            }
            else
            {
                _logger.LogWarning("Invalid OTP attempt for mobile: {Mobile}, attempts remaining: {Attempts}", 
                    mobile, otpRequest.AttemptsRemaining);

                // Block further attempts if no attempts remaining
                if (otpRequest.AttemptsRemaining <= 0)
                {
                    otpRequest.Status = (byte)OtpStatus.Blocked;
                }
            }

            await _context.SaveChangesAsync();
            return (isValid, otpRequest.AttemptsRemaining);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error verifying OTP for mobile: {Mobile}", mobile);
            return (false, 0);
        }
    }

    public async Task<bool> IsOtpValidAsync(string mobile, Guid? societyId)
    {
        mobile = CleanMobileNumber(mobile);

        var otpRequest = await _context.OtpRequests
            .Where(o => o.Mobile == mobile && o.SocietyId == societyId)
            .Where(o => o.Status == (byte)OtpStatus.Active)
            .Where(o => o.ExpiresAt > DateTime.UtcNow)
            .Where(o => o.AttemptsRemaining > 0)
            .OrderByDescending(o => o.CreatedAt)
            .FirstOrDefaultAsync();

        return otpRequest != null;
    }

    public async Task CleanupExpiredOtpAsync()
    {
        try
        {
            var expiredOtps = await _context.OtpRequests
                .Where(o => o.ExpiresAt <= DateTime.UtcNow && o.Status == (byte)OtpStatus.Active)
                .ToListAsync();

            foreach (var otp in expiredOtps)
            {
                otp.Status = (byte)OtpStatus.Expired;
            }

            if (expiredOtps.Any())
            {
                await _context.SaveChangesAsync();
                _logger.LogInformation("Cleaned up {Count} expired OTP requests", expiredOtps.Count);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error cleaning up expired OTPs");
        }
    }

    private static string GenerateOtp()
    {
        var random = new Random();
        return random.Next(100000, 999999).ToString();
    }

    private static string CleanMobileNumber(string mobile)
    {
        if (string.IsNullOrEmpty(mobile)) return mobile;

        // Remove common separators and spaces
        return mobile.Replace(" ", "").Replace("-", "").Replace("(", "").Replace(")", "").Replace("+", "");
    }

    private static (byte[] hash, byte[] salt) HashOtp(string otp)
    {
        var salt = new byte[16];
        RandomNumberGenerator.Fill(salt);

        var hash = Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(otp),
            salt,
            10000,
            HashAlgorithmName.SHA256,
            32);

        return (hash, salt);
    }

    private static bool VerifyOtpHash(string otp, byte[] hash, byte[] salt)
    {
        var testHash = Rfc2898DeriveBytes.Pbkdf2(
            Encoding.UTF8.GetBytes(otp),
            salt,
            10000,
            HashAlgorithmName.SHA256,
            32);

        return CryptographicOperations.FixedTimeEquals(testHash, hash);
    }
}