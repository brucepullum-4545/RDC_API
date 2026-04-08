using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace RDC_API.Api.Authentication;

/// <summary>
/// Accepts a fixed bearer token for local development (ng serve + dotnet run) without Entra.
/// Registered only when <see cref="LocalDevAuthOptions.Enabled"/> is true in Development.
/// </summary>
public sealed class LocalDevBearerAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    private readonly LocalDevAuthOptions _options;

    public LocalDevBearerAuthenticationHandler(
        IOptionsSnapshot<LocalDevAuthOptions> localDevOptions,
        IOptionsMonitor<AuthenticationSchemeOptions> schemeOptions,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : base(schemeOptions, logger, encoder)
    {
        _options = localDevOptions.Value;
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (string.IsNullOrEmpty(_options.BearerToken))
            return Task.FromResult(AuthenticateResult.Fail("Local dev bearer token is not configured."));

        if (!Request.Headers.TryGetValue("Authorization", out var values))
            return Task.FromResult(AuthenticateResult.Fail("Missing Authorization header."));

        var auth = values.ToString();
        if (!auth.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return Task.FromResult(AuthenticateResult.Fail("Expected Bearer token."));

        var token = auth["Bearer ".Length..].Trim();
        if (!string.Equals(token, _options.BearerToken, StringComparison.Ordinal))
            return Task.FromResult(AuthenticateResult.Fail("Invalid bearer token."));

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, "local-dev-user"),
            new Claim("sub", "local-dev-user"),
        };
        var identity = new ClaimsIdentity(claims, Scheme.Name);
        var principal = new ClaimsPrincipal(identity);
        return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(principal, Scheme.Name)));
    }
}
