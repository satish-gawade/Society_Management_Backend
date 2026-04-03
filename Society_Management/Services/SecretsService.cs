using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Society_Management.Models.Configuration;
using System.Security.Cryptography;
using System.Text;

namespace Society_Management.Services;

/// <summary>
/// Secrets management service interface
/// </summary>
public interface ISecretsService
{
    /// <summary>
    /// Get a secret value by name
    /// </summary>
    Task<string?> GetSecretAsync(string secretName);

    /// <summary>
    /// Set a secret value
    /// </summary>
    Task<bool> SetSecretAsync(string secretName, string secretValue);

    /// <summary>
    /// Delete a secret
    /// </summary>
    Task<bool> DeleteSecretAsync(string secretName);

    /// <summary>
    /// Check if Key Vault is available
    /// </summary>
    Task<bool> IsKeyVaultAvailableAsync();

    /// <summary>
    /// Encrypt a value using the data protection key
    /// </summary>
    string Encrypt(string plainText);

    /// <summary>
    /// Decrypt a value using the data protection key
    /// </summary>
    string Decrypt(string cipherText);

    /// <summary>
    /// Generate a cryptographically secure random key
    /// </summary>
    string GenerateSecureKey(int lengthBytes = 32);
}

/// <summary>
/// Secrets management service implementation
/// Note: For full Azure Key Vault support, install:
/// - Azure.Identity
/// - Azure.Security.KeyVault.Secrets
/// - Azure.Extensions.AspNetCore.Configuration.Secrets
/// </summary>
public class SecretsService : ISecretsService
{
    private readonly ILogger<SecretsService> _logger;
    private readonly IConfiguration _configuration;
    private readonly IMemoryCache _cache;
    private readonly KeyVaultSettings _keyVaultSettings;
    private readonly EncryptionSettings _encryptionSettings;
    private byte[]? _encryptionKey;

    public SecretsService(
        ILogger<SecretsService> logger,
        IConfiguration configuration,
        IMemoryCache cache,
        IOptions<KeyVaultSettings> keyVaultSettings,
        IOptions<EncryptionSettings> encryptionSettings)
    {
        _logger = logger;
        _configuration = configuration;
        _cache = cache;
        _keyVaultSettings = keyVaultSettings.Value;
        _encryptionSettings = encryptionSettings.Value;

        InitializeEncryptionKey();

        if (_keyVaultSettings.Enabled)
        {
            _logger.LogWarning(
                "Key Vault is configured but Azure SDK packages are not installed. " +
                "Install Azure.Identity and Azure.Security.KeyVault.Secrets for full Key Vault support. " +
                "Falling back to configuration-based secrets.");
        }
    }

    private void InitializeEncryptionKey()
    {
        if (!_encryptionSettings.Enabled)
        {
            _logger.LogInformation("Field-level encryption is disabled");
            return;
        }

        try
        {
            // Get key from configuration
            var configKey = _configuration["Encryption:Key"];
            if (!string.IsNullOrEmpty(configKey))
            {
                _encryptionKey = Convert.FromBase64String(configKey);
                _logger.LogInformation("Encryption key loaded from configuration");
                return;
            }

            // Generate a new key if none exists (for development only)
            _encryptionKey = GenerateSecureKeyBytes(32);
            _logger.LogWarning(
                "Generated temporary encryption key. " +
                "For production, store the key in Azure Key Vault or Encryption:Key configuration.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to initialize encryption key");
            // Generate fallback key for development
            _encryptionKey = GenerateSecureKeyBytes(32);
        }
    }

    public Task<string?> GetSecretAsync(string secretName)
    {
        // Check cache first
        var cacheKey = $"secret:{secretName}";
        if (_cache.TryGetValue(cacheKey, out string? cachedValue))
        {
            return Task.FromResult(cachedValue);
        }

        // Get from configuration
        var configValue = _configuration[$"Secrets:{secretName}"];
        if (!string.IsNullOrEmpty(configValue))
        {
            // Cache the value
            _cache.Set(cacheKey, configValue, TimeSpan.FromMinutes(_keyVaultSettings.CacheDurationMinutes));
            return Task.FromResult<string?>(configValue);
        }

        // Try common configuration paths
        var paths = new[]
        {
            secretName,
            $"Security:{secretName}",
            $"ConnectionStrings:{secretName}"
        };

        foreach (var path in paths)
        {
            var value = _configuration[path];
            if (!string.IsNullOrEmpty(value))
            {
                _cache.Set(cacheKey, value, TimeSpan.FromMinutes(_keyVaultSettings.CacheDurationMinutes));
                return Task.FromResult<string?>(value);
            }
        }

        return Task.FromResult<string?>(null);
    }

    public Task<bool> SetSecretAsync(string secretName, string secretValue)
    {
        // Without Key Vault, we can only cache secrets in memory
        _logger.LogWarning(
            "SetSecretAsync called but Key Vault is not available. " +
            "Secrets can only be stored in memory cache.");

        var cacheKey = $"secret:{secretName}";
        _cache.Set(cacheKey, secretValue, TimeSpan.FromMinutes(_keyVaultSettings.CacheDurationMinutes));

        return Task.FromResult(true);
    }

    public Task<bool> DeleteSecretAsync(string secretName)
    {
        // Without Key Vault, we can only remove from cache
        var cacheKey = $"secret:{secretName}";
        _cache.Remove(cacheKey);

        _logger.LogWarning(
            "DeleteSecretAsync called but Key Vault is not available. " +
            "Only removed from memory cache.");

        return Task.FromResult(true);
    }

    public Task<bool> IsKeyVaultAvailableAsync()
    {
        // Key Vault integration requires Azure SDK packages
        return Task.FromResult(false);
    }

    public string Encrypt(string plainText)
    {
        if (string.IsNullOrEmpty(plainText))
            return plainText;

        if (_encryptionKey == null)
            throw new InvalidOperationException("Encryption key not initialized");

        try
        {
            using var aes = Aes.Create();
            aes.Key = _encryptionKey;
            aes.GenerateIV();

            using var encryptor = aes.CreateEncryptor();
            var plainBytes = Encoding.UTF8.GetBytes(plainText);
            var encryptedBytes = encryptor.TransformFinalBlock(plainBytes, 0, plainBytes.Length);

            // Combine IV and encrypted data
            var result = new byte[aes.IV.Length + encryptedBytes.Length];
            Buffer.BlockCopy(aes.IV, 0, result, 0, aes.IV.Length);
            Buffer.BlockCopy(encryptedBytes, 0, result, aes.IV.Length, encryptedBytes.Length);

            return Convert.ToBase64String(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Encryption failed");
            throw;
        }
    }

    public string Decrypt(string cipherText)
    {
        if (string.IsNullOrEmpty(cipherText))
            return cipherText;

        if (_encryptionKey == null)
            throw new InvalidOperationException("Encryption key not initialized");

        try
        {
            var fullCipher = Convert.FromBase64String(cipherText);

            using var aes = Aes.Create();
            aes.Key = _encryptionKey;

            // Extract IV and encrypted data
            var iv = new byte[aes.IV.Length];
            var cipher = new byte[fullCipher.Length - iv.Length];

            Buffer.BlockCopy(fullCipher, 0, iv, 0, iv.Length);
            Buffer.BlockCopy(fullCipher, iv.Length, cipher, 0, cipher.Length);

            aes.IV = iv;

            using var decryptor = aes.CreateDecryptor();
            var plainBytes = decryptor.TransformFinalBlock(cipher, 0, cipher.Length);

            return Encoding.UTF8.GetString(plainBytes);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Decryption failed");
            throw;
        }
    }

    public string GenerateSecureKey(int lengthBytes = 32)
    {
        return Convert.ToBase64String(GenerateSecureKeyBytes(lengthBytes));
    }

    private static byte[] GenerateSecureKeyBytes(int lengthBytes)
    {
        var key = new byte[lengthBytes];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(key);
        return key;
    }
}

/// <summary>
/// Extension methods for security configuration
/// </summary>
public static class SecurityServiceExtensions
{
    /// <summary>
    /// Add Azure Key Vault configuration provider
    /// Note: Requires Azure.Extensions.AspNetCore.Configuration.Secrets package
    /// </summary>
    public static IConfigurationBuilder AddAzureKeyVaultIfConfigured(
        this IConfigurationBuilder builder,
        IConfiguration configuration)
    {
        var keyVaultSettings = configuration.GetSection("Security:KeyVault").Get<KeyVaultSettings>();

        if (keyVaultSettings?.Enabled == true && !string.IsNullOrEmpty(keyVaultSettings.VaultUri))
        {
            // Key Vault integration requires these packages:
            // - Azure.Identity
            // - Azure.Security.KeyVault.Secrets
            // - Azure.Extensions.AspNetCore.Configuration.Secrets
            //
            // When packages are installed, uncomment this code:
            /*
            try
            {
                Azure.Core.TokenCredential credential;

                if (keyVaultSettings.UseManagedIdentity)
                {
                    credential = new Azure.Identity.DefaultAzureCredential();
                }
                else if (!string.IsNullOrEmpty(keyVaultSettings.ClientId) &&
                         !string.IsNullOrEmpty(keyVaultSettings.ClientSecret) &&
                         !string.IsNullOrEmpty(keyVaultSettings.TenantId))
                {
                    credential = new Azure.Identity.ClientSecretCredential(
                        keyVaultSettings.TenantId,
                        keyVaultSettings.ClientId,
                        keyVaultSettings.ClientSecret);
                }
                else
                {
                    credential = new Azure.Identity.DefaultAzureCredential();
                }

                builder.AddAzureKeyVault(
                    new Uri(keyVaultSettings.VaultUri),
                    credential,
                    new Azure.Extensions.AspNetCore.Configuration.Secrets.AzureKeyVaultConfigurationOptions
                    {
                        ReloadInterval = TimeSpan.FromMinutes(keyVaultSettings.ReloadIntervalMinutes)
                    });
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Warning: Failed to configure Azure Key Vault: {ex.Message}");
            }
            */

            Console.WriteLine(
                "Azure Key Vault is configured but Azure SDK packages are not installed. " +
                "Install the required packages for Key Vault integration.");
        }

        return builder;
    }

    /// <summary>
    /// Add security services to DI container
    /// </summary>
    public static IServiceCollection AddSecurityServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Configure settings
        services.Configure<KeyVaultSettings>(configuration.GetSection("Security:KeyVault"));
        services.Configure<EncryptionSettings>(configuration.GetSection("Security:Encryption"));
        services.Configure<TlsSettings>(configuration.GetSection("Security:Tls"));
        services.Configure<DatabaseSecuritySettings>(configuration.GetSection("Security:Database"));
        services.Configure<BlobSecuritySettings>(configuration.GetSection("Security:BlobStorage"));

        // Register services
        services.AddSingleton<ISecretsService, SecretsService>();

        return services;
    }
}
