using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RDC_API.Application.CheckCapture;
using RDC_API.Application.Development;
using RDC_API.Application.Wfed;
using RDC_API.Application.Wfed.Building;
using RDC_API.Infrastructure.CheckCapture;
using RDC_API.Infrastructure.Development;
using RDC_API.Infrastructure.Wfed;

namespace RDC_API.Infrastructure.DependencyInjection;

internal static class DevelopmentTestingServiceCollectionExtensions
{
    /// <summary>True when <c>Development:DevLocalJSON</c> — JSON and LOCALTEST replace SQL Server for supported repositories (not gated on <c>DevLocalFileSave</c>).</summary>
    public static bool UseDevelopmentLocalStore(IHostEnvironment env, DevelopmentTestingOptions opts) =>
        env.IsDevelopment() && opts.DevLocalJSON;

    internal static void AddDevelopmentTestingInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment hostEnvironment,
        LocalTestSessionPaths? localTestSession)
    {
        services.Configure<DevelopmentTestingOptions>(configuration.GetSection(DevelopmentTestingOptions.SectionName));
        var opts = configuration.GetSection(DevelopmentTestingOptions.SectionName).Get<DevelopmentTestingOptions>()
            ?? new DevelopmentTestingOptions();

        if (hostEnvironment.IsDevelopment())
        {
            var modesSelected = (opts.DevLocalJSON ? 1 : 0) + (opts.DevLocalDb ? 1 : 0) + (opts.DevClientDb ? 1 : 0);
            if (modesSelected > 1)
                throw new InvalidOperationException(
                    "Only one of Development:DevLocalJSON, Development:DevLocalDb, or Development:DevClientDb can be true.");
        }

        if (UseDevelopmentLocalStore(hostEnvironment, opts) && localTestSession is not null)
        {
            // DevLocalJSON: persist what SQL would hold under LOCALTEST/SQLDATA as JSON (no SQL Server).
            services.AddScoped<IRdcApplicationSettingsRepository, LocalJsonRdcApplicationSettingsRepository>();
            services.AddScoped<IRdcPropertyDepositProfileRepository, LocalJsonRdcPropertyDepositProfileRepository>();
            services.AddSingleton<LocalDepositJsonStore>();
            services.AddSingleton<IPostConfigureOptions<WfedDepositFileStorageOptions>, WfedDepositFileStorageDevelopmentConfigure>();
        }

        services.AddScoped<ICheckImageStorage>(sp =>
        {
            var env = sp.GetRequiredService<IHostEnvironment>();
            var o = sp.GetRequiredService<IOptions<DevelopmentTestingOptions>>().Value;
            if (env.IsDevelopment() && o.DevLocalFileSave)
                return new DevLocalCheckImageStorage(sp.GetRequiredService<LocalTestSessionPaths>());
            return new LocalFileShareCheckImageStorage(sp.GetRequiredService<IRdcApplicationSettingsRepository>());
        });

        services.AddScoped<ICheckCaptureSubmissionRepository>(sp =>
        {
            var env = sp.GetRequiredService<IHostEnvironment>();
            var o = sp.GetRequiredService<IOptions<DevelopmentTestingOptions>>().Value;
            if (UseDevelopmentLocalStore(env, o))
                return new DevLocalCheckCaptureSubmissionRepository(sp.GetRequiredService<LocalDepositJsonStore>());
            return new SqlCheckCaptureSubmissionRepository(
                sp.GetRequiredService<IConfiguration>(),
                sp.GetRequiredService<ILogger<SqlCheckCaptureSubmissionRepository>>());
        });
    }
}
