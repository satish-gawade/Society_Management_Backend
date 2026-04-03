namespace Society_Management.Models.Configuration;

/// <summary>
/// Azure Key Vault configuration settings
/// </summary>
public class KeyVaultSettings
{
    /// <summary>
    /// Key Vault URI (e.g., https://your-vault.vault.azure.net/)
    /// </summary>
    public string VaultUri { get; set; } = string.Empty;

    /// <summary>
    /// Whether to use Key Vault for secrets
    /// </summary>
    public bool Enabled { get; set; } = false;

    /// <summary>
    /// Whether to use Managed Identity for authentication
    /// </summary>
    public bool UseManagedIdentity { get; set; } = true;

    /// <summary>
    /// Client ID for service principal authentication (when not using Managed Identity)
    /// </summary>
    public string? ClientId { get; set; }

    /// <summary>
    /// Client Secret for service principal authentication (when not using Managed Identity)
    /// </summary>
    public string? ClientSecret { get; set; }

    /// <summary>
    /// Tenant ID for Azure AD
    /// </summary>
    public string? TenantId { get; set; }

    /// <summary>
    /// Cache duration for secrets in minutes
    /// </summary>
    public int CacheDurationMinutes { get; set; } = 30;

    /// <summary>
    /// Reload interval for configuration refresh
    /// </summary>
    public int ReloadIntervalMinutes { get; set; } = 5;
}

/// <summary>
/// Encryption settings for data protection
/// </summary>
public class EncryptionSettings
{
    /// <summary>
    /// Enable encryption features
    /// </summary>
    public bool Enabled { get; set; } = true;

    /// <summary>
    /// Data protection key name in Key Vault
    /// </summary>
    public string DataProtectionKeyName { get; set; } = "DataProtectionKey";

    /// <summary>
    /// Key rotation interval in days
    /// </summary>
    public int KeyRotationDays { get; set; } = 90;

    /// <summary>
    /// Algorithm for symmetric encryption
    /// </summary>
    public string SymmetricAlgorithm { get; set; } = "AES-256-GCM";

    /// <summary>
    /// Enable field-level encryption for sensitive data
    /// </summary>
    public bool FieldLevelEncryptionEnabled { get; set; } = true;

    /// <summary>
    /// Fields to encrypt (comma-separated)
    /// </summary>
    public List<string> EncryptedFields { get; set; } = 
    [
        "IdProofNumber",
        "BankAccountNumber",
        "PanNumber",
        "AadhaarNumber"
    ];
}

/// <summary>
/// TLS/SSL security settings
/// </summary>
public class TlsSettings
{
    /// <summary>
    /// Enforce HTTPS
    /// </summary>
    public bool EnforceHttps { get; set; } = true;

    /// <summary>
    /// Minimum TLS version
    /// </summary>
    public string MinimumTlsVersion { get; set; } = "1.2";

    /// <summary>
    /// Enable HSTS (HTTP Strict Transport Security)
    /// </summary>
    public bool EnableHsts { get; set; } = true;

    /// <summary>
    /// HSTS max age in days
    /// </summary>
    public int HstsMaxAgeDays { get; set; } = 365;

    /// <summary>
    /// Include subdomains in HSTS
    /// </summary>
    public bool HstsIncludeSubdomains { get; set; } = true;

    /// <summary>
    /// Enable HSTS preload
    /// </summary>
    public bool HstsPreload { get; set; } = false;

    /// <summary>
    /// Allowed TLS cipher suites
    /// </summary>
    public List<string> AllowedCipherSuites { get; set; } =
    [
        "TLS_AES_256_GCM_SHA384",
        "TLS_AES_128_GCM_SHA256",
        "TLS_CHACHA20_POLY1305_SHA256"
    ];
}

/// <summary>
/// Database security settings
/// </summary>
public class DatabaseSecuritySettings
{
    /// <summary>
    /// Enable Transparent Data Encryption (TDE)
    /// Note: This is configured at the SQL Server level, not application level
    /// </summary>
    public bool TdeEnabled { get; set; } = true;

    /// <summary>
    /// Enable Always Encrypted for sensitive columns
    /// </summary>
    public bool AlwaysEncryptedEnabled { get; set; } = false;

    /// <summary>
    /// Column Master Key name for Always Encrypted
    /// </summary>
    public string? ColumnMasterKeyName { get; set; }

    /// <summary>
    /// Connection string encryption mode
    /// </summary>
    public string EncryptionMode { get; set; } = "Strict";

    /// <summary>
    /// Enable connection string encryption
    /// </summary>
    public bool EncryptConnection { get; set; } = true;

    /// <summary>
    /// Trust server certificate (should be false in production)
    /// </summary>
    public bool TrustServerCertificate { get; set; } = false;
}

/// <summary>
/// Blob storage security settings
/// </summary>
public class BlobSecuritySettings
{
    /// <summary>
    /// Enable Server-Side Encryption (SSE)
    /// Note: This is always enabled by default in Azure
    /// </summary>
    public bool SseEnabled { get; set; } = true;

    /// <summary>
    /// Encryption key source: Microsoft, CustomerManaged
    /// </summary>
    public string KeySource { get; set; } = "Microsoft";

    /// <summary>
    /// Key Vault Key URI for customer-managed keys
    /// </summary>
    public string? CustomerManagedKeyUri { get; set; }

    /// <summary>
    /// Enable infrastructure encryption (double encryption)
    /// </summary>
    public bool InfrastructureEncryptionEnabled { get; set; } = false;

    /// <summary>
    /// Require secure transfer (HTTPS only)
    /// </summary>
    public bool RequireSecureTransfer { get; set; } = true;

    /// <summary>
    /// Minimum TLS version for blob storage
    /// </summary>
    public string MinimumTlsVersion { get; set; } = "TLS1_2";

    /// <summary>
    /// Enable blob versioning for data recovery
    /// </summary>
    public bool VersioningEnabled { get; set; } = true;

    /// <summary>
    /// Enable soft delete for blob recovery
    /// </summary>
    public bool SoftDeleteEnabled { get; set; } = true;

    /// <summary>
    /// Soft delete retention days
    /// </summary>
    public int SoftDeleteRetentionDays { get; set; } = 30;
}

/// <summary>
/// Secret names in Key Vault
/// </summary>
public static class SecretNames
{
    public const string JwtSecretKey = "JwtSecretKey";
    public const string DatabaseConnectionString = "DatabaseConnectionString";
    public const string BlobStorageConnectionString = "BlobStorageConnectionString";
    public const string SmsApiKey = "SmsApiKey";
    public const string EmailPassword = "EmailPassword";
    public const string PaymentGatewayApiKey = "PaymentGatewayApiKey";
    public const string PaymentGatewaySecret = "PaymentGatewaySecret";
    public const string DataProtectionKey = "DataProtectionKey";
    public const string EncryptionKey = "EncryptionKey";
}

/// <summary>
/// Complete security configuration
/// </summary>
public class SecuritySettings
{
    public KeyVaultSettings KeyVault { get; set; } = new();
    public EncryptionSettings Encryption { get; set; } = new();
    public TlsSettings Tls { get; set; } = new();
    public DatabaseSecuritySettings Database { get; set; } = new();
    public BlobSecuritySettings BlobStorage { get; set; } = new();
}
