using QRCoder;
using System.Security.Cryptography;

namespace Society_Management.Services;

/// <summary>
/// Interface for QR code generation service
/// </summary>
public interface IQrCodeService
{
    /// <summary>
    /// Generate QR code as base64 encoded PNG image
    /// </summary>
    Task<string> GenerateQrCodeBase64Async(string content, int pixelsPerModule = 10);

    /// <summary>
    /// Generate QR code and upload to blob storage
    /// </summary>
    Task<string?> GenerateAndUploadQrCodeAsync(string content, string fileName, int pixelsPerModule = 10);

    /// <summary>
    /// Generate a secure access token
    /// </summary>
    string GenerateAccessToken();

    /// <summary>
    /// Generate a short numeric code for manual entry
    /// </summary>
    string GenerateShortCode(int length = 6);

    /// <summary>
    /// Create QR code content for pre-approval
    /// </summary>
    string CreatePreApprovalQrContent(Guid preApprovalId, string accessToken, Guid societyId);

    /// <summary>
    /// Parse QR code content
    /// </summary>
    (Guid? PreApprovalId, string? AccessToken, Guid? SocietyId) ParsePreApprovalQrContent(string content);
}

/// <summary>
/// QR code generation service using QRCoder library
/// </summary>
public class QrCodeService : IQrCodeService
{
    private readonly IBlobStorageService _blobStorageService;
    private readonly ILogger<QrCodeService> _logger;
    private readonly IConfiguration _configuration;

    private const string QrCodesContainer = "visitor-qrcodes";

    public QrCodeService(
        IBlobStorageService blobStorageService,
        ILogger<QrCodeService> logger,
        IConfiguration configuration)
    {
        _blobStorageService = blobStorageService;
        _logger = logger;
        _configuration = configuration;
    }

    public Task<string> GenerateQrCodeBase64Async(string content, int pixelsPerModule = 10)
    {
        try
        {
            using var qrGenerator = new QRCodeGenerator();
            using var qrCodeData = qrGenerator.CreateQrCode(content, QRCodeGenerator.ECCLevel.M);
            using var qrCode = new PngByteQRCode(qrCodeData);
            
            var qrCodeBytes = qrCode.GetGraphic(pixelsPerModule);
            var base64 = Convert.ToBase64String(qrCodeBytes);
            
            return Task.FromResult($"data:image/png;base64,{base64}");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate QR code");
            throw;
        }
    }

    public async Task<string?> GenerateAndUploadQrCodeAsync(string content, string fileName, int pixelsPerModule = 10)
    {
        try
        {
            using var qrGenerator = new QRCodeGenerator();
            using var qrCodeData = qrGenerator.CreateQrCode(content, QRCodeGenerator.ECCLevel.M);
            using var qrCode = new PngByteQRCode(qrCodeData);
            
            var qrCodeBytes = qrCode.GetGraphic(pixelsPerModule);
            using var stream = new MemoryStream(qrCodeBytes);
            
            var blobPath = $"qrcodes/{fileName}";
            var result = await _blobStorageService.UploadFileAsync(
                QrCodesContainer, blobPath, stream, "image/png");

            return result.Success ? result.FileUrl : null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate and upload QR code");
            return null;
        }
    }

    public string GenerateAccessToken()
    {
        // Generate a 32-byte (256-bit) random token
        var tokenBytes = new byte[32];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(tokenBytes);
        
        // Convert to URL-safe base64
        var token = Convert.ToBase64String(tokenBytes)
            .Replace("+", "-")
            .Replace("/", "_")
            .TrimEnd('=');
        
        return token;
    }

    public string GenerateShortCode(int length = 6)
    {
        // Generate a numeric short code
        var codeBytes = new byte[4];
        using var rng = RandomNumberGenerator.Create();
        rng.GetBytes(codeBytes);
        
        var number = Math.Abs(BitConverter.ToInt32(codeBytes, 0));
        var code = (number % (int)Math.Pow(10, length)).ToString($"D{length}");
        
        return code;
    }

    public string CreatePreApprovalQrContent(Guid preApprovalId, string accessToken, Guid societyId)
    {
        // Create a structured QR content that can be parsed
        // Format: VISITOR|{preApprovalId}|{accessToken}|{societyId}
        return $"VISITOR|{preApprovalId}|{accessToken}|{societyId}";
    }

    public (Guid? PreApprovalId, string? AccessToken, Guid? SocietyId) ParsePreApprovalQrContent(string content)
    {
        try
        {
            if (string.IsNullOrEmpty(content))
                return (null, null, null);

            var parts = content.Split('|');
            
            if (parts.Length != 4 || parts[0] != "VISITOR")
                return (null, null, null);

            if (!Guid.TryParse(parts[1], out var preApprovalId))
                return (null, null, null);

            var accessToken = parts[2];

            if (!Guid.TryParse(parts[3], out var societyId))
                return (null, null, null);

            return (preApprovalId, accessToken, societyId);
        }
        catch
        {
            return (null, null, null);
        }
    }
}
