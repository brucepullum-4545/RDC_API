using System.Globalization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using RDC_API.Application.Development;

namespace RDC_API.Infrastructure.Development;

/// <summary>Creates <see cref="LocalTestSessionPaths"/> when any Development local-test flag is enabled.</summary>
public static class LocalTestSessionBootstrap
{
    /// <summary>
    /// Returns session paths when <c>Development:DevLocalDb</c>, <c>DevLocalFileSave</c>, or <c>DevLogging</c> is true
    /// and the host environment is Development; otherwise <c>null</c>.
    /// </summary>
    public static LocalTestSessionPaths? TryCreateSession(IHostEnvironment env, IConfiguration configuration)
    {
        var opts = configuration.GetSection(DevelopmentTestingOptions.SectionName).Get<DevelopmentTestingOptions>()
            ?? new DevelopmentTestingOptions();

        var any = opts.DevLocalDb || opts.DevLocalFileSave || opts.DevLogging;
        if (!any)
            return null;

        if (!env.IsDevelopment() && !string.Equals(env.EnvironmentName, "Development", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "Development:DevLocalDb, DevLocalFileSave, or DevLogging is set but the environment is not Development. Remove these flags or set ASPNETCORE_ENVIRONMENT=Development.");
        }

        if (opts.DevLocalDb != opts.DevLocalFileSave && (opts.DevLocalDb || opts.DevLocalFileSave))
        {
            throw new InvalidOperationException(
                "Development:DevLocalDb and Development:DevLocalFileSave must both be true or both false.");
        }

        var sessionId = DateTime.UtcNow.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
        var sessionRoot = Path.GetFullPath(Path.Combine(env.ContentRootPath, "LOCALTEST", sessionId));
        var paths = new LocalTestSessionPaths(sessionRoot, sessionId);
        paths.EnsureDirectories();
        return paths;
    }
}
