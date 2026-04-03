# Encryption & Secrets Management Documentation

## Overview

This document describes the security and compliance features for data protection in the Society Management System, including TLS/HTTPS enforcement, database encryption (TDE), blob storage encryption (SSE), Azure Key Vault integration, and managed identity authentication.

## Architecture

```
┌─────────────────────────────────────────────────────────────────────┐
│                        Security Layers                              │
├─────────────────────────────────────────────────────────────────────┤
│                                                                     │
│  ┌─────────────────┐    ┌─────────────────┐    ┌─────────────────┐ │
│  │   TLS 1.2+      │    │  HTTPS/HSTS     │    │ Security Headers│ │
│  │   (Transport)   │    │  (Enforcement)  │    │ (CSP, X-Frame)  │ │
│  └─────────────────┘    └─────────────────┘    └─────────────────┘ │
│                                                                     │
│  ┌─────────────────────────────────────────────────────────────────┐│
│  │                    Azure Key Vault                              ││
│  │  ┌──────────┐  ┌──────────┐  ┌──────────┐  ┌──────────┐        ││
│  │  │JWT Secret│  │ DB Conn  │  │ API Keys │  │Encryption│        ││
│  │  │   Key    │  │  String  │  │          │  │   Keys   │        ││
│  │  └──────────┘  └──────────┘  └──────────┘  └──────────┘        ││
│  └─────────────────────────────────────────────────────────────────┘│
│                              ↑                                      │
│                    Managed Identity                                 │
│                              ↓                                      │
│  ┌─────────────────────────────────────────────────────────────────┐│
│  │                      Application                                ││
│  │  ┌──────────────┐    ┌──────────────┐    ┌──────────────┐      ││
│  │  │ SecretsService│    │EncryptService│    │SecurityConfig│      ││
│  │  └──────────────┘    └──────────────┘    └──────────────┘      ││
│  └─────────────────────────────────────────────────────────────────┘│
│                              ↓                                      │
│  ┌─────────────────┐    ┌─────────────────┐    ┌─────────────────┐ │
│  │   SQL Server    │    │   Blob Storage  │    │   App Insights  │ │
│  │   TDE Enabled   │    │   SSE Enabled   │    │   Encrypted     │ │
│  └─────────────────┘    └─────────────────┘    └─────────────────┘ │
│                                                                     │
└─────────────────────────────────────────────────────────────────────┘
```

## Components

### 1. TLS/HTTPS Configuration

**Location:** `appsettings.json` → `Security:Tls`

```json
{
  "Security": {
    "Tls": {
      "EnforceHttps": true,
      "MinimumTlsVersion": "1.2",
      "EnableHsts": true,
      "HstsMaxAgeDays": 365,
      "HstsIncludeSubdomains": true,
      "HstsPreload": false
    }
  }
}
```

**Features:**
- HTTPS redirection enforced
- Minimum TLS 1.2 required
- HTTP Strict Transport Security (HSTS) enabled
- Security headers automatically added:
  - `X-Content-Type-Options: nosniff`
  - `X-Frame-Options: DENY`
  - `X-XSS-Protection: 1; mode=block`
  - `Referrer-Policy: strict-origin-when-cross-origin`
  - `Content-Security-Policy` (in production)

### 2. Azure Key Vault Integration

**Location:** `appsettings.json` → `Security:KeyVault`

```json
{
  "Security": {
    "KeyVault": {
      "Enabled": true,
      "VaultUri": "https://your-vault.vault.azure.net/",
      "UseManagedIdentity": true,
      "CacheDurationMinutes": 30,
      "ReloadIntervalMinutes": 5
    }
  }
}
```

**Required NuGet Packages:**
```xml
<PackageReference Include="Azure.Identity" Version="1.10.4" />
<PackageReference Include="Azure.Security.KeyVault.Secrets" Version="4.5.0" />
<PackageReference Include="Azure.Extensions.AspNetCore.Configuration.Secrets" Version="1.3.0" />
```

**Managed Identity Setup (Azure):**
1. Enable System-assigned Managed Identity on your App Service/VM
2. Grant Key Vault access:
   ```bash
   az keyvault set-policy --name your-vault \
     --object-id <managed-identity-object-id> \
     --secret-permissions get list
   ```

**Service Principal Setup (Alternative):**
```json
{
  "Security": {
    "KeyVault": {
      "Enabled": true,
      "VaultUri": "https://your-vault.vault.azure.net/",
      "UseManagedIdentity": false,
      "ClientId": "your-app-client-id",
      "ClientSecret": "your-client-secret",
      "TenantId": "your-tenant-id"
    }
  }
}
```

### 3. Field-Level Encryption

**Location:** `appsettings.json` → `Security:Encryption`

```json
{
  "Security": {
    "Encryption": {
      "Enabled": true,
      "FieldLevelEncryptionEnabled": true,
      "SymmetricAlgorithm": "AES-256",
      "EncryptedFields": [
        "IdProofNumber",
        "BankAccountNumber",
        "PanNumber",
        "AadhaarNumber"
      ]
    }
  }
}
```

**Usage in Code:**
```csharp
// Inject ISecretsService
private readonly ISecretsService _secretsService;

// Encrypt sensitive data before storing
var encrypted = _secretsService.Encrypt(plainText);

// Decrypt when reading
var decrypted = _secretsService.Decrypt(encrypted);

// Generate secure keys
var key = _secretsService.GenerateSecureKey(32);
```

### 4. Database Security (SQL TDE)

**Location:** `appsettings.json` → `Security:Database`

```json
{
  "Security": {
    "Database": {
      "TdeEnabled": true,
      "AlwaysEncryptedEnabled": false,
      "EncryptConnection": true,
      "TrustServerCertificate": false
    }
  }
}
```

**Connection String (Production):**
```
Server=your-server.database.windows.net;
Database=SocietyManagement;
Authentication=Active Directory Managed Identity;
Encrypt=True;
TrustServerCertificate=False;
```

**Enable TDE on Azure SQL:**
```bash
az sql db tde set --database YourDatabase \
  --server YourServer \
  --resource-group YourResourceGroup \
  --status Enabled
```

### 5. Blob Storage Encryption (SSE)

**Location:** `appsettings.json` → `Security:BlobStorage`

```json
{
  "Security": {
    "BlobStorage": {
      "SseEnabled": true,
      "KeySource": "Microsoft",
      "RequireSecureTransfer": true,
      "MinimumTlsVersion": "TLS1_2",
      "SoftDeleteEnabled": true,
      "SoftDeleteRetentionDays": 30
    }
  }
}
```

**Customer-Managed Keys (CMK):**
```json
{
  "Security": {
    "BlobStorage": {
      "SseEnabled": true,
      "KeySource": "CustomerManaged",
      "CustomerManagedKeyUri": "https://your-vault.vault.azure.net/keys/blob-key"
    }
  }
}
```

**Configure via Azure CLI:**
```bash
# Enable require secure transfer
az storage account update --name youraccount \
  --resource-group yourgroup \
  --https-only true \
  --min-tls-version TLS1_2

# Enable soft delete
az storage blob service-properties delete-policy update \
  --account-name youraccount \
  --enable true \
  --days-retained 30
```

## API Endpoints

### Security Status

**GET** `/api/security/status`

Returns current security configuration status:
```json
{
  "success": true,
  "data": {
    "keyVault": {
      "enabled": true,
      "available": true,
      "vaultUri": "https://your-vault.vault.azure.net/***",
      "usingManagedIdentity": true
    },
    "encryption": {
      "enabled": true,
      "fieldLevelEncryptionEnabled": true,
      "algorithm": "AES-256",
      "encryptedFieldsCount": 4
    },
    "tls": {
      "enforceHttps": true,
      "minimumVersion": "1.2",
      "hstsEnabled": true,
      "hstsMaxAgeDays": 365
    }
  }
}
```

### Test Key Vault

**GET** `/api/security/keyvault/test`

Tests Key Vault connectivity.

### Test Encryption

**POST** `/api/security/encrypt/test`

Tests encryption/decryption:
```json
{
  "plainText": "test value"
}
```

### Generate Secure Key

**POST** `/api/security/keys/generate?lengthBytes=32`

Generates a cryptographically secure key.

### Security Recommendations

**GET** `/api/security/recommendations`

Returns security recommendations based on current configuration.

## Secrets to Store in Key Vault

| Secret Name | Description | Example |
|------------|-------------|---------|
| `JwtSecretKey` | JWT signing key | 256-bit base64 key |
| `DatabaseConnectionString` | SQL connection string | Full connection string |
| `BlobStorageConnectionString` | Blob storage connection | Full connection string |
| `SmsApiKey` | SMS service API key | Service-specific |
| `EmailPassword` | SMTP password | App password |
| `PaymentGatewayApiKey` | Payment gateway key | Service-specific |
| `EncryptionKey` | Field encryption key | 256-bit base64 key |

## Production Deployment Checklist

### Pre-Deployment

- [ ] Enable Azure Key Vault
- [ ] Configure Managed Identity
- [ ] Store all secrets in Key Vault
- [ ] Remove secrets from appsettings files
- [ ] Enable TDE on SQL Database
- [ ] Configure blob storage encryption
- [ ] Set `TrustServerCertificate: false`

### Infrastructure

- [ ] Configure HTTPS certificate
- [ ] Enable minimum TLS 1.2
- [ ] Configure Web Application Firewall (WAF)
- [ ] Enable DDoS protection
- [ ] Configure private endpoints (if applicable)

### Application

- [ ] Enable HSTS
- [ ] Configure CSP headers
- [ ] Enable audit logging
- [ ] Configure rate limiting
- [ ] Review CORS settings

### Monitoring

- [ ] Enable Application Insights
- [ ] Configure security alerts
- [ ] Enable Azure Defender
- [ ] Set up log analytics

## Compliance Considerations

### GDPR

- Field-level encryption for PII
- Audit logging for data access
- Soft delete for data recovery
- Data retention policies

### SOC 2

- Access control via Managed Identity
- Encryption at rest (TDE, SSE)
- Encryption in transit (TLS 1.2+)
- Audit trails

### PCI DSS (if applicable)

- Strong cryptography (AES-256)
- Key management via Key Vault
- Secure transmission
- Access logging

## Troubleshooting

### Key Vault Connection Issues

1. Verify Managed Identity is enabled
2. Check Key Vault access policies
3. Verify network connectivity (firewall rules)
4. Check Key Vault URI format

### Encryption Errors

1. Verify encryption key is properly initialized
2. Check key length (must be 256 bits for AES-256)
3. Ensure data is base64 encoded correctly

### TLS Issues

1. Verify certificate is valid
2. Check TLS version compatibility
3. Review cipher suite configuration

## Security Best Practices

1. **Never store secrets in code or config files**
2. **Use Managed Identity whenever possible**
3. **Rotate keys regularly (90 days recommended)**
4. **Enable all audit logging**
5. **Monitor for security alerts**
6. **Keep all packages updated**
7. **Use least-privilege access**
8. **Enable multi-factor authentication for admin access**
