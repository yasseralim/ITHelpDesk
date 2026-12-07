using System.Globalization;
using System.Security.Claims;
using IThelp.Components;
using IThelp.Data;
using IThelp.Data.Seed;
using IThelp.Middleware;
using IThelp.Models.Identity;
using IThelp.Services.Implementations;
using IThelp.Services.Interfaces;
using IThelp.Services.Security;
using IThelp.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using Microsoft.FluentUI.AspNetCore.Components;

namespace IThelp;

public class Program
{
    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // 1. Database (EF Core 10 + IDbContextFactory for Blazor Interactive Server safety)
        var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured. Configure it via User Secrets or Environment Variables.");

        builder.Services.AddDbContextFactory<ApplicationDbContext>(options =>
            options.UseSqlServer(connectionString, sql =>
                sql.EnableRetryOnFailure(maxRetryCount: 3, maxRetryDelay: TimeSpan.FromSeconds(5), errorNumbersToAdd: null)));

        builder.Services.AddScoped(sp =>
            sp.GetRequiredService<IDbContextFactory<ApplicationDbContext>>().CreateDbContext());

        // 2. Persistent Data Protection Keys (required for IIS / Windows Server deployment)
        var keysPath = builder.Configuration["DataProtection:KeysPath"] ?? Path.Combine(AppContext.BaseDirectory, "App_Data", "DataProtectionKeys");
        var fullKeysPath = Path.GetFullPath(keysPath);
        Directory.CreateDirectory(fullKeysPath);
        builder.Services.AddDataProtection()
            .SetApplicationName("ITHelpDesk")
            .PersistKeysToFileSystem(new DirectoryInfo(fullKeysPath));

        // 3. ASP.NET Core Identity
        builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
        {
            options.User.RequireUniqueEmail = true;
            options.SignIn.RequireConfirmedAccount = false;

            options.Password.RequiredLength = 8;
            options.Password.RequireDigit = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireUppercase = true;
            options.Password.RequireNonAlphanumeric = false;

            options.Lockout.AllowedForNewUsers = true;
            options.Lockout.MaxFailedAccessAttempts = 5;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        })
        .AddEntityFrameworkStores<ApplicationDbContext>()
        .AddDefaultTokenProviders();

        builder.Services.ConfigureApplicationCookie(options =>
        {
            options.LoginPath = "/account/login";
            options.LogoutPath = "/account/logout";
            options.AccessDeniedPath = "/account/access-denied";
            options.ExpireTimeSpan = TimeSpan.FromHours(8);
            options.SlidingExpiration = true;
            options.Cookie.Name = "ITHelpDesk.Auth";
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        });

        builder.Services.Configure<SecurityStampValidatorOptions>(options =>
        {
            options.ValidationInterval = TimeSpan.FromMinutes(5);
        });

        // 4. Authorization Policies & Resource-Based Handlers
        builder.Services.AddAuthorization(options => options.AddApplicationPolicies());
        builder.Services.AddScoped<IAuthorizationHandler, TicketAuthorizationHandler>();
        builder.Services.AddCascadingAuthenticationState();
        builder.Services.AddHttpContextAccessor();

        // 5. Localization (Arabic ar-EG default + English en-US)
        builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");
        var supportedCultures = new[]
        {
            new CultureInfo(CultureHelper.ArabicCulture),
            new CultureInfo(CultureHelper.EnglishCulture)
        };
        builder.Services.Configure<RequestLocalizationOptions>(options =>
        {
            options.DefaultRequestCulture = new RequestCulture(CultureHelper.ArabicCulture);
            options.SupportedCultures = supportedCultures;
            options.SupportedUICultures = supportedCultures;
            options.RequestCultureProviders = new List<IRequestCultureProvider>
            {
                new CookieRequestCultureProvider()
            };
        });

        // 6. Blazor Interactive Server & Fluent UI Blazor
        builder.Services.AddRazorComponents()
            .AddInteractiveServerComponents(options =>
            {
                options.DetailedErrors = builder.Environment.IsDevelopment();
            });
        builder.Services.AddFluentUIComponents();

        // 7. Application Services
        builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
        builder.Services.AddScoped<ISystemSettingService, SystemSettingService>();
        builder.Services.AddScoped<ISlaService, SlaService>();
        builder.Services.AddScoped<INotificationService, NotificationService>();
        builder.Services.AddScoped<ITicketWorkflowService, TicketWorkflowService>();
        builder.Services.AddScoped<IAttachmentService, AttachmentService>();
        builder.Services.AddScoped<ITicketService, TicketService>();
        builder.Services.AddScoped<IDashboardService, DashboardService>();
        builder.Services.AddScoped<IReportService, ReportService>();
        builder.Services.AddScoped<IReportExportService, ReportExportService>();
        builder.Services.AddScoped<IUserManagementService, UserManagementService>();
        builder.Services.AddScoped<IDepartmentService, DepartmentService>();
        builder.Services.AddScoped<ICategoryService, CategoryService>();
        builder.Services.AddScoped<DatabaseSeeder>();

        var app = builder.Build();

        // Idempotent startup seed (safe if DB already seeded; never destructive)
        using (var scope = app.Services.CreateScope())
        {
            var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
            try
            {
                var seeder = scope.ServiceProvider.GetRequiredService<DatabaseSeeder>();
                await seeder.SeedAsync();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Database seeding encountered an error during startup.");
            }
        }

        // HTTP Pipeline
        app.UseMiddleware<GlobalExceptionMiddleware>();

        if (!app.Environment.IsDevelopment())
        {
            app.UseExceptionHandler("/Error", createScopeForErrors: true);
            app.UseHsts();
        }

        app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
        app.UseHttpsRedirection();
        app.UseRequestLocalization();

        app.UseAuthentication();
        app.UseMiddleware<ActiveUserMiddleware>();
        app.UseAuthorization();
        app.UseAntiforgery();

        // Internal Blazor App Endpoints (Cookie & Authorized File Streaming — NOT a Web API)
        app.MapGet("/culture/set", async (
            string? culture,
            string? redirectUri,
            HttpContext httpContext,
            UserManager<ApplicationUser> userManager) =>
        {
            if (string.IsNullOrWhiteSpace(culture) || !CultureHelper.SupportedCultures.Contains(culture))
                culture = CultureHelper.ArabicCulture;

            httpContext.Response.Cookies.Append(
                CookieRequestCultureProvider.DefaultCookieName,
                CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(culture)),
                new CookieOptions
                {
                    Expires = DateTimeOffset.UtcNow.AddYears(1),
                    IsEssential = true,
                    HttpOnly = false,
                    SameSite = SameSiteMode.Lax
                });

            if (httpContext.User.Identity?.IsAuthenticated == true)
            {
                var uid = httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (!string.IsNullOrEmpty(uid))
                {
                    var user = await userManager.FindByIdAsync(uid);
                    if (user is not null && user.PreferredLanguage != culture)
                    {
                        user.PreferredLanguage = culture;
                        await userManager.UpdateAsync(user);
                    }
                }
            }

            var safeRedirect = !string.IsNullOrWhiteSpace(redirectUri) && Uri.IsWellFormedUriString(redirectUri, UriKind.Relative)
                ? redirectUri
                : "/";

            return Results.LocalRedirect(safeRedirect);
        });

        app.MapPost("/account/perform-logout", async (SignInManager<ApplicationUser> signInManager) =>
        {
            await signInManager.SignOutAsync();
            return Results.LocalRedirect("/account/login");
        }).RequireAuthorization();

        app.MapGet("/attachments/download/{id:int}", async (
            int id,
            IAttachmentService attachmentService,
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            var result = await attachmentService.GetDownloadStreamAsync(id, ct);
            if (!result.Succeeded)
            {
                return result.ErrorMessage == "AccessDenied"
                    ? Results.Forbid()
                    : Results.NotFound();
            }

            httpContext.Response.Headers["X-Content-Type-Options"] = "nosniff";
            return Results.File(result.Data.FileStream, result.Data.ContentType, result.Data.OriginalFileName);
        }).RequireAuthorization();

        app.MapGet("/reports/export/{format}", async (
            string format,
            DateTime? fromDate,
            DateTime? toDate,
            int? departmentId,
            string? supportAgentId,
            int? categoryId,
            int? priorityId,
            int? statusId,
            IReportService reportService,
            IReportExportService exportService,
            CancellationToken ct) =>
        {
            var filter = new ReportFilterVm
            {
                FromDate = fromDate,
                ToDate = toDate,
                DepartmentId = departmentId,
                SupportAgentId = supportAgentId,
                CategoryId = categoryId,
                PriorityId = priorityId,
                StatusId = statusId
            };

            var report = await reportService.GetGeneralReportAsync(filter, ct);
            var isArabic = CultureHelper.IsArabic;

            if (string.Equals(format, "excel", StringComparison.OrdinalIgnoreCase))
            {
                var bytes = exportService.ExportToExcel(report, filter, isArabic);
                return Results.File(
                    bytes,
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    $"ITHelpDesk-Report-{DateTime.UtcNow:yyyyMMdd-HHmm}.xlsx");
            }

            if (string.Equals(format, "pdf", StringComparison.OrdinalIgnoreCase))
            {
                var bytes = exportService.ExportToPdf(report, filter, isArabic);
                return Results.File(
                    bytes,
                    "application/pdf",
                    $"ITHelpDesk-Report-{DateTime.UtcNow:yyyyMMdd-HHmm}.pdf");
            }

            return Results.BadRequest();
        }).RequireAuthorization(AuthorizationPolicies.RequireSupervisorOrAdmin);

        app.MapStaticAssets();
        app.MapRazorComponents<App>()
            .AddInteractiveServerRenderMode();

        await app.RunAsync();
    }
}
