using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using Google.Apis.Auth.OAuth2;
using FirebaseAdmin;
using REAL_ESTATE_CLEAN.Infrastructure.Auth;
using REAL_ESTATE_CLEAN.Core.Persistence;
using REAL_ESTATE_CLEAN.Core.Application.Services;
using REAL_ESTATE_CLEAN.Core.Application;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var dataProtectionPath =
    Environment.GetEnvironmentVariable("DATA_PROTECTION_KEYS_PATH");

if (!string.IsNullOrWhiteSpace(dataProtectionPath))
{
    if (!Path.IsPathFullyQualified(dataProtectionPath))
        throw new InvalidOperationException(
            "DATA_PROTECTION_KEYS_PATH must be absolute.");

    Directory.CreateDirectory(dataProtectionPath);

    builder.Services.AddDataProtection()
        .PersistKeysToFileSystem(
            new DirectoryInfo(dataProtectionPath))
        .SetApplicationName("Estarelq");
}


// JWT authentication for SignalR
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        var jwtKey = builder.Configuration["Jwt:Key"]
            ?? throw new InvalidOperationException("Jwt:Key eksik.");

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtKey)),
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audience"],
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1)
        };

        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var token = context.Request.Query["access_token"];

                if (!string.IsNullOrEmpty(token) &&
                    context.HttpContext.Request.Path.StartsWithSegments("/chathub"))
                {
                    context.Token = token;
                }

                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Services.LeadEmailService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Services.LeadDashboardService>();
builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Core.Application.Services.CrmAccessService>();

builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Interfaces.Services.IPropertyAiCustomerSalesLeadForecastCoreService,
    REAL_ESTATE_CLEAN.Core.Application.Services.PropertyAiCustomerSalesLeadForecastCoreService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Services.LeadService>();
builder.Services.AddHttpContextAccessor();


var firebaseCredentialsPath =
    builder.Configuration["Firebase:CredentialsPath"];

if (!string.IsNullOrWhiteSpace(firebaseCredentialsPath) &&
    File.Exists(firebaseCredentialsPath))
{
    FirebaseApp.Create(new AppOptions
    {
        Credential =
            GoogleCredential.FromFile(firebaseCredentialsPath)
    });
}


// DB
var databasePath =
    Environment.GetEnvironmentVariable("DATABASE_PATH")
    ?? "realestate.db";

builder.Services.AddDbContext<AppDbContext>(opt =>
    opt.UseSqlite($"Data Source={databasePath}"));

builder.Services.AddScoped<REAL_ESTATE_CLEAN.Infrastructure.Auth.AuthService>();
// SERVICES
builder.Services.AddScoped<PropertyService>();
builder.Services.AddScoped<PropertyStatisticsService>();
builder.Services.AddScoped<ChatService>();
builder.Services.AddScoped<ImageService>();
builder.Services.AddScoped<AnalyticsService>();
builder.Services.AddScoped<NotificationService>();
builder.Services.AddScoped<SavedSearchService>();
builder.Services.AddScoped<PropertyAlertService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Interfaces.Services.IPropertyCustomerMatchService, REAL_ESTATE_CLEAN.Core.Application.Services.PropertyCustomerMatchService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Services.PropertyCustomerMatchHistoryService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchScoringService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerAutoMatchService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerAutomaticMatchingService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerBulkMatchingService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchRecommendationService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchDashboardService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchNotificationService>();



builder.Services.AddRazorPages();
builder.Services.AddServerSideBlazor();
builder.Services.AddSignalR();

builder.Services.AddScoped<AppointmentService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Services.PaymentService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.AdminService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Services.PropertyDocumentService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Services.FloorPlanService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Services.EnergyCertificateService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Services.NeighborhoodService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Services.PropertyValuationService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Services.PropertyTaxService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Services.SchoolService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Services.NearbyHospitalService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Services.PublicTransportService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Services.ParkingFacilityService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Services.NearbyPharmacyService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Services.CrimeStatisticsService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Services.PropertyAmenityService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Services.FavoriteSearchService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Services.PropertyVisitService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Services.PropertyFraudReportService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Services.MortgageCalculatorService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Services.PropertyComparisonService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Services.PropertyAuctionService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Services.PropertySubscriptionService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Services.PropertyContractService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Services.PropertyReservationService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Services.PropertyExpenseService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Services.PropertyIncomeService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Services.PropertyCashFlowService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Services.PropertyMaintenanceScheduleService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Services.PropertyEnergyCertificateService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Services.PropertyInspectionService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Services.PropertyInsuranceService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Services.PropertyUtilityBillService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Services.PropertyLeaseService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Services.PropertyTenantService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Services.PropertyOwnerService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Services.PropertyPortfolioService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Services.PropertyKeyHandoverService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Services.PropertyViewingFeedbackService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Services.PropertyAccessibilityService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Services.PropertyPetPolicyService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Services.PropertyPhotoService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Services.LeadPipelineService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Services.LeadActivityService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Services.LeadTaskService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Services.LeadSmsService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Services.LeadMeetingService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Services.LeadCallService>();

builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationAuditRepository>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationAuditIntegrationService>();

builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationAuditService>();

builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationPersistentAuditService>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationBatchJobService>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationBatchJobRepository>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationRuntimeService>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationBatchRuntimeService>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationService>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationExecutionService>();

builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationExecutionStore>();



builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesNextBestActionService>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesRecommendationService>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesConversionPredictionService>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Core.Application.Interfaces.Services.IPropertyCustomerMatchService,
    REAL_ESTATE_CLEAN.Core.Application.Services.PropertyCustomerMatchService>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesRiskService>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesForecastService>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationBatchJobRecoveryService>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationBatchJobRetryService>();


// Legacy batch retry disabled until verified owner migration.


builder.Services.AddSingleton<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationRetryMetricsService>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationRetryEventRepository>();


builder.Services.AddHostedService<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationRetryEventCleanupWorker>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationRetryHealthService>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationRetryDashboardService>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationRetryAlertService>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationRetryAlertRepository>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationRetryAlertHistoryRepository>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationRetryAlertAnalyticsService>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationRetryRiskScoreService>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationRetryIncidentRepository>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationRetryIncidentService>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationRetryIncidentHistoryRepository>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationRetryIncidentAnalyticsService>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationRetryIncidentSlaService>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationRetryIncidentEscalationService>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationRetryIncidentEscalationRepository>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationRetryIncidentEscalationHistoryRepository>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationRetryIncidentEscalationAnalyticsService>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationOperationsReliabilityScoreService>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationOperationsReliabilityHistoryRepository>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationOperationsReliabilityTrendService>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationOperationsReliabilityAnomalyService>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationOperationsReliabilityAnomalyHistoryRepository>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationOperationsReliabilityAnomalyAnalyticsService>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationOperationsReliabilityAlertRepository>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationOperationsReliabilityAlertService>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationOperationsReliabilityAlertHistoryRepository>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationOperationsReliabilityAlertAnalyticsService>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationOperationsReliabilityAlertSlaService>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationOperationsReliabilityAlertSlaBreachRepository>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationOperationsReliabilityAlertSlaBreachService>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationOperationsReliabilityAlertSlaBreachAnalyticsService>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationOperationsReliabilityAlertSlaEscalationRepository>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationOperationsReliabilityAlertSlaEscalationService>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationOperationsReliabilityAlertSlaEscalationAnalyticsService>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationOperationsReliabilityEscalationSummaryService>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationOperationsHealthScoreService>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationOperationsHealthHistoryRepository>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationOperationsHealthHistoryService>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationOperationsHealthTrendService>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationOperationsHealthTrendAnomalyService>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationOperationsHealthIncidentRepository>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationOperationsHealthIncidentService>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationOperationsHealthIncidentAnalyticsService>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyVirtualTourRepository>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyVirtualTourService>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyVirtualTourViewerService>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.PropertyVirtualTourUploadService>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Core.Application.Services.FavoriteService>();

builder.Services.AddScoped<ProfileService>();
builder.Services.AddSingleton<SpamProtectionService>();
builder.Services.AddScoped<EmailSenderService>();
builder.Services.AddScoped<FcmPushSenderService>();
builder.Services.AddScoped<CurrentUserService>();

builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Subscriptions.PropertyQuotaService>();

builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Subscriptions.PackageService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Subscriptions.PaymentOrderService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Subscriptions.PaymentCheckoutSessionService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Subscriptions.PaymentCheckoutLifecycleService>();

builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Core.Application.Subscriptions.PaymentCheckoutRecoveryService>();
builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Core.Application.Subscriptions.IPaymentVerifier,
    REAL_ESTATE_CLEAN.Infrastructure.Payments.IyzicoPaymentVerifier>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Subscriptions.PaymentFulfillmentService>();

builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Subscriptions.PropertyPublicationService>();

builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Subscriptions.CustomerManagementService>();

builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Subscriptions.FeatureAccessService>();

builder.Services.AddScoped<REAL_ESTATE_CLEAN.Core.Application.Subscriptions.VirtualTourAccessService>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Core.Application.Subscriptions
        .VirtualTourMediaAccessService>();


// Dedicated media viewing authentication.
// Existing JWT authentication remains unchanged.

builder.Services.AddAuthentication()
    .AddCookie("EstarelqMedia", options =>
    {
        options.Cookie.Name = "Estarelq.Media";
        options.Cookie.HttpOnly = true;

        options.Cookie.SameSite =
            Microsoft.AspNetCore.Http.SameSiteMode.Strict;

        options.Cookie.SecurePolicy =
            builder.Environment.IsDevelopment()
                ? Microsoft.AspNetCore.Http.CookieSecurePolicy.SameAsRequest
                : Microsoft.AspNetCore.Http.CookieSecurePolicy.Always;

        options.Cookie.Path = "/";
        options.Cookie.IsEssential = true;

        options.ExpireTimeSpan =
            TimeSpan.FromMinutes(30);

        options.SlidingExpiration = false;

        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = 401;
            return Task.CompletedTask;
        };

        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = 403;
            return Task.CompletedTask;
        };
    });

builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Core.Application.Subscriptions.PropertyMediaAccessService>();

builder.Services.AddMemoryCache();

builder.Services.AddSingleton<
    REAL_ESTATE_CLEAN.Infrastructure.Payments.PaymentBrowserTicketStore>();


builder.Services.AddSingleton<
    REAL_ESTATE_CLEAN.Infrastructure.Security.MediaSessionTicketStore>();

builder.Services
    .AddOptions<Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationOptions>(
        "EstarelqMedia")
    .Configure<REAL_ESTATE_CLEAN.Infrastructure.Security.MediaSessionTicketStore>(
        (options, store) =>
        {
            options.SessionStore = store;
        });

builder.Services.AddSingleton<
    REAL_ESTATE_CLEAN.Infrastructure.Payments.IyzicoOptionsFactory>();

builder.Services.AddSingleton<REAL_ESTATE_CLEAN.Infrastructure.Payments.IyzicoCallbackOptions>();

builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Infrastructure.Payments.IIyzicoCheckoutGateway,
    REAL_ESTATE_CLEAN.Infrastructure.Payments.IyzicoCheckoutGateway>();

builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Infrastructure.Payments.IIyzicoReportingGateway,
    REAL_ESTATE_CLEAN.Infrastructure.Payments.IyzicoReportingGateway>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Infrastructure.Payments.IyzicoCheckoutStartService>();

builder.Services.AddHostedService<REAL_ESTATE_CLEAN.Core.Application.Subscriptions.PaymentCheckoutRecoveryWorker>();


builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = 429;

    options.AddPolicy("IyzicoCallbackRateLimit", context =>
        System.Threading.RateLimiting.RateLimitPartition
            .GetFixedWindowLimiter(
                "iyzico-callback-global",
                _ => new System.Threading.RateLimiting
                    .FixedWindowRateLimiterOptions
                {
                    PermitLimit = 120,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0,
                    AutoReplenishment = true
                }));
});

builder.Services.AddScoped<REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationDecisionService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationOrchestratorService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationAnalyticsService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationOptimizationService>();

builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Services.Ai.AutomationBackgroundOwner>();

builder.Services.AddHostedService<
    REAL_ESTATE_CLEAN.Services.Ai.AutomationScheduledExecutionWorker>();

builder.Services.AddSingleton<REAL_ESTATE_CLEAN.Infrastructure.Legal.LegalReadinessService>();
builder.Services.AddSingleton<REAL_ESTATE_CLEAN.Infrastructure.Legal.LegalDocumentCatalog>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Infrastructure.Legal.LegalAcceptanceService>();
builder.Services.AddScoped<REAL_ESTATE_CLEAN.Infrastructure.Legal.LegalCheckoutGuard>();


PdfSharp.Fonts.GlobalFontSettings.FontResolver =
    new REAL_ESTATE_CLEAN.Infrastructure.Legal.LegalFontResolver(
        Path.Combine(AppContext.BaseDirectory, "LegalFonts"));

builder.Services.AddSingleton<
    REAL_ESTATE_CLEAN.Infrastructure.Legal.LegalPdfService>();


builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Infrastructure.Legal.LegalEmailService>();

builder.Services.AddHostedService<REAL_ESTATE_CLEAN.Infrastructure.Legal.LegalEmailWorker>();





builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Infrastructure.Auth.EmailVerificationService>();

builder.Services.AddScoped<
    REAL_ESTATE_CLEAN.Infrastructure.Auth.VerificationEmailSender>();

var app = builder.Build();

 // Estarelq canonical HTTPS redirects
if (app.Environment.IsProduction())
{
    app.Use(async (context, next) =>
    {
        context.Response.OnStarting(() =>
        {
            var status = context.Response.StatusCode;
            var location = context.Response.Headers.Location;

            if (status >= 300 && status < 400 &&
                location.Count == 1 &&
                Uri.TryCreate(
                    location.ToString(),
                    UriKind.Absolute,
                    out var target) &&
                target.Scheme == Uri.UriSchemeHttp &&
                string.Equals(
                    target.Host,
                    "realestatefull.onrender.com",
                    StringComparison.OrdinalIgnoreCase) &&
                target.IsDefaultPort &&
                string.IsNullOrEmpty(target.UserInfo))
            {
                context.Response.Headers.Location =
                    "https://realestatefull.onrender.com" +
                    target.PathAndQuery +
                    target.Fragment;
            }

            return Task.CompletedTask;
        });

        await next(context);
    });
}


app.UseMiddleware<
    REAL_ESTATE_CLEAN.Infrastructure.Errors.ExceptionMiddleware>();


// Apply database migrations before starting background workers.
using (var databaseScope = app.Services.CreateScope())
{
    var database = databaseScope.ServiceProvider
        .GetRequiredService<AppDbContext>();

    app.Logger.LogInformation(
        "Applying database migrations.");

    await database.Database.MigrateAsync();

    app.Logger.LogInformation(
        "Database migrations completed successfully.");
}


// Protect virtual tour files before static file serving.
app.UseMiddleware<
    REAL_ESTATE_CLEAN.Infrastructure.Middleware.VirtualTourMediaMiddleware>();


app.Use(async (context, next) =>
{
    var path = context.Request.Path.Value ?? "";

    var isPublicMedia =
        path.StartsWith(
            "/uploads/properties/images/",
            StringComparison.OrdinalIgnoreCase) ||
        path.StartsWith(
            "/uploads/properties/videos/",
            StringComparison.OrdinalIgnoreCase);

    if (isPublicMedia)
    {
        try
        {
            var root =
                REAL_ESTATE_CLEAN.Infrastructure.Storage
                    .PublicMediaStorage.GetRoot(app.Environment);

            var directory = new DirectoryInfo(root);

            while (directory != null)
            {
                if ((directory.Attributes &
                    FileAttributes.ReparsePoint) != 0)
                {
                    context.Response.StatusCode = 404;
                    return;
                }

                directory = directory.Parent;
            }

            var current = root;

            foreach (var segment in path.TrimStart('/').Split('/'))
            {
                if (string.IsNullOrWhiteSpace(segment) ||
                    segment == "." ||
                    segment == ".." ||
                    segment.Contains((char)92))
                {
                    context.Response.StatusCode = 404;
                    return;
                }

                current = Path.Combine(current, segment);

                var attributes = File.GetAttributes(current);

                if ((attributes &
                    FileAttributes.ReparsePoint) != 0)
                {
                    context.Response.StatusCode = 404;
                    return;
                }
            }
        }
        catch (IOException)
        {
            context.Response.StatusCode = 404;
            return;
        }
        catch (UnauthorizedAccessException)
        {
            context.Response.StatusCode = 404;
            return;
        }
    }

    await next(context);
});

app.UseStaticFiles();

var publicMediaRoot =
    Environment.GetEnvironmentVariable("PUBLIC_MEDIA_ROOT");

if (!string.IsNullOrWhiteSpace(publicMediaRoot))
{
    var mediaRoot =
        REAL_ESTATE_CLEAN.Infrastructure.Storage
            .PublicMediaStorage.GetRoot(app.Environment);

    foreach (var folder in new[] { "images", "videos" })
    {
        var mediaDirectory = Path.Combine(
            mediaRoot, "uploads", "properties", folder);

        Directory.CreateDirectory(mediaDirectory);

        app.UseStaticFiles(new StaticFileOptions
        {
            FileProvider =
                new Microsoft.Extensions.FileProviders
                    .PhysicalFileProvider(mediaDirectory),

            RequestPath = "/uploads/properties/" + folder,

            ContentTypeProvider =
                new Microsoft.AspNetCore.StaticFiles
                    .FileExtensionContentTypeProvider(
                        new Dictionary<string, string>(
                            StringComparer.OrdinalIgnoreCase)
                        {
                            [".jpg"] = "image/jpeg",
                            [".jpeg"] = "image/jpeg",
                            [".png"] = "image/png",
                            [".webp"] = "image/webp",
                            [".mp4"] = "video/mp4",
                            [".webm"] = "video/webm",
                            [".mov"] = "video/quicktime"
                        }),

            OnPrepareResponse = context =>
            {
                context.Context.Response.Headers[
                    "X-Content-Type-Options"] = "nosniff";
            },

            ServeUnknownFileTypes = false
        });
    }
}

// Reject unsupported Iyzico callback requests before MVC.
app.Use(async (context, next) =>
{
    if (string.Equals(
        context.Request.Path.Value?.TrimEnd('/'),
        "/api/payments/iyzico/callback",
        StringComparison.OrdinalIgnoreCase))
    {
        context.Response.Headers["Cache-Control"] = "no-store";

        if (!HttpMethods.IsPost(context.Request.Method))
        {
            context.Response.Headers["Allow"] = "POST";
            context.Response.StatusCode = 405;
            return;
        }

        if (!System.Net.Http.Headers.MediaTypeHeaderValue.TryParse(
                context.Request.ContentType,
                out var mediaType) ||
            !string.Equals(
                mediaType.MediaType,
                "application/x-www-form-urlencoded",
                StringComparison.OrdinalIgnoreCase))
        {
            context.Response.StatusCode = 415;
            return;
        }
    }

    await next(context);
});

app.Use(async (context, next) =>
{
    if (string.Equals(
            context.Request.Path.Value,
            "/api/payment-orders/browser-checkout",
            StringComparison.OrdinalIgnoreCase) &&
        HttpMethods.IsPost(context.Request.Method))
    {
        if (!System.Net.Http.Headers.MediaTypeHeaderValue.TryParse(
                context.Request.ContentType,
                out var browserMediaType) ||
            !string.Equals(
                browserMediaType.MediaType,
                "application/json",
                StringComparison.OrdinalIgnoreCase))
        {
            context.Response.StatusCode = 415;
            return;
        }
    }

    await next(context);
});

app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapBlazorHub();
app.MapHub<global::ChatHub>("/chathub");
app.MapControllers()
    .RequireAuthorization()
    .Add(endpoint =>
    {
        var action = endpoint.Metadata
            .OfType<Microsoft.AspNetCore.Mvc.Controllers.ControllerActionDescriptor>()
            .FirstOrDefault();

        if (action == null)
            return;

        var personalControllers = new[]
        {
            "ChatController",
            "LeadController",
            "LeadActivityController",
            "LeadCallController",
            "LeadEmailController",
            "LeadMeetingController",
            "LeadPipelineController",
            "LeadSmsController",
            "LeadTaskController",
            "LeadDashboardController",
            "PropertyCustomerMatchController",
            "PropertyCustomerMatchSalesAutomationExecutionController",
            "PropertyAiCustomerSalesLeadForecastController",
            "AiCustomerRankingController",
            "MediaSessionController",
            "PaymentOrdersController",
            "LegalDocumentsController",
        "EmailVerificationController",
            "PropertyController",
            "PropertyMediaController",
            "PropertyMediaUploadController",
            "PropertyVirtualTourController",
            "IyzicoCallbackController"
        };

        if (!personalControllers.Contains(
            action.ControllerTypeInfo.Name))
        {
            endpoint.Metadata.Add(
                new Microsoft.AspNetCore.Authorization.AuthorizeAttribute
                {
                    Roles = "Admin"
                });
        }
    });


app.MapGet("/sitemap.xml", async (
    AppDbContext db,
    CancellationToken cancellationToken) =>
{
    const string baseUrl =
        "https://realestatefull.onrender.com";

    var propertyIds = await db.Properties
        .AsNoTracking()
        .Where(x => x.IsActive)
        .OrderBy(x => x.Id)
        .Select(x => x.Id)
        .ToListAsync(cancellationToken);

    System.Xml.Linq.XNamespace ns =
        "http://www.sitemaps.org/schemas/sitemap/0.9";

    var root = new System.Xml.Linq.XElement(ns + "urlset");

    var publicPaths = new[] { "/", "/search", "/packages" };

    foreach (var route in publicPaths)
    {
        root.Add(new System.Xml.Linq.XElement(ns + "url",
            new System.Xml.Linq.XElement(ns + "loc",
                baseUrl + route)));
    }

    foreach (var id in propertyIds)
    {
        root.Add(new System.Xml.Linq.XElement(ns + "url",
            new System.Xml.Linq.XElement(ns + "loc",
                $"{baseUrl}/properties/{id}")));
    }

    return Results.Text(
        root.ToString(),
        "application/xml",
        System.Text.Encoding.UTF8);
}).AllowAnonymous();

app.MapFallbackToPage("/_Host");


// Recover batch jobs that were left Running by a previous process.
using (var recoveryScope = app.Services.CreateScope())
{
    try
    {
        var recoveryService =
            recoveryScope.ServiceProvider
                .GetRequiredService<
                    REAL_ESTATE_CLEAN.Services.Ai.PropertyCustomerMatchSalesAutomationBatchJobRecoveryService>();

        var recoveryResult =
            await recoveryService
                .RecoverAsync();

        Console.WriteLine(
            $"Batch recovery: Status={recoveryResult.Status}, " +
            $"Found={recoveryResult.RunningJobsFound}, " +
            $"Recovered={recoveryResult.RecoveredJobs}, " +
            $"Failed={recoveryResult.FailedJobs}");
    }
    catch (Exception ex)
    {
        // Recovery failure must not prevent the web application from starting.
        Console.WriteLine(
            $"Batch recovery failed: {ex.Message}");
    }
}


// Recover stale checkout sessions before accepting requests.
await using (var checkoutRecoveryScope =
    app.Services.CreateAsyncScope())
{
    try
    {
        var checkoutRecoveryService =
            checkoutRecoveryScope.ServiceProvider
                .GetRequiredService<
                    REAL_ESTATE_CLEAN.Core.Application.Subscriptions
                        .PaymentCheckoutRecoveryService>();

        using var checkoutRecoveryTimeout =
            new CancellationTokenSource(
                TimeSpan.FromSeconds(15));

        var recoveredCheckoutCount =
            await checkoutRecoveryService.RecoverStaleAsync(
                checkoutRecoveryTimeout.Token);

        app.Logger.LogInformation(
            "Checkout startup recovery: Recovered={Count}",
            recoveredCheckoutCount);
    }
    catch (Exception)
    {
        app.Logger.LogWarning(
            "Checkout startup recovery failed. " +
            "Existing checkout protections remain active.");
    }
}

app.Run();
