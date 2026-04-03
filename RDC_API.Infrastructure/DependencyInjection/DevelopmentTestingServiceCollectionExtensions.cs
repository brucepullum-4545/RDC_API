using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RDC_API.Application.CheckCapture;
using RDC_API.Application.Development;
using RDC_API.Application.Wfed.Building;
using RDC_API.Infrastructure.CheckCapture;
using RDC_API.Infrastructure.Development;
using RDC_API.Infrastructure.Wfed;

namespace RDC_API.Infrastructure.DependencyInjection;

internal static class DevelopmentTestingServiceCollectionExtensions
{
    public static bool UseDevelopmentLocalStore(IHostEnvironment env, DevelopmentTestingOptions opts) =>
        env.IsDevelopment() && opts.DevLocalDb && opts.DevLocalFileSave;

    internal static void AddDevelopmentTestingInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment hostEnvironment,
        LocalTestSessionPaths? localTestSession)
    {
        services.Configure<DevelopmentTestingOptions>(configuration.GetSection(DevelopmentTestingOptions.SectionName));
        var opts = configuration.GetSection(DevelopmentTestingOptions.SectionName).Get<DevelopmentTestingOptions>()
            ?? new DevelopmentTestingOptions();

        if (localTestSession is not null && UseDevelopmentLocalStore(hostEnvironment, opts))
        {
            services.AddSingleton<LocalDepositJsonStore>();
            services.AddSingleton<IConfigureOptions<WfedDepositFileStorageOptions>, WfedDepositFileStorageDevelopmentConfigure>();
        }

        services.AddScoped<ICheckImageStorage>(sp =>
        {
            var env = sp.GetRequiredService<IHostEnvironment>();
            var o = sp.GetRequiredService<IOptions<DevelopmentTestingOptions>>().Value;
            if (UseDevelopmentLocalStore(env, o))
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
