using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Azure.Storage.Sas;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Society_Management.Models.Configuration;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Processing;
using SixLabors.ImageSharp.Formats.Jpeg;

namespace Society_Management.Services;

public class BlobFileInfo
{
    public string Name { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public long Size { get; set; }
    public DateTime LastModified { get; set; }
    public string ContentType { get; set; } = string.Empty;
}

public interface IBlobStorageService
{
    Task<string?> UploadProfilePhotoAsync(IFormFile file, Guid userId);
    Task<string?> GenerateSasUrlAsync(string blobName, TimeSpan? expiry = null);
    Task<bool> DeleteProfilePhotoAsync(string blobUrl);
    Task<bool> DeleteProfilePhotoByUserIdAsync(Guid userId);
    bool ValidateImageFile(IFormFile file, out List<string> errors);
    Task<Stream?> ProcessImageAsync(Stream imageStream, int maxWidth = 800, int maxHeight = 800, int quality = 85);

    // General file operations
    Task<(bool Success, string? FileUrl)> UploadFileAsync(string containerName, string blobPath, Stream fileStream, string contentType);
    Task<Stream?> DownloadFileAsync(string containerName, string blobPath);
    Task<bool> DeleteFileAsync(string containerName, string blobPath);
    Task<string?> GetFileDownloadUrlAsync(string fileUrl, TimeSpan expiry);
    Task<BlobFileInfo?> GetFileInfoAsync(string fileUrl);
}

public class BlobStorageService : IBlobStorageService
{
    private readonly BlobServiceClient _blobServiceClient;
    private readonly BlobStorageSettings _settings;
    private readonly ILogger<BlobStorageService> _logger;

    public BlobStorageService(
        BlobServiceClient blobServiceClient,
        IOptions<BlobStorageSettings> settings,
        ILogger<BlobStorageService> logger)
    {
        _blobServiceClient = blobServiceClient;
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task<string?> UploadProfilePhotoAsync(IFormFile file, Guid userId)
    {
        try
        {
            // Validate the image file
            if (!ValidateImageFile(file, out var validationErrors))
            {
                _logger.LogWarning("Image validation failed for user {UserId}: {Errors}", 
                    userId, string.Join(", ", validationErrors));
                return null;
            }

            // Get or create container
            var containerClient = _blobServiceClient.GetBlobContainerClient(_settings.ProfilePhotosContainer);
            await containerClient.CreateIfNotExistsAsync(PublicAccessType.None);

            // Delete existing profile photo for this user
            await DeleteProfilePhotoByUserIdAsync(userId);

            // Generate unique blob name
            var fileExtension = Path.GetExtension(file.FileName).ToLowerInvariant();
            var blobName = $"{userId}/{DateTime.UtcNow.Ticks}{fileExtension}";
            var blobClient = containerClient.GetBlobClient(blobName);

            // Process and optimize the image
            using var originalStream = file.OpenReadStream();
            using var processedStream = await ProcessImageAsync(
                originalStream, 
                _settings.ProcessedImageMaxWidth, 
                _settings.ProcessedImageMaxHeight, 
                _settings.ImageQuality);
            
            if (processedStream == null)
            {
                _logger.LogError("Failed to process image for user {UserId}", userId);
                return null;
            }

            // Set blob metadata and headers
            var blobHeaders = new BlobHttpHeaders
            {
                ContentType = "image/jpeg", // Always convert to JPEG after processing
                CacheControl = "public, max-age=31536000" // Cache for 1 year
            };

            var metadata = new Dictionary<string, string>
            {
                ["userId"] = userId.ToString(),
                ["uploadedAt"] = DateTime.UtcNow.ToString("O"),
                ["originalFileName"] = file.FileName,
                ["processedSize"] = processedStream.Length.ToString()
            };

            // Upload to blob storage
            processedStream.Position = 0;
            await blobClient.UploadAsync(processedStream, new BlobUploadOptions
            {
                HttpHeaders = blobHeaders,
                Metadata = metadata,
                AccessTier = AccessTier.Hot
            });

            _logger.LogInformation("Profile photo uploaded successfully for user {UserId}: {BlobName}", 
                userId, blobName);

            return blobClient.Uri.ToString();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading profile photo for user {UserId}", userId);
            return null;
        }
    }

    public async Task<string?> GenerateSasUrlAsync(string blobName, TimeSpan? expiry = null)
    {
        try
        {
            var containerClient = _blobServiceClient.GetBlobContainerClient(_settings.ProfilePhotosContainer);
            var blobClient = containerClient.GetBlobClient(blobName);

            // Check if blob exists
            var exists = await blobClient.ExistsAsync();
            if (!exists.Value)
            {
                _logger.LogWarning("Blob not found for SAS URL generation: {BlobName}", blobName);
                return null;
            }

            // Generate SAS token
            var sasExpiry = expiry ?? TimeSpan.FromHours(_settings.SasTokenExpiryHours);
            var sasBuilder = new BlobSasBuilder
            {
                BlobContainerName = _settings.ProfilePhotosContainer,
                BlobName = blobName,
                Resource = "b", // Blob
                ExpiresOn = DateTimeOffset.UtcNow.Add(sasExpiry)
            };

            sasBuilder.SetPermissions(BlobSasPermissions.Read);

            var sasToken = blobClient.GenerateSasUri(sasBuilder);
            return sasToken.ToString();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating SAS URL for blob: {BlobName}", blobName);
            return null;
        }
    }

    public async Task<bool> DeleteProfilePhotoAsync(string blobUrl)
    {
        try
        {
            if (string.IsNullOrEmpty(blobUrl))
                return true;

            // Extract blob name from URL
            var uri = new Uri(blobUrl);
            var blobName = uri.Segments.Skip(2).Aggregate((a, b) => a + b).TrimEnd('/');

            var containerClient = _blobServiceClient.GetBlobContainerClient(_settings.ProfilePhotosContainer);
            var blobClient = containerClient.GetBlobClient(blobName);

            var response = await blobClient.DeleteIfExistsAsync();
            
            if (response.Value)
            {
                _logger.LogInformation("Profile photo deleted: {BlobName}", blobName);
            }

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting profile photo: {BlobUrl}", blobUrl);
            return false;
        }
    }

    public async Task<bool> DeleteProfilePhotoByUserIdAsync(Guid userId)
    {
        try
        {
            var containerClient = _blobServiceClient.GetBlobContainerClient(_settings.ProfilePhotosContainer);
            var prefix = $"{userId}/";

            // List blobs with the user ID prefix
            var deleteTasks = new List<Task>();

            await foreach (var blobItem in containerClient.GetBlobsAsync(BlobTraits.None, BlobStates.All, prefix, CancellationToken.None))
            {
                var blobClient = containerClient.GetBlobClient(blobItem.Name);
                deleteTasks.Add(blobClient.DeleteIfExistsAsync());
            }

            await Task.WhenAll(deleteTasks);
            _logger.LogInformation("Deleted existing profile photos for user: {UserId}", userId);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting existing profile photos for user: {UserId}", userId);
            return false;
        }
    }

    public bool ValidateImageFile(IFormFile file, out List<string> errors)
    {
        errors = new List<string>();

        if (file == null || file.Length == 0)
        {
            errors.Add("File is required");
            return false;
        }

        var maxFileSizeBytes = _settings.MaxFileSizeMB * 1024 * 1024;

        // Check file size
        if (file.Length > maxFileSizeBytes)
        {
            errors.Add($"File size must not exceed {_settings.MaxFileSizeMB} MB");
        }

        // Check MIME type
        if (!_settings.AllowedMimeTypes.Contains(file.ContentType.ToLowerInvariant()))
        {
            errors.Add($"Invalid file type. Allowed types: {string.Join(", ", _settings.AllowedMimeTypes)}");
        }

        // Check file extension
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!_settings.AllowedExtensions.Contains(extension))
        {
            errors.Add($"Invalid file extension. Allowed extensions: {string.Join(", ", _settings.AllowedExtensions)}");
        }

        // Validate image dimensions and format
        try
        {
            using var stream = file.OpenReadStream();
            using var image = Image.Load(stream);

            if (image.Width < _settings.MinImageWidth || image.Height < _settings.MinImageHeight)
            {
                errors.Add($"Image dimensions must be at least {_settings.MinImageWidth}x{_settings.MinImageHeight} pixels");
            }

            if (image.Width > _settings.MaxImageWidth || image.Height > _settings.MaxImageHeight)
            {
                errors.Add($"Image dimensions must not exceed {_settings.MaxImageWidth}x{_settings.MaxImageHeight} pixels");
            }
        }
        catch (Exception ex)
        {
            errors.Add($"Invalid image file: {ex.Message}");
        }

        return !errors.Any();
    }

    public async Task<Stream?> ProcessImageAsync(Stream imageStream, int maxWidth = 800, int maxHeight = 800, int quality = 85)
    {
        try
        {
            using var image = await Image.LoadAsync(imageStream);
            
            // Calculate new dimensions while maintaining aspect ratio
            var (newWidth, newHeight) = CalculateNewDimensions(image.Width, image.Height, maxWidth, maxHeight);

            // Only resize if necessary
            if (newWidth != image.Width || newHeight != image.Height)
            {
                image.Mutate(x => x.Resize(newWidth, newHeight));
            }

            // Convert to JPEG and compress
            var outputStream = new MemoryStream();
            var encoder = new JpegEncoder { Quality = quality };
            await image.SaveAsync(outputStream, encoder);

            return outputStream;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing image");
            return null;
        }
    }

    private static (int width, int height) CalculateNewDimensions(int originalWidth, int originalHeight, int maxWidth, int maxHeight)
    {
        var ratioX = (double)maxWidth / originalWidth;
        var ratioY = (double)maxHeight / originalHeight;
        var ratio = Math.Min(ratioX, ratioY);

        return ((int)(originalWidth * ratio), (int)(originalHeight * ratio));
    }

    // General file operations
    public async Task<(bool Success, string? FileUrl)> UploadFileAsync(string containerName, string blobPath, Stream fileStream, string contentType)
    {
        try
        {
            var containerClient = _blobServiceClient.GetBlobContainerClient(containerName);
            await containerClient.CreateIfNotExistsAsync(PublicAccessType.None);

            var blobClient = containerClient.GetBlobClient(blobPath);

            var blobHeaders = new BlobHttpHeaders
            {
                ContentType = contentType,
                CacheControl = "public, max-age=31536000"
            };

            fileStream.Position = 0;
            await blobClient.UploadAsync(fileStream, new BlobUploadOptions
            {
                HttpHeaders = blobHeaders,
                AccessTier = AccessTier.Hot
            });

            _logger.LogInformation("File uploaded successfully: {BlobPath} in container: {ContainerName}", 
                blobPath, containerName);

            return (true, blobClient.Uri.ToString());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading file: {BlobPath} in container: {ContainerName}", 
                blobPath, containerName);
            return (false, null);
        }
    }

    public async Task<Stream?> DownloadFileAsync(string containerName, string blobPath)
    {
        try
        {
            var containerClient = _blobServiceClient.GetBlobContainerClient(containerName);
            var blobClient = containerClient.GetBlobClient(blobPath);

            var exists = await blobClient.ExistsAsync();
            if (!exists.Value)
            {
                _logger.LogWarning("File not found: {BlobPath} in container: {ContainerName}", 
                    blobPath, containerName);
                return null;
            }

            var response = await blobClient.DownloadStreamingAsync();
            return response.Value.Content;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error downloading file: {BlobPath} from container: {ContainerName}", 
                blobPath, containerName);
            return null;
        }
    }

    public async Task<bool> DeleteFileAsync(string containerName, string blobPath)
    {
        try
        {
            var containerClient = _blobServiceClient.GetBlobContainerClient(containerName);
            var blobClient = containerClient.GetBlobClient(blobPath);

            var response = await blobClient.DeleteIfExistsAsync();

            if (response.Value)
            {
                _logger.LogInformation("File deleted: {BlobPath} from container: {ContainerName}", 
                    blobPath, containerName);
            }

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting file: {BlobPath} from container: {ContainerName}", 
                blobPath, containerName);
            return false;
        }
    }

    public async Task<string?> GetFileDownloadUrlAsync(string fileUrl, TimeSpan expiry)
    {
        try
        {
            // Parse the blob URL to extract container and blob name
            var uri = new Uri(fileUrl);
            var segments = uri.AbsolutePath.TrimStart('/').Split('/');

            if (segments.Length < 2)
            {
                _logger.LogWarning("Invalid blob URL format: {FileUrl}", fileUrl);
                return null;
            }

            var containerName = segments[0];
            var blobPath = string.Join("/", segments.Skip(1));

            var containerClient = _blobServiceClient.GetBlobContainerClient(containerName);
            var blobClient = containerClient.GetBlobClient(blobPath);

            // Check if blob exists
            var exists = await blobClient.ExistsAsync();
            if (!exists.Value)
            {
                _logger.LogWarning("Blob not found: {BlobPath} in container: {ContainerName}", 
                    blobPath, containerName);
                return null;
            }

            // Generate SAS URL with read permission
            if (blobClient.CanGenerateSasUri)
            {
                var sasBuilder = new BlobSasBuilder
                {
                    BlobContainerName = containerName,
                    BlobName = blobPath,
                    Resource = "b",
                    ExpiresOn = DateTimeOffset.UtcNow.Add(expiry)
                };
                sasBuilder.SetPermissions(BlobSasPermissions.Read);

                return blobClient.GenerateSasUri(sasBuilder).ToString();
            }

            // Fallback to direct URL (if blob is public)
            return blobClient.Uri.ToString();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating download URL for: {FileUrl}", fileUrl);
            return null;
        }
    }

    public async Task<BlobFileInfo?> GetFileInfoAsync(string fileUrl)
    {
        try
        {
            // Parse the blob URL to extract container and blob name
            var uri = new Uri(fileUrl);
            var segments = uri.AbsolutePath.TrimStart('/').Split('/');

            if (segments.Length < 2)
            {
                _logger.LogWarning("Invalid blob URL format: {FileUrl}", fileUrl);
                return null;
            }

            var containerName = segments[0];
            var blobPath = string.Join("/", segments.Skip(1));

            var containerClient = _blobServiceClient.GetBlobContainerClient(containerName);
            var blobClient = containerClient.GetBlobClient(blobPath);

            // Get blob properties
            var properties = await blobClient.GetPropertiesAsync();

            return new BlobFileInfo
            {
                Name = blobPath,
                Url = fileUrl,
                Size = properties.Value.ContentLength,
                LastModified = properties.Value.LastModified.DateTime,
                ContentType = properties.Value.ContentType ?? "application/octet-stream"
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting file info for: {FileUrl}", fileUrl);
            return null;
        }
    }
}