using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using NearMiss.Application.Users;
using NearMiss.Infrastructure.Identity;
using NearMiss.Infrastructure.Persistence;
using NearMiss.Web.Security;

namespace NearMiss.Web.Setup;

public static class RateLimits
{
    public const string SignIn = "sign-in";
}

public static class ServiceSetup
{
    public static IServiceCollection AddNearMissIdentity(this IServiceCollection services)
    {
        services
            .AddIdentityCore<AppUser>(options =>
            {
                options.User.RequireUniqueEmail = true;
                // Length over composition rules, as NIST SP 800-63B recommends.
                options.Password.RequiredLength = 10;
                options.Password.RequireDigit = false;
                options.Password.RequireLowercase = false;
                options.Password.RequireUppercase = false;
                options.Password.RequireNonAlphanumeric = false;
                options.Lockout.MaxFailedAccessAttempts = 5;
                options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
            })
            .AddEntityFrameworkStores<NearMissDbContext>()
            .AddSignInManager<AppSignInManager>()
            .AddClaimsPrincipalFactory<AppClaimsPrincipalFactory>();

        services.AddAuthentication(IdentityConstants.ApplicationScheme).AddIdentityCookies();
        services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.Name = "nearmiss.auth";
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Lax;
            // Secure whenever the request came over HTTPS (behind a proxy, see ReverseProxy:Enabled).
            options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
            options.LoginPath = "/account/login";
            options.ExpireTimeSpan = TimeSpan.FromHours(8);
            options.SlidingExpiration = true;
            // A signed-in person without the right role gets a plain 403 page, not a redirect.
            options.Events.OnRedirectToAccessDenied = context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            };
        });
        // Check the account on every request, so deactivation and role changes apply at once.
        services.Configure<SecurityStampValidatorOptions>(options => options.ValidationInterval = TimeSpan.Zero);

        services.AddDataProtection()
            .SetApplicationName("NearMiss")
            .PersistKeysToDbContext<NearMissDbContext>();

        return services;
    }

    public static IServiceCollection AddNearMissWeb(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddControllersWithViews(options =>
        {
            options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
            options.Filters.Add<AppExceptionFilter>();
        });

        // Like the sign-in cookie: HTTPS-only whenever the request came over HTTPS.
        services.AddAntiforgery(options => options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest);
        services.Configure<CookieTempDataProviderOptions>(options => options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest);

        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())
            .AddPolicy(Policies.Manager, policy => policy.RequireRole(nameof(Role.Supervisor), nameof(Role.Admin)))
            .AddPolicy(Policies.Admin, policy => policy.RequireRole(nameof(Role.Admin)));

        services.AddHealthChecks().AddDbContextCheck<NearMissDbContext>();

        var signInPerMinute = configuration.GetSection("RateLimiting").Get<RateLimitingOptions>()?.SignInPerMinute ?? 10;
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(RateLimits.SignIn, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = signInPerMinute,
                    Window = TimeSpan.FromMinutes(1),
                    QueueLimit = 0,
                }));
        });

        services.Configure<ReverseProxyOptions>(configuration.GetSection("ReverseProxy"));
        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            // The proxy's address is not known in advance on container platforms.
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
        });

        services.Configure<DatabaseOptions>(configuration.GetSection("Database"));
        services.Configure<DemoOptions>(configuration.GetSection("Demo"));
        services.Configure<InitialAdminOptions>(configuration.GetSection("Admin"));
        services.Configure<SiteOptions>(configuration.GetSection("Site"));
        services.AddSingleton<SiteTime>();
        services.AddScoped<AccountSeeder>();
        services.AddScoped<DemoSeeder>();
        services.AddScoped<TestSpaces>();
        if (configuration.GetSection("Demo").Get<DemoOptions>()?.Enabled == true)
        {
            services.AddHostedService<DemoMaintenance>();
        }
        return services;
    }
}
