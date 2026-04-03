using Society_Management.Models.Entities;
using Society_Management.Services;
using System.Diagnostics;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Society_Management.Middleware;

/// <summary>
/// Audit Log Middleware - Captures user actions (who/what/when) for compliance & traceability
/// </summary>
public class AuditLogMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<AuditLogMiddleware> _logger;
    private readonly AuditLogSettings _settings;

    // Paths to exclude from audit logging
    private static readonly HashSet<string> DefaultExcludedPaths = new(StringComparer.OrdinalIgnoreCase)
    {
        "/health",
        "/healthz",
        "/ready",
        "/metrics",
        "/swagger",
        "/favicon.ico",
        "/_framework",
        "/api/audit-logs" // Prevent recursive logging
    };

    // Sensitive fields to redact
    private static readonly HashSet<string> DefaultSensitiveFields = new(StringComparer.OrdinalIgnoreCase)
    {
        "password",
        "token",
        "secret",
        "apikey",
        "api_key",
        "authorization",
        "credit_card",
        "creditcard",
        "cvv",
        "ssn",
        "social_security",
        "otp",
        "pin",
        "private_key",
        "refresh_token",
        "access_token"
    };

    public AuditLogMiddleware(
        RequestDelegate next,
        ILogger<AuditLogMiddleware> logger,
        IConfiguration configuration)
    {
        _next = next;
        _logger = logger;
        _settings = configuration.GetSection("AuditLog").Get<AuditLogSettings>() ?? new AuditLogSettings();
    }

    public async Task InvokeAsync(HttpContext context, IAuditLogService auditLogService)
    {
        // Skip if disabled or excluded path
        if (!_settings.IsEnabled || ShouldSkipPath(context.Request.Path))
        {
            await _next(context);
            return;
        }

        // Skip excluded HTTP methods
        if (_settings.ExcludedHttpMethods.Contains(context.Request.Method, StringComparer.OrdinalIgnoreCase))
        {
            await _next(context);
            return;
        }

        var stopwatch = Stopwatch.StartNew();
        var correlationId = GetOrCreateCorrelationId(context);
        var requestBody = await CaptureRequestBodyAsync(context);
        var originalResponseStream = context.Response.Body;
        string? responseBody = null;

        try
        {
            // Capture response body if needed
            using var responseStream = new MemoryStream();
            context.Response.Body = responseStream;

            // Execute the next middleware
            await _next(context);

            stopwatch.Stop();

            // Capture response
            if (_settings.LogResponseBody)
            {
                responseBody = await CaptureResponseBodyAsync(responseStream);
            }

            // Copy response back to original stream
            responseStream.Position = 0;
            await responseStream.CopyToAsync(originalResponseStream);

            // Create and persist audit log
            var auditLog = CreateAuditLog(context, correlationId, requestBody, responseBody, stopwatch.ElapsedMilliseconds, null);
            await auditLogService.LogAsync(auditLog);
        }
        catch (Exception ex)
        {
            stopwatch.Stop();

            // Log the error
            var auditLog = CreateAuditLog(context, correlationId, requestBody, null, stopwatch.ElapsedMilliseconds, ex);
            
            try
            {
                await auditLogService.LogAsync(auditLog);
            }
            catch (Exception logEx)
            {
                _logger.LogError(logEx, "Failed to log audit entry for failed request");
            }

            throw;
        }
        finally
        {
            context.Response.Body = originalResponseStream;
        }
    }

    private bool ShouldSkipPath(PathString path)
    {
        var pathValue = path.Value ?? "";

        // Check default excluded paths
        foreach (var excluded in DefaultExcludedPaths)
        {
            if (pathValue.StartsWith(excluded, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        // Check configured excluded paths
        foreach (var excluded in _settings.ExcludedPaths)
        {
            if (pathValue.StartsWith(excluded, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        // Skip static files
        if (pathValue.Contains('.') && !pathValue.Contains("/api/"))
        {
            var extension = Path.GetExtension(pathValue).ToLowerInvariant();
            if (extension is ".css" or ".js" or ".png" or ".jpg" or ".gif" or ".svg" or ".ico" or ".woff" or ".woff2")
                return true;
        }

        return false;
    }

    private static string GetOrCreateCorrelationId(HttpContext context)
    {
        if (context.Request.Headers.TryGetValue("X-Correlation-ID", out var correlationId) &&
            !string.IsNullOrEmpty(correlationId))
        {
            return correlationId.ToString();
        }

        var newCorrelationId = Guid.NewGuid().ToString();
        context.Response.Headers["X-Correlation-ID"] = newCorrelationId;
        return newCorrelationId;
    }

    private async Task<string?> CaptureRequestBodyAsync(HttpContext context)
    {
        if (!_settings.LogRequestBody)
            return null;

        if (!context.Request.ContentLength.HasValue || context.Request.ContentLength == 0)
            return null;

        if (context.Request.ContentLength > _settings.MaxRequestBodyLength)
            return "[Body too large to capture]";

        context.Request.EnableBuffering();

        using var reader = new StreamReader(
            context.Request.Body,
            Encoding.UTF8,
            detectEncodingFromByteOrderMarks: false,
            leaveOpen: true);

        var body = await reader.ReadToEndAsync();
        context.Request.Body.Position = 0;

        return SanitizeBody(body);
    }

    private async Task<string?> CaptureResponseBodyAsync(MemoryStream responseStream)
    {
        if (responseStream.Length == 0)
            return null;

        if (responseStream.Length > _settings.MaxResponseBodyLength)
            return "[Response too large to capture]";

        responseStream.Position = 0;
        using var reader = new StreamReader(responseStream, Encoding.UTF8, leaveOpen: true);
        var body = await reader.ReadToEndAsync();
        responseStream.Position = 0;

        return SanitizeBody(body);
    }

    private string SanitizeBody(string body)
    {
        if (string.IsNullOrEmpty(body))
            return body;

        try
        {
            // Try to parse as JSON and redact sensitive fields
            var doc = JsonDocument.Parse(body);
            return SanitizeJsonElement(doc.RootElement);
        }
        catch
        {
            // Not JSON, apply regex-based sanitization
            return SanitizeText(body);
        }
    }

    private string SanitizeJsonElement(JsonElement element)
    {
        using var stream = new MemoryStream();
        using (var writer = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = false }))
        {
            SanitizeAndWriteElement(writer, element);
        }
        return Encoding.UTF8.GetString(stream.ToArray());
    }

    private void SanitizeAndWriteElement(Utf8JsonWriter writer, JsonElement element, string? propertyName = null)
    {
        // Check if this property should be redacted
        if (propertyName != null && IsSensitiveField(propertyName))
        {
            writer.WriteStringValue("[REDACTED]");
            return;
        }

        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                writer.WriteStartObject();
                foreach (var property in element.EnumerateObject())
                {
                    writer.WritePropertyName(property.Name);
                    SanitizeAndWriteElement(writer, property.Value, property.Name);
                }
                writer.WriteEndObject();
                break;

            case JsonValueKind.Array:
                writer.WriteStartArray();
                foreach (var item in element.EnumerateArray())
                {
                    SanitizeAndWriteElement(writer, item);
                }
                writer.WriteEndArray();
                break;

            case JsonValueKind.String:
                var stringValue = element.GetString();
                // Check if the string value looks like a sensitive value
                if (propertyName != null && IsSensitiveField(propertyName))
                {
                    writer.WriteStringValue("[REDACTED]");
                }
                else
                {
                    writer.WriteStringValue(stringValue);
                }
                break;

            case JsonValueKind.Number:
                writer.WriteRawValue(element.GetRawText());
                break;

            case JsonValueKind.True:
                writer.WriteBooleanValue(true);
                break;

            case JsonValueKind.False:
                writer.WriteBooleanValue(false);
                break;

            case JsonValueKind.Null:
                writer.WriteNullValue();
                break;
        }
    }

    private bool IsSensitiveField(string fieldName)
    {
        var normalized = fieldName.ToLowerInvariant();

        foreach (var sensitive in DefaultSensitiveFields)
        {
            if (normalized.Contains(sensitive))
                return true;
        }

        foreach (var sensitive in _settings.SensitiveFields)
        {
            if (normalized.Contains(sensitive.ToLowerInvariant()))
                return true;
        }

        return false;
    }

    private static string SanitizeText(string text)
    {
        // Redact common patterns
        text = Regex.Replace(text, @"password[""']?\s*[:=]\s*[""']?[^""'\s,}]+", "password=[REDACTED]", RegexOptions.IgnoreCase);
        text = Regex.Replace(text, @"token[""']?\s*[:=]\s*[""']?[^""'\s,}]+", "token=[REDACTED]", RegexOptions.IgnoreCase);
        text = Regex.Replace(text, @"Bearer\s+[A-Za-z0-9\-_]+\.[A-Za-z0-9\-_]+\.[A-Za-z0-9\-_]+", "Bearer [REDACTED]", RegexOptions.IgnoreCase);
        return text;
    }

    private AuditLog CreateAuditLog(
        HttpContext context,
        string correlationId,
        string? requestBody,
        string? responseBody,
        long durationMs,
        Exception? exception)
    {
        var user = context.User;
        var request = context.Request;
        var response = context.Response;

        // Extract user information
        Guid? userId = null;
        string? userEmail = null;
        string? userName = null;
        string? userRole = null;

        if (user.Identity?.IsAuthenticated == true)
        {
            var userIdClaim = user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (Guid.TryParse(userIdClaim, out var parsedUserId))
            {
                userId = parsedUserId;
            }

            userEmail = user.FindFirst(ClaimTypes.Email)?.Value;
            userName = user.FindFirst(ClaimTypes.Name)?.Value ?? user.Identity.Name;
            userRole = user.FindFirst(ClaimTypes.Role)?.Value;
        }

        // Extract society ID from route or claims
        Guid? societyId = ExtractSocietyId(context);

        // Parse action type and entity info
        var (actionType, entityType, entityId) = ParseActionInfo(request);

        // Parse device info
        var (deviceType, clientName, operatingSystem) = ParseUserAgent(request.Headers.UserAgent);

        // Get IP address
        var ipAddress = GetClientIpAddress(context);

        return new AuditLog
        {
            SocietyId = societyId,
            UserId = userId,
            UserName = userName,
            UserEmail = userEmail,
            UserRole = userRole,
            ActionType = actionType,
            EntityType = entityType,
            EntityId = entityId,
            HttpMethod = request.Method,
            RequestPath = request.Path.Value ?? "",
            QueryString = _settings.LogQueryStrings ? request.QueryString.Value : null,
            RequestBody = requestBody,
            ResponseStatusCode = exception == null ? response.StatusCode : 500,
            ResponseSummary = responseBody?.Length > 500 ? responseBody[..500] + "..." : responseBody,
            DurationMs = durationMs,
            IpAddress = ipAddress,
            UserAgent = request.Headers.UserAgent.ToString(),
            DeviceType = deviceType,
            ClientName = clientName,
            OperatingSystem = operatingSystem,
            CorrelationId = correlationId,
            SessionId = context.Session?.Id,
            IsSuccess = exception == null && response.StatusCode < 400,
            ErrorMessage = exception?.Message,
            ExceptionDetails = exception?.ToString(),
            ServerInstance = Environment.MachineName,
            AppVersion = GetAppVersion()
        };
    }

    private static Guid? ExtractSocietyId(HttpContext context)
    {
        // Try route data
        if (context.Request.RouteValues.TryGetValue("societyId", out var societyIdValue) &&
            Guid.TryParse(societyIdValue?.ToString(), out var societyId))
        {
            return societyId;
        }

        // Try claims
        var societyIdClaim = context.User.FindFirst("SocietyId")?.Value;
        if (Guid.TryParse(societyIdClaim, out var claimSocietyId))
        {
            return claimSocietyId;
        }

        return null;
    }

    private static (string actionType, string? entityType, Guid? entityId) ParseActionInfo(HttpRequest request)
    {
        var path = request.Path.Value ?? "";
        var method = request.Method;

        // Determine action type based on HTTP method and path
        var actionType = method switch
        {
            "GET" when path.Contains("export", StringComparison.OrdinalIgnoreCase) => "Export",
            "GET" when path.Contains("download", StringComparison.OrdinalIgnoreCase) => "Download",
            "GET" => "Read",
            "POST" when path.Contains("login", StringComparison.OrdinalIgnoreCase) => "Login",
            "POST" when path.Contains("logout", StringComparison.OrdinalIgnoreCase) => "Logout",
            "POST" when path.Contains("import", StringComparison.OrdinalIgnoreCase) => "Import",
            "POST" when path.Contains("register", StringComparison.OrdinalIgnoreCase) => "Register",
            "POST" => "Create",
            "PUT" or "PATCH" => "Update",
            "DELETE" => "Delete",
            _ => method
        };

        // Extract entity type from path
        string? entityType = null;
        Guid? entityId = null;

        // Parse common API patterns: /api/societies/{id}/entities/{id}
        var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < segments.Length; i++)
        {
            var segment = segments[i];

            // Skip common route prefixes
            if (segment is "api" or "v1" or "v2")
                continue;

            // Check if next segment is a GUID (entity ID)
            if (i + 1 < segments.Length && Guid.TryParse(segments[i + 1], out var id))
            {
                entityType = NormalizeEntityType(segment);
                entityId = id;
            }
            else if (!Guid.TryParse(segment, out _))
            {
                // This is likely an entity type
                entityType = NormalizeEntityType(segment);
            }
        }

        return (actionType, entityType, entityId);
    }

    private static string NormalizeEntityType(string segment)
    {
        // Remove common suffixes and pluralization
        var normalized = segment.TrimEnd('s');

        // Convert to PascalCase
        if (normalized.Length > 0)
        {
            normalized = char.ToUpperInvariant(normalized[0]) + normalized[1..];
        }

        return normalized switch
        {
            "Societie" => "Society",
            "Categorie" => "Category",
            "Entrie" => "Entry",
            "Propertie" => "Property",
            "Histor" => "History",
            _ => normalized
        };
    }

    private static (string? deviceType, string? clientName, string? operatingSystem) ParseUserAgent(string? userAgent)
    {
        if (string.IsNullOrEmpty(userAgent))
            return (null, null, null);

        string? deviceType = "Desktop";
        string? clientName = null;
        string? operatingSystem = null;

        // Detect device type
        if (userAgent.Contains("Mobile", StringComparison.OrdinalIgnoreCase) ||
            userAgent.Contains("Android", StringComparison.OrdinalIgnoreCase) ||
            userAgent.Contains("iPhone", StringComparison.OrdinalIgnoreCase))
        {
            deviceType = "Mobile";
        }
        else if (userAgent.Contains("Tablet", StringComparison.OrdinalIgnoreCase) ||
                 userAgent.Contains("iPad", StringComparison.OrdinalIgnoreCase))
        {
            deviceType = "Tablet";
        }
        else if (userAgent.Contains("PostmanRuntime", StringComparison.OrdinalIgnoreCase) ||
                 userAgent.Contains("curl", StringComparison.OrdinalIgnoreCase) ||
                 userAgent.Contains("httpie", StringComparison.OrdinalIgnoreCase))
        {
            deviceType = "API";
        }

        // Detect browser
        if (userAgent.Contains("Chrome", StringComparison.OrdinalIgnoreCase))
            clientName = "Chrome";
        else if (userAgent.Contains("Firefox", StringComparison.OrdinalIgnoreCase))
            clientName = "Firefox";
        else if (userAgent.Contains("Safari", StringComparison.OrdinalIgnoreCase))
            clientName = "Safari";
        else if (userAgent.Contains("Edge", StringComparison.OrdinalIgnoreCase))
            clientName = "Edge";
        else if (userAgent.Contains("PostmanRuntime", StringComparison.OrdinalIgnoreCase))
            clientName = "Postman";
        else if (userAgent.Contains("curl", StringComparison.OrdinalIgnoreCase))
            clientName = "cURL";

        // Detect OS
        if (userAgent.Contains("Windows", StringComparison.OrdinalIgnoreCase))
            operatingSystem = "Windows";
        else if (userAgent.Contains("Mac OS", StringComparison.OrdinalIgnoreCase))
            operatingSystem = "macOS";
        else if (userAgent.Contains("Linux", StringComparison.OrdinalIgnoreCase))
            operatingSystem = "Linux";
        else if (userAgent.Contains("Android", StringComparison.OrdinalIgnoreCase))
            operatingSystem = "Android";
        else if (userAgent.Contains("iOS", StringComparison.OrdinalIgnoreCase) ||
                 userAgent.Contains("iPhone", StringComparison.OrdinalIgnoreCase))
            operatingSystem = "iOS";

        return (deviceType, clientName, operatingSystem);
    }

    private static string? GetClientIpAddress(HttpContext context)
    {
        // Check for forwarded headers (when behind proxy/load balancer)
        if (context.Request.Headers.TryGetValue("X-Forwarded-For", out var forwardedFor))
        {
            var ip = forwardedFor.ToString().Split(',').FirstOrDefault()?.Trim();
            if (!string.IsNullOrEmpty(ip))
                return ip;
        }

        if (context.Request.Headers.TryGetValue("X-Real-IP", out var realIp))
        {
            return realIp.ToString();
        }

        return context.Connection.RemoteIpAddress?.ToString();
    }

    private static string GetAppVersion()
    {
        var assembly = System.Reflection.Assembly.GetExecutingAssembly();
        var version = assembly.GetName().Version;
        return version?.ToString() ?? "1.0.0";
    }
}

/// <summary>
/// Audit log settings
/// </summary>
public class AuditLogSettings
{
    public bool IsEnabled { get; set; } = true;
    public bool LogRequestBody { get; set; } = false;
    public bool LogResponseBody { get; set; } = false;
    public bool LogQueryStrings { get; set; } = true;
    public List<string> ExcludedPaths { get; set; } = [];
    public List<string> ExcludedHttpMethods { get; set; } = ["OPTIONS", "HEAD"];
    public List<string> SensitiveFields { get; set; } = [];
    public int MaxRequestBodyLength { get; set; } = 10000;
    public int MaxResponseBodyLength { get; set; } = 5000;
    public bool EnableAppInsights { get; set; } = true;
    public bool EnableAlerts { get; set; } = true;
}

/// <summary>
/// Extension methods for registering audit log middleware
/// </summary>
public static class AuditLogMiddlewareExtensions
{
    public static IApplicationBuilder UseAuditLogging(this IApplicationBuilder app)
    {
        return app.UseMiddleware<AuditLogMiddleware>();
    }
}
