using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Society_Management.Data;
using Society_Management.Models.Configuration;
using Society_Management.Models.DTOs.DataRetention;
using Society_Management.Services;
using Society_Management.BackgroundServices;
using Society_Management.Authorization.Requirements;
using Society_Management.Authorization.Handlers;
using Society_Management.Authorization.Services;
using Society_Management.Middleware;
using Microsoft.AspNetCore.Authorization;

var builder = WebApplication.CreateBuilder(args);

// Add Azure Key Vault configuration if enabled
builder.Configuration.AddAzureKeyVaultIfConfigured(builder.Configuration);

// Add services to the container.

// Configure security settings
builder.Services.AddSecurityServices(builder.Configuration);

// Configure strongly-typed settings
builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection("JwtSettings"));
builder.Services.Configure<OtpSettings>(builder.Configuration.GetSection("OtpSettings"));
builder.Services.Configure<CredentialLoginSettings>(builder.Configuration.GetSection("CredentialLoginSettings"));
builder.Services.Configure<SmsSettings>(builder.Configuration.GetSection("SmsSettings"));
builder.Services.Configure<EmailSettings>(builder.Configuration.GetSection("EmailSettings"));
builder.Services.Configure<FileStorageSettings>(builder.Configuration.GetSection("FileStorage"));
builder.Services.Configure<BlobStorageSettings>(builder.Configuration.GetSection("BlobStorage"));
builder.Services.Configure<TicketIdSettings>(builder.Configuration.GetSection("TicketIdSettings"));
builder.Services.Configure<ComplaintSettings>(builder.Configuration.GetSection("ComplaintSettings"));
builder.Services.Configure<SlaMonitoringSettings>(builder.Configuration.GetSection("SlaMonitoringSettings"));


// Configure Entity Framework
builder.Services.AddDbContext<SocietyManagementDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Register services
builder.Services.AddScoped<IOtpService, OtpService>();
builder.Services.AddScoped<IJwtService, JwtService>();
builder.Services.AddScoped<IPasswordService, PasswordService>();
builder.Services.AddScoped<IRefreshTokenService, RefreshTokenService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ILoginHistoryService, LoginHistoryService>();
builder.Services.AddScoped<IFailedAttemptLockoutService, FailedAttemptLockoutService>();
builder.Services.AddScoped<ISocietyAuthorizationService, SocietyAuthorizationService>();
builder.Services.AddScoped<IUserProfileService, UserProfileService>();
builder.Services.AddScoped<IFileUploadService, FileUploadService>();
builder.Services.AddScoped<IPermissionService, PermissionService>();
builder.Services.AddScoped<IRoleService, RoleService>();
builder.Services.AddScoped<IUserImportExportService, UserImportExportService>();
builder.Services.AddScoped<IImportHistoryService, ImportHistoryService>();
builder.Services.AddScoped<IImportNotificationService, ImportNotificationService>();
builder.Services.AddScoped<ISocietyService, SocietyService>();
builder.Services.AddScoped<IBuildingService, BuildingService>();
builder.Services.AddScoped<IUnitService, UnitService>();
builder.Services.AddScoped<IPropertyImportService, PropertyImportService>();
builder.Services.AddScoped<IMaintenanceService, MaintenanceService>();
builder.Services.AddScoped<IBillGenerationService, BillGenerationService>();
builder.Services.AddScoped<IBillPdfService, BillPdfService>();
builder.Services.AddScoped<IBillNotificationService, BillNotificationService>();
builder.Services.AddScoped<ILateFeeCalculationService, LateFeeCalculationService>();
builder.Services.AddScoped<IBillHistoryService, BillHistoryService>();
builder.Services.AddScoped<IBillStatusUpdateService, BillStatusUpdateService>();
builder.Services.AddScoped<IPaymentService, PaymentService>();
builder.Services.AddScoped<IPaymentGatewayService, MockPaymentGatewayService>();
// Uncomment the following line to use Razorpay instead of mock gateway:
// builder.Services.AddScoped<IPaymentGatewayService, RazorpayGatewayService>();
builder.Services.AddScoped<IPaymentWebhookService, PaymentWebhookService>();
builder.Services.AddScoped<IReceiptGenerationService, ReceiptGenerationService>();
builder.Services.AddScoped<IUnitLedgerService, UnitLedgerService>();
builder.Services.AddScoped<ISocietyLedgerService, SocietyLedgerService>();
builder.Services.AddScoped<IExpenseCategoryService, ExpenseCategoryService>();
builder.Services.AddScoped<IExpenseService, ExpenseService>();
builder.Services.AddScoped<IOfflinePaymentService, OfflinePaymentService>();
builder.Services.AddScoped<IComplaintService, ComplaintService>();
builder.Services.AddScoped<ITicketIdGeneratorService, TicketIdGeneratorService>();
builder.Services.AddScoped<IEmailService, EmailService>();
builder.Services.AddScoped<ISmsService, SmsService>();
builder.Services.AddScoped<ISlaService, SlaService>();
builder.Services.AddScoped<IQrCodeService, QrCodeService>();
builder.Services.AddScoped<IVisitorService, VisitorService>();
builder.Services.AddScoped<IDeliveryService, DeliveryService>();
builder.Services.AddScoped<IPushNotificationService, PushNotificationService>();
builder.Services.AddScoped<IAnnouncementService, AnnouncementService>();
builder.Services.AddScoped<ITargetedMessagingService, TargetedMessagingService>();
builder.Services.AddScoped<IEmergencyAlertService, EmergencyAlertService>();
builder.Services.AddScoped<IVendorService, VendorService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<IBillingReportService, BillingReportService>();
builder.Services.AddScoped<IIncomeExpenseReportService, IncomeExpenseReportService>();
builder.Services.AddScoped<IDefaulterReportService, DefaulterReportService>();
builder.Services.AddScoped<IVendorPerformanceReportService, VendorPerformanceReportService>();
builder.Services.AddScoped<IVisitorAnalysisReportService, VisitorAnalysisReportService>();
builder.Services.AddScoped<IAuditLogService, AuditLogService>();
builder.Services.AddScoped<IDataRetentionService, DataRetentionService>();
builder.Services.AddScoped<IConflictResolutionService, ConflictResolutionService>();
builder.Services.AddScoped<IChunkedUploadService, ChunkedUploadService>();
builder.Services.AddScoped<IOfflineSyncService, OfflineSyncService>();
builder.Services.AddScoped<ISyncRetryService, SyncRetryService>();

// Configure Azure Blob Storage
builder.Services.AddSingleton(provider =>
{
    var connectionString = builder.Configuration.GetSection("BlobStorage:ConnectionString").Value;
    return new Azure.Storage.Blobs.BlobServiceClient(connectionString);
});
builder.Services.AddScoped<IBlobStorageService, BlobStorageService>();


// Register authorization handlers
builder.Services.AddScoped<IAuthorizationHandler, RoleAuthorizationHandler>();
builder.Services.AddScoped<IAuthorizationHandler, SocietyScopeAuthorizationHandler>();
builder.Services.AddScoped<IAuthorizationHandler, SocietyAdminAuthorizationHandler>();
builder.Services.AddScoped<IAuthorizationHandler, ResourceOwnershipAuthorizationHandler>();
builder.Services.AddScoped<IAuthorizationHandler, CrossSocietyAuthorizationHandler>();
builder.Services.AddScoped<IAuthorizationHandler, SecurityPersonnelAuthorizationHandler>();

// Register background services
builder.Services.AddHostedService<OtpCleanupService>();
builder.Services.AddHostedService<FailedAttemptsCleanupService>();
builder.Services.AddHostedService<RefreshTokenCleanupService>();
builder.Services.AddHostedService<RoleSeedingService>();
builder.Services.AddHostedService<ImportHistoryCleanupService>();
builder.Services.AddHostedService<AutoBillGenerationService>();
builder.Services.AddHostedService<BillGenerationCleanupService>();
builder.Services.AddHostedService<LateFeeCalculationBackgroundService>();
builder.Services.AddHostedService<BillStatusUpdateBackgroundService>();
builder.Services.AddHostedService<WebhookProcessingBackgroundService>();
builder.Services.AddHostedService<AutoReceiptGenerationService>();
builder.Services.AddHostedService<ReceiptCleanupService>();
builder.Services.AddHostedService<ReceiptDeliveryRetryService>();
builder.Services.AddHostedService<AutoLedgerGenerationService>();
builder.Services.AddHostedService<ComplaintAutoCloseService>();
builder.Services.AddHostedService<SlaMonitoringService>();
builder.Services.AddHostedService<AmcTrackingBackgroundService>();
builder.Services.AddHostedService<ComplianceMonitoringBackgroundService>();
builder.Services.AddHostedService<AuditLogCleanupService>();
builder.Services.AddHostedService<DataRetentionBackgroundService>();
builder.Services.AddHostedService<DataRetentionPolicySeedingService>();
builder.Services.AddHostedService<ChunkedUploadCleanupService>();
builder.Services.AddHostedService<SyncRetryProcessingService>();
builder.Services.AddHostedService<SyncRetryCleanupService>();

// Configure AMC Tracking settings
builder.Services.Configure<AmcTrackingSettings>(builder.Configuration.GetSection("AmcTrackingSettings"));

// Configure Data Retention settings
builder.Services.Configure<DataRetentionSettings>(builder.Configuration.GetSection("DataRetentionSettings"));

// Configure Sync Retry settings
builder.Services.Configure<Society_Management.Models.DTOs.Sync.SyncRetrySettings>(
    builder.Configuration.GetSection("SyncRetrySettings"));

// Configure JWT Authentication
var jwtSettings = builder.Configuration.GetSection("JwtSettings").Get<JwtSettings>();
builder.Services.AddAuthentication(options =>
{
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,
        ValidIssuer = jwtSettings?.Issuer,
        ValidAudience = jwtSettings?.Audience,
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings?.SecretKey ?? ""))
    };
});

builder.Services.AddAuthorization(options =>
{
    // SuperAdmin only policies
    options.AddPolicy("SuperAdminOnly", policy =>
        policy.RequireAuthenticatedUser()
              .AddRequirements(new RoleRequirement("SuperAdmin")));

    // Society admin policies
    options.AddPolicy("SocietyAdmin", policy =>
        policy.RequireAuthenticatedUser()
              .AddRequirements(new SocietyAdminRequirement(allowSuperAdmin: true))
              .AddRequirements(new SocietyScopeRequirement()));

    // Admin roles (SuperAdmin or SocietyAdmin)
    options.AddPolicy("AdminRoles", policy =>
        policy.RequireAuthenticatedUser()
              .AddRequirements(new RoleRequirement("SuperAdmin", "SocietyAdmin")));

    // Society scope policy
    options.AddPolicy("SocietyScope", policy =>
        policy.RequireAuthenticatedUser()
              .AddRequirements(new SocietyScopeRequirement()));

    // Resident policy
    options.AddPolicy("Resident", policy =>
        policy.RequireAuthenticatedUser()
              .AddRequirements(new RoleRequirement("Resident", "SocietyAdmin", "SuperAdmin"))
              .AddRequirements(new SocietyScopeRequirement()));

    // Security personnel policy
    options.AddPolicy("SecurityPersonnel", policy =>
        policy.RequireAuthenticatedUser()
              .AddRequirements(new SecurityPersonnelRequirement(includeAdmins: true))
              .AddRequirements(new SocietyScopeRequirement()));

    // Resource owner or admin policy
    options.AddPolicy("ResourceOwnerOrAdmin", policy =>
        policy.RequireAuthenticatedUser()
              .AddRequirements(new ResourceOwnershipRequirement(allowAdminAccess: true))
              .AddRequirements(new SocietyScopeRequirement()));

    // Cross society operations
    options.AddPolicy("CrossSociety", policy =>
        policy.RequireAuthenticatedUser()
              .AddRequirements(new CrossSocietyRequirement()));

    // Society user (any authenticated user with society scope)
    options.AddPolicy("SocietyUser", policy =>
        policy.RequireAuthenticatedUser()
              .AddRequirements(new SocietyScopeRequirement()));

    // Admin or resource owner with society scope
    options.AddPolicy("AdminOrOwnerScoped", policy =>
        policy.RequireAuthenticatedUser()
              .AddRequirements(new ResourceOwnershipRequirement())
              .AddRequirements(new SocietyScopeRequirement()));

    // Specific role combinations
    options.AddPolicy("AdminOrSecurity", policy =>
        policy.RequireAuthenticatedUser()
              .AddRequirements(new RoleRequirement("SuperAdmin", "SocietyAdmin", "Security"))
              .AddRequirements(new SocietyScopeRequirement()));

    // Management operations
    options.AddPolicy("ManagementOperations", policy =>
        policy.RequireAuthenticatedUser()
              .AddRequirements(new RoleRequirement("SuperAdmin", "SocietyAdmin"))
              .AddRequirements(new SocietyScopeRequirement()));
});

builder.Services.AddControllers();

// Configure CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
else
{
    // Enable HSTS in production
    app.UseHsts();
}

app.UseHttpsRedirection();

// Security headers middleware
app.Use(async (context, next) =>
{
    // Add security headers
    context.Response.Headers.Append("X-Content-Type-Options", "nosniff");
    context.Response.Headers.Append("X-Frame-Options", "DENY");
    context.Response.Headers.Append("X-XSS-Protection", "1; mode=block");
    context.Response.Headers.Append("Referrer-Policy", "strict-origin-when-cross-origin");
    context.Response.Headers.Append("Permissions-Policy", "geolocation=(), microphone=(), camera=()");

    // Content Security Policy
    if (!app.Environment.IsDevelopment())
    {
        context.Response.Headers.Append("Content-Security-Policy", 
            "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data: https:; font-src 'self'");
    }

    await next();
});

// Configure static files for profile photos
app.UseStaticFiles();

app.UseCors("AllowAll");

app.UseAuthentication();
app.UseAuthorization();

// Audit logging middleware - captures user actions for compliance
app.UseAuditLogging();

app.MapControllers();

app.Run();
