using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Society_Management.Models.Configuration;
using Society_Management.Models.DTOs.Auth;

namespace Society_Management.Services;

public interface IJwtService
{
    string GenerateToken(UserInfoDto user);
    string GenerateRefreshToken();
    ClaimsPrincipal? GetPrincipalFromExpiredToken(string token);
    bool ValidateToken(string token);
}

public class JwtService : IJwtService
{
    private readonly JwtSettings _jwtSettings;
    private readonly ILogger<JwtService> _logger;

    public JwtService(IOptions<JwtSettings> jwtSettings, ILogger<JwtService> logger)
    {
        _jwtSettings = jwtSettings.Value;
        _logger = logger;
    }

    public string GenerateToken(UserInfoDto user)
    {
        var tokenHandler = new JwtSecurityTokenHandler();
        var key = Encoding.ASCII.GetBytes(_jwtSettings.SecretKey);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
            new(ClaimTypes.Name, user.FullName ?? ""),
            new(ClaimTypes.MobilePhone, user.Mobile ?? ""),
            new(ClaimTypes.Email, user.Email ?? ""),
            new("society_id", user.SocietyId?.ToString() ?? ""),
            new("society_name", user.SocietyName ?? ""),
            new("user_id", user.UserId.ToString()), // Additional user_id claim
            new("jti", Guid.NewGuid().ToString()) // JWT ID for token tracking
        };

        // Add role claims with specific claim types
        foreach (var role in user.Roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
            claims.Add(new Claim("role", role)); // Additional role claim format
        }

        // Add society-specific permissions based on roles
        if (user.Roles.Contains("SuperAdmin"))
        {
            claims.Add(new Claim("permission", "cross_society_access"));
            claims.Add(new Claim("permission", "system_admin"));
            claims.Add(new Claim("scope", "global"));
        }
        else if (user.Roles.Contains("SocietyAdmin"))
        {
            claims.Add(new Claim("permission", "society_admin"));
            claims.Add(new Claim("permission", "manage_residents"));
            claims.Add(new Claim("permission", "manage_security"));
            claims.Add(new Claim("scope", "society"));
        }
        else if (user.Roles.Contains("Security"))
        {
            claims.Add(new Claim("permission", "security_operations"));
            claims.Add(new Claim("permission", "visitor_management"));
            claims.Add(new Claim("scope", "society"));
        }
        else if (user.Roles.Contains("Resident"))
        {
            claims.Add(new Claim("permission", "resident_access"));
            claims.Add(new Claim("permission", "view_own_data"));
            claims.Add(new Claim("scope", "society"));
        }

        // Add society scope if user is part of a society
        if (user.SocietyId.HasValue)
        {
            claims.Add(new Claim("society_scope", user.SocietyId.ToString()));
        }

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddMinutes(_jwtSettings.ExpiryMinutes),
            Issuer = _jwtSettings.Issuer,
            Audience = _jwtSettings.Audience,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(key), 
                SecurityAlgorithms.HmacSha256Signature)
        };

        var token = tokenHandler.CreateToken(tokenDescriptor);
        return tokenHandler.WriteToken(token);
    }

    public string GenerateRefreshToken()
    {
        var randomNumber = new byte[64];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(randomNumber);
        return Convert.ToBase64String(randomNumber);
    }

    public ClaimsPrincipal? GetPrincipalFromExpiredToken(string token)
    {
        var tokenValidationParameters = new TokenValidationParameters
        {
            ValidateAudience = false,
            ValidateIssuer = false,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSettings.SecretKey)),
            ValidateLifetime = false
        };

        var tokenHandler = new JwtSecurityTokenHandler();
        try
        {
            var principal = tokenHandler.ValidateToken(token, tokenValidationParameters, out SecurityToken securityToken);
            
            if (securityToken is not JwtSecurityToken jwtSecurityToken || 
                !jwtSecurityToken.Header.Alg.Equals(SecurityAlgorithms.HmacSha256, StringComparison.InvariantCultureIgnoreCase))
            {
                return null;
            }

            return principal;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error validating expired token");
            return null;
        }
    }

    public bool ValidateToken(string token)
    {
        var tokenHandler = new JwtSecurityTokenHandler();
        var key = Encoding.ASCII.GetBytes(_jwtSettings.SecretKey);

        try
        {
            tokenHandler.ValidateToken(token, new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(key),
                ValidateIssuer = true,
                ValidIssuer = _jwtSettings.Issuer,
                ValidateAudience = true,
                ValidAudience = _jwtSettings.Audience,
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero
            }, out SecurityToken validatedToken);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Token validation failed");
            return false;
        }
    }
}