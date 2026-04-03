using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Society_Management.Models.Configuration;
using Society_Management.Services;

namespace Society_Management.Controllers;

/// <summary>
/// Security management API for encryption and secrets
/// </summary>
[ApiController]
[Route("api/security")]
[Authorize(Policy = "SuperAdmin")]
public class SecurityController : ControllerBase
{
    private readonly ISecretsService _secretsService;
    private readonly ILogger<SecurityController> _logger;
    private readonly KeyVaultSettings _keyVaultSettings;
    private readonly EncryptionSettings _encryptionSettings;
    private readonly TlsSettings _tlsSettings;

    public SecurityController(
        ISecretsService secretsService,
        ILogger<SecurityController> logger,
        IOptions<KeyVaultSettings> keyVaultSettings,
        IOptions<EncryptionSettings> encryptionSettings,
        IOptions<TlsSettings> tlsSettings)
    {
        _secretsService = secretsService;
        _logger = logger;
        _keyVaultSettings = keyVaultSettings.Value;
        _encryptionSettings = encryptionSettings.Value;
        _tlsSettings = tlsSettings.Value;
    }

    /// <summary>
    /// Get security configuration status
    /// </summary>
    [HttpGet("status")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSecurityStatus()
    {
        try
        {
            var keyVaultAvailable = await _secretsService.IsKeyVaultAvailableAsync();

            var status = new SecurityStatusDto
            {
                KeyVault = new KeyVaultStatusDto
                {
                    Enabled = _keyVaultSettings.Enabled,
                    Available = keyVaultAvailable,
                    VaultUri = _keyVaultSettings.Enabled ? MaskUri(_keyVaultSettings.VaultUri) : null,
                    UsingManagedIdentity = _keyVaultSettings.UseManagedIdentity
                },
                Encryption = new EncryptionStatusDto
                {
                    Enabled = _encryptionSettings.Enabled,
                    FieldLevelEncryptionEnabled = _encryptionSettings.FieldLevelEncryptionEnabled,
                    Algorithm = _encryptionSettings.SymmetricAlgorithm,
                    EncryptedFieldsCount = _encryptionSettings.EncryptedFields.Count
                },
                Tls = new TlsStatusDto
                {
                    EnforceHttps = _tlsSettings.EnforceHttps,
                    MinimumVersion = _tlsSettings.MinimumTlsVersion,
                    HstsEnabled = _tlsSettings.EnableHsts,
                    HstsMaxAgeDays = _tlsSettings.HstsMaxAgeDays
                },
                CheckedAt = DateTime.UtcNow
            };

            return Ok(new { success = true, data = status });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting security status");
            return StatusCode(500, new { success = false, error = "Failed to get security status" });
        }
    }

    /// <summary>
    /// Test Key Vault connectivity
    /// </summary>
    [HttpGet("keyvault/test")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<IActionResult> TestKeyVaultConnectivity()
    {
        try
        {
            var isAvailable = await _secretsService.IsKeyVaultAvailableAsync();

            return Ok(new
            {
                success = true,
                data = new
                {
                    available = isAvailable,
                    message = isAvailable
                        ? "Key Vault is accessible"
                        : "Key Vault is not accessible or not configured"
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error testing Key Vault connectivity");
            return StatusCode(500, new { success = false, error = "Failed to test Key Vault connectivity" });
        }
    }

    /// <summary>
    /// Encrypt a test value (for testing encryption)
    /// </summary>
    [HttpPost("encrypt/test")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult TestEncryption([FromBody] EncryptTestRequest request)
    {
        try
        {
            if (string.IsNullOrEmpty(request.PlainText))
            {
                return BadRequest(new { success = false, error = "PlainText is required" });
            }

            var encrypted = _secretsService.Encrypt(request.PlainText);
            var decrypted = _secretsService.Decrypt(encrypted);

            return Ok(new
            {
                success = true,
                data = new
                {
                    original = request.PlainText,
                    encrypted = encrypted,
                    decrypted = decrypted,
                    verified = request.PlainText == decrypted
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error testing encryption");
            return StatusCode(500, new { success = false, error = "Failed to test encryption" });
        }
    }

    /// <summary>
    /// Generate a new secure key
    /// </summary>
    [HttpPost("keys/generate")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GenerateSecureKey([FromQuery] int lengthBytes = 32)
    {
        try
        {
            if (lengthBytes < 16 || lengthBytes > 64)
            {
                return BadRequest(new { success = false, error = "Key length must be between 16 and 64 bytes" });
            }

            var key = _secretsService.GenerateSecureKey(lengthBytes);

            return Ok(new
            {
                success = true,
                data = new
                {
                    key = key,
                    lengthBytes = lengthBytes,
                    lengthBits = lengthBytes * 8,
                    warning = "Store this key securely in Azure Key Vault. Do not log or expose it."
                }
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating secure key");
            return StatusCode(500, new { success = false, error = "Failed to generate secure key" });
        }
    }

    /// <summary>
    /// Get TLS/SSL recommendations
    /// </summary>
    [HttpGet("recommendations")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult GetSecurityRecommendations()
    {
        var recommendations = new List<SecurityRecommendationDto>();

        // Key Vault recommendations
        if (!_keyVaultSettings.Enabled)
        {
            recommendations.Add(new SecurityRecommendationDto
            {
                Category = "Secrets Management",
                Priority = "High",
                Title = "Enable Azure Key Vault",
                Description = "Store secrets in Azure Key Vault instead of configuration files",
                Impact = "Critical for production security"
            });
        }

        if (_keyVaultSettings.Enabled && !_keyVaultSettings.UseManagedIdentity)
        {
            recommendations.Add(new SecurityRecommendationDto
            {
                Category = "Authentication",
                Priority = "Medium",
                Title = "Use Managed Identity",
                Description = "Use Managed Identity instead of service principal credentials",
                Impact = "Eliminates need to manage credentials"
            });
        }

        // TLS recommendations
        if (!_tlsSettings.EnforceHttps)
        {
            recommendations.Add(new SecurityRecommendationDto
            {
                Category = "Transport Security",
                Priority = "Critical",
                Title = "Enforce HTTPS",
                Description = "Enable HTTPS enforcement to encrypt all traffic",
                Impact = "Protects data in transit"
            });
        }

        if (!_tlsSettings.EnableHsts)
        {
            recommendations.Add(new SecurityRecommendationDto
            {
                Category = "Transport Security",
                Priority = "High",
                Title = "Enable HSTS",
                Description = "Enable HTTP Strict Transport Security header",
                Impact = "Prevents protocol downgrade attacks"
            });
        }

        if (_tlsSettings.MinimumTlsVersion != "1.2" && _tlsSettings.MinimumTlsVersion != "1.3")
        {
            recommendations.Add(new SecurityRecommendationDto
            {
                Category = "Transport Security",
                Priority = "High",
                Title = "Update Minimum TLS Version",
                Description = "Set minimum TLS version to 1.2 or 1.3",
                Impact = "Prevents use of vulnerable TLS versions"
            });
        }

        // Encryption recommendations
        if (!_encryptionSettings.FieldLevelEncryptionEnabled)
        {
            recommendations.Add(new SecurityRecommendationDto
            {
                Category = "Data Protection",
                Priority = "Medium",
                Title = "Enable Field-Level Encryption",
                Description = "Encrypt sensitive fields like ID numbers, bank details",
                Impact = "Protects sensitive data at rest"
            });
        }

        return Ok(new
        {
            success = true,
            data = new
            {
                recommendations = recommendations,
                totalCount = recommendations.Count,
                criticalCount = recommendations.Count(r => r.Priority == "Critical"),
                highCount = recommendations.Count(r => r.Priority == "High"),
                mediumCount = recommendations.Count(r => r.Priority == "Medium"),
                generatedAt = DateTime.UtcNow
            }
        });
    }

    private static string MaskUri(string uri)
    {
        if (string.IsNullOrEmpty(uri))
            return uri;

        try
        {
            var parsedUri = new Uri(uri);
            return $"{parsedUri.Scheme}://{parsedUri.Host}/***";
        }
        catch
        {
            return "***";
        }
    }
}

#region DTOs

public class SecurityStatusDto
{
    public KeyVaultStatusDto KeyVault { get; set; } = new();
    public EncryptionStatusDto Encryption { get; set; } = new();
    public TlsStatusDto Tls { get; set; } = new();
    public DateTime CheckedAt { get; set; }
}

public class KeyVaultStatusDto
{
    public bool Enabled { get; set; }
    public bool Available { get; set; }
    public string? VaultUri { get; set; }
    public bool UsingManagedIdentity { get; set; }
}

public class EncryptionStatusDto
{
    public bool Enabled { get; set; }
    public bool FieldLevelEncryptionEnabled { get; set; }
    public string Algorithm { get; set; } = string.Empty;
    public int EncryptedFieldsCount { get; set; }
}

public class TlsStatusDto
{
    public bool EnforceHttps { get; set; }
    public string MinimumVersion { get; set; } = string.Empty;
    public bool HstsEnabled { get; set; }
    public int HstsMaxAgeDays { get; set; }
}

public class EncryptTestRequest
{
    public string PlainText { get; set; } = string.Empty;
}

public class SecurityRecommendationDto
{
    public string Category { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Impact { get; set; } = string.Empty;
}

#endregion
