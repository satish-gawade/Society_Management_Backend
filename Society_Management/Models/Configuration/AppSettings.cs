namespace Society_Management.Models.Configuration;

public class JwtSettings
{
    public string SecretKey { get; set; } = string.Empty;
    public string Issuer { get; set; } = string.Empty;
    public string Audience { get; set; } = string.Empty;
    public int ExpiryMinutes { get; set; } = 60;
    public int RefreshTokenExpiryDays { get; set; } = 7;
}

public class OtpSettings
{
    public int ExpiryMinutes { get; set; } = 5;
    public int MaxAttempts { get; set; } = 5;
    public int CooldownMinutes { get; set; } = 30;
}

public class CredentialLoginSettings
{
    public bool EnableCredentialLogin { get; set; } = false;
    public bool AdminOnlyCredentialLogin { get; set; } = true;
    public int PasswordMinLength { get; set; } = 8;
    public bool RequireUppercase { get; set; } = true;
    public bool RequireLowercase { get; set; } = true;
    public bool RequireNumbers { get; set; } = true;
    public bool RequireSpecialChars { get; set; } = true;
    public int PasswordExpiryDays { get; set; } = 90;
    public int MaxPasswordHistory { get; set; } = 5;
}

public class SmsSettings
{
    public string ApiKey { get; set; } = string.Empty;
    public string SenderId { get; set; } = string.Empty;
    public string TemplateId { get; set; } = string.Empty;
}

public class EmailSettings
{
    public string SmtpHost { get; set; } = string.Empty;
    public int SmtpPort { get; set; } = 587;
    public string FromEmail { get; set; } = string.Empty;
    public string FromName { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

public class FileStorageSettings
{
    public string BasePath { get; set; } = "wwwroot/uploads";
    public int MaxFileSizeMB { get; set; } = 10;
    public List<string> AllowedExtensions { get; set; } = new List<string>();
}

public class BlobStorageSettings
{
    public string ConnectionString { get; set; } = string.Empty;
    public string ProfilePhotosContainer { get; set; } = "profile-photos";
    public int SasTokenExpiryHours { get; set; } = 24;
    public int MaxFileSizeMB { get; set; } = 10;
    public int MaxImageWidth { get; set; } = 2048;
    public int MaxImageHeight { get; set; } = 2048;
    public int MinImageWidth { get; set; } = 100;
    public int MinImageHeight { get; set; } = 100;
    public int ImageQuality { get; set; } = 85;
    public int ProcessedImageMaxWidth { get; set; } = 800;
    public int ProcessedImageMaxHeight { get; set; } = 800;
    public List<string> AllowedMimeTypes { get; set; } = new List<string> 
    { 
        "image/jpeg", 
        "image/jpg", 
        "image/png", 
        "image/webp" 
    };
    public List<string> AllowedExtensions { get; set; } = new List<string> 
    { 
        ".jpg", 
        ".jpeg", 
        ".png", 
        ".webp" 
    };
}