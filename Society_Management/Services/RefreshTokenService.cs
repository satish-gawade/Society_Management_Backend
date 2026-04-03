using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Society_Management.Data;
using Society_Management.Models.Configuration;
using Society_Management.Models.Entities;

namespace Society_Management.Services;

public interface IRefreshTokenService
{
    Task<string> GenerateRefreshTokenAsync(Guid userId, string? ipAddress = null, string? userAgent = null, string? deviceType = null);
    Task<RefreshToken?> ValidateRefreshTokenAsync(string token);
    Task<bool> RevokeRefreshTokenAsync(string token);
    Task<bool> RevokeAllUserTokensAsync(Guid userId);
    Task CleanupExpiredTokensAsync();
    Task<List<RefreshToken>> GetUserActiveTokensAsync(Guid userId);
}

public class RefreshTokenService : IRefreshTokenService
{
    private readonly SocietyManagementDbContext _context;
    private readonly JwtSettings _jwtSettings;
    private readonly ILogger<RefreshTokenService> _logger;

    public RefreshTokenService(
        SocietyManagementDbContext context,
        IOptions<JwtSettings> jwtSettings,
        ILogger<RefreshTokenService> logger)
    {
        _context = context;
        _jwtSettings = jwtSettings.Value;
        _logger = logger;
    }

    public async Task<string> GenerateRefreshTokenAsync(Guid userId, string? ipAddress = null, string? userAgent = null, string? deviceType = null)
    {
        try
        {
            // Generate a cryptographically secure random token
            var randomBytes = new byte[64];
            RandomNumberGenerator.Fill(randomBytes);
            var token = Convert.ToBase64String(randomBytes);

            // Create hash of the token for storage (never store plain tokens)
            var tokenHash = HashToken(token);

            // Create refresh token entity
            var refreshToken = new RefreshToken
            {
                RefreshTokenId = Guid.NewGuid(),
                UserId = userId,
                Token = token, // Store for immediate return, will be removed after hash verification works
                TokenHash = tokenHash,
                IpAddress = ipAddress,
                UserAgent = userAgent,
                DeviceType = deviceType,
                ExpiresAt = DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpiryDays),
                CreatedAt = DateTime.UtcNow
            };

            _context.RefreshTokens.Add(refreshToken);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Generated refresh token for user: {UserId}", userId);

            return token;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating refresh token for user: {UserId}", userId);
            throw;
        }
    }

    public async Task<RefreshToken?> ValidateRefreshTokenAsync(string token)
    {
        try
        {
            if (string.IsNullOrEmpty(token))
                return null;

            var tokenHash = HashToken(token);

            var refreshToken = await _context.RefreshTokens
                .Include(r => r.User)
                .FirstOrDefaultAsync(r => r.TokenHash == tokenHash && !r.IsRevoked);

            if (refreshToken == null)
            {
                _logger.LogWarning("Refresh token not found or revoked");
                return null;
            }

            // Check if token is expired
            if (refreshToken.ExpiresAt <= DateTime.UtcNow)
            {
                _logger.LogWarning("Refresh token expired for user: {UserId}", refreshToken.UserId);
                
                // Mark as used/expired
                refreshToken.IsUsed = true;
                refreshToken.UsedAt = DateTime.UtcNow;
                await _context.SaveChangesAsync();
                
                return null;
            }

            // Check if token is already used
            if (refreshToken.IsUsed)
            {
                _logger.LogWarning("Refresh token already used for user: {UserId}", refreshToken.UserId);
                return null;
            }

            return refreshToken;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating refresh token");
            return null;
        }
    }

    public async Task<bool> RevokeRefreshTokenAsync(string token)
    {
        try
        {
            if (string.IsNullOrEmpty(token))
                return false;

            var tokenHash = HashToken(token);

            var refreshToken = await _context.RefreshTokens
                .FirstOrDefaultAsync(r => r.TokenHash == tokenHash);

            if (refreshToken == null)
                return false;

            refreshToken.IsRevoked = true;
            refreshToken.RevokedAt = DateTime.UtcNow;

            await _context.SaveChangesAsync();

            _logger.LogInformation("Revoked refresh token for user: {UserId}", refreshToken.UserId);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error revoking refresh token");
            return false;
        }
    }

    public async Task<bool> RevokeAllUserTokensAsync(Guid userId)
    {
        try
        {
            var userTokens = await _context.RefreshTokens
                .Where(r => r.UserId == userId && !r.IsRevoked)
                .ToListAsync();

            if (!userTokens.Any())
                return true;

            foreach (var token in userTokens)
            {
                token.IsRevoked = true;
                token.RevokedAt = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();

            _logger.LogInformation("Revoked {Count} refresh tokens for user: {UserId}", userTokens.Count, userId);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error revoking all user tokens for user: {UserId}", userId);
            return false;
        }
    }

    public async Task CleanupExpiredTokensAsync()
    {
        try
        {
            var cutoffDate = DateTime.UtcNow.AddDays(-7); // Keep expired tokens for 7 days for audit
            
            var expiredTokens = await _context.RefreshTokens
                .Where(r => r.ExpiresAt < cutoffDate)
                .ToListAsync();

            if (expiredTokens.Any())
            {
                _context.RefreshTokens.RemoveRange(expiredTokens);
                await _context.SaveChangesAsync();
                
                _logger.LogInformation("Cleaned up {Count} expired refresh tokens", expiredTokens.Count);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error cleaning up expired refresh tokens");
        }
    }

    public async Task<List<RefreshToken>> GetUserActiveTokensAsync(Guid userId)
    {
        try
        {
            return await _context.RefreshTokens
                .Where(r => r.UserId == userId && !r.IsRevoked && !r.IsUsed)
                .Where(r => r.ExpiresAt > DateTime.UtcNow)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting user active tokens for user: {UserId}", userId);
            return new List<RefreshToken>();
        }
    }

    private static string HashToken(string token)
    {
        using var sha256 = SHA256.Create();
        var hashedBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(token));
        return Convert.ToBase64String(hashedBytes);
    }
}