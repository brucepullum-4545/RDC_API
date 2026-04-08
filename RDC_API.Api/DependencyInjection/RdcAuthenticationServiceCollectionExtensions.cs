using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using RDC_API.Api.Authentication;

namespace RDC_API.Api.DependencyInjection;

public static class RdcAuthenticationServiceCollectionExtensions
{
    /// <summary>
    /// JWT Bearer (OIDC / Microsoft Entra–compatible), default-deny authorization, rate limiting, forwarded headers.
    /// In Development, optional static bearer token (see <see cref="LocalDevAuthOptions"/>) replaces Entra for local SPA testing.
    /// </summary>
    public static IServiceCollection AddRdcAuthenticationServices(
        this IServiceCollection services,
        IConfiguration configuration,
        IWebHostEnvironment environment)
    {
        var localDevSection = configuration.GetSection(LocalDevAuthOptions.SectionName);
        var localDev = localDevSection.Get<LocalDevAuthOptions>() ?? new LocalDevAuthOptions();
        var useLocalDev = environment.IsDevelopment() && localDev.Enabled;

        if (useLocalDev)
        {
            if (string.IsNullOrWhiteSpace(localDev.BearerToken))
                throw new InvalidOperationException(
                    "Authentication:LocalDev:Enabled is true but BearerToken is empty. Set Authentication:LocalDev:BearerToken in appsettings.Development.json.");

            services.Configure<LocalDevAuthOptions>(localDevSection);
            services
                .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddScheme<AuthenticationSchemeOptions, LocalDevBearerAuthenticationHandler>(
                    JwtBearerDefaults.AuthenticationScheme,
                    _ => { });
        }
        else
        {
            var authority = configuration["Authentication:Bearer:Authority"];
            var audience = configuration["Authentication:Bearer:Audience"];

            if (string.IsNullOrWhiteSpace(authority) || string.IsNullOrWhiteSpace(audience))
            {
                throw new InvalidOperationException(
                    "Authentication is required: set Authentication:Bearer:Authority and Authentication:Bearer:Audience " +
                    "(Microsoft Entra / OIDC). See SECURITY.md. Use dotnet user-secrets or environment variables locally.");
            }

            if (!Uri.TryCreate(authority, UriKind.Absolute, out _))
                throw new InvalidOperationException("Authentication:Bearer:Authority must be an absolute URI.");

            services
                .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.Authority = authority;
                    options.Audience = audience;
                    options.RequireHttpsMetadata = !environment.IsDevelopment();
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateAudience = true,
                        ValidAudience = audience,
                        ValidateIssuer = true,
                        NameClaimType = ClaimTypes.NameIdentifier,
                        RoleClaimType = ClaimTypes.Role
                    };
                });
        }

        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
        });

        services.AddAuthorization(options =>
        {
            options.FallbackPolicy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .Build();
        });

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy("check-capture", httpContext =>
            {
                var sub = httpContext.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "anon";
                var ip = httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";
                var partition = $"{ip}:{sub}";
                return RateLimitPartition.GetFixedWindowLimiter(
                    partition,
                    _ => new FixedWindowRateLimiterOptions
                    {
                        AutoReplenishment = true,
                        PermitLimit = 60,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0
                    });
            });
        });

        return services;
    }
}
