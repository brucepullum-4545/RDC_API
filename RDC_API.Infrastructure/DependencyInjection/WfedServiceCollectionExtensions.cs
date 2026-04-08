using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RDC_API.Application.Development;
using RDC_API.Application.Wfed.Batch;
using RDC_API.Application.Wfed.Building;
using RDC_API.Application.Wfed.Confirmation;
using RDC_API.Application.Wfed.Images;
using RDC_API.Application.Wfed.TestTransmission;
using RDC_API.Application.Wfed.Transmission;
using RDC_API.Application.Wfed.Validation;
using RDC_API.Infrastructure.Development;
using RDC_API.Infrastructure.Wfed;
using RDC_API.Infrastructure.Wfed.TestTransmission;

namespace RDC_API.Infrastructure.DependencyInjection;

/// <summary>
/// WFED pipeline: queued deposits, file build/validate, transmit, confirmation, certification test helpers.
/// </summary>
public static class WfedServiceCollectionExtensions
{
    public static IServiceCollection AddWfedPipeline(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment hostEnvironment)
    {
        var devOpts = configuration.GetSection(DevelopmentTestingOptions.SectionName).Get<DevelopmentTestingOptions>()
            ?? new DevelopmentTestingOptions();

        services.Configure<WfedDepositFileStorageOptions>(
            configuration.GetSection(WfedDepositFileStorageOptions.SectionName));
        services.Configure<WfedScheduledCutoffOptions>(
            configuration.GetSection(WfedScheduledCutoffOptions.SectionName));

        services.AddSingleton<IWfedCutoffScheduleState, WfedCutoffScheduleState>();
        services.AddSingleton<IWfedCutoffScheduleCalculator, WfedCutoffScheduleCalculator>();

        services.AddScoped<IWfedQueuedDepositRepository>(sp =>
        {
            if (DevelopmentTestingServiceCollectionExtensions.UseDevelopmentLocalStore(
                    hostEnvironment,
                    sp.GetRequiredService<IOptions<DevelopmentTestingOptions>>().Value))
                return sp.GetRequiredService<DevLocalWfedQueuedDepositRepository>();
            return sp.GetRequiredService<SqlWfedQueuedDepositRepository>();
        });
        services.AddScoped<SqlWfedQueuedDepositRepository>();
        if (DevelopmentTestingServiceCollectionExtensions.UseDevelopmentLocalStore(hostEnvironment, devOpts))
            services.AddScoped<DevLocalWfedQueuedDepositRepository>();

        services.AddScoped<IWfedDepositLifecycleRepository>(sp =>
        {
            if (DevelopmentTestingServiceCollectionExtensions.UseDevelopmentLocalStore(
                    hostEnvironment,
                    sp.GetRequiredService<IOptions<DevelopmentTestingOptions>>().Value))
                return sp.GetRequiredService<DevLocalWfedDepositLifecycleRepository>();
            return sp.GetRequiredService<SqlWfedDepositLifecycleRepository>();
        });
        services.AddScoped<SqlWfedDepositLifecycleRepository>();
        if (DevelopmentTestingServiceCollectionExtensions.UseDevelopmentLocalStore(hostEnvironment, devOpts))
            services.AddScoped<DevLocalWfedDepositLifecycleRepository>();

        services.AddScoped<IWfedDepositArtifactPathResolver, WfedDepositArtifactPathResolver>();
        services.AddScoped<IWfedOutboundTransmissionLogRepository, NoOpWfedOutboundTransmissionLogRepository>();

        services.AddScoped<IWfedDepositFileBuilder>(sp =>
        {
            if (DevelopmentTestingServiceCollectionExtensions.UseDevelopmentLocalStore(
                    hostEnvironment,
                    sp.GetRequiredService<IOptions<DevelopmentTestingOptions>>().Value))
            {
                return new WfedDepositFileBuilderLocalTest(
                    sp.GetRequiredService<IWfedQueuedDepositRepository>(),
                    sp.GetRequiredService<LocalTestSessionPaths>(),
                    sp.GetRequiredService<IOptions<WfedDepositFileStorageOptions>>(),
                    sp.GetRequiredService<ILogger<WfedDepositFileBuilderLocalTest>>());
            }

            return new WfedDepositFileBuilderPending(sp.GetRequiredService<IWfedQueuedDepositRepository>());
        });
        services.AddScoped<IWfedDepositFilePreflightValidator, WfedDepositFilePreflightValidator>();
        services.AddScoped<IWfedDepositFileValidator, WfedDepositFileAggregateValidator>();
        services.AddScoped<IWfedTransmissionClient>(sp =>
        {
            if (DevelopmentTestingServiceCollectionExtensions.UseDevelopmentLocalStore(
                    hostEnvironment,
                    sp.GetRequiredService<IOptions<DevelopmentTestingOptions>>().Value))
            {
                return new WfedTransmissionClientDevelopment(
                    sp.GetRequiredService<LocalTestSessionPaths>(),
                    sp.GetRequiredService<LocalDepositJsonStore>());
            }

            return new WfedTransmissionClientPending();
        });
        services.AddScoped<IWfedConfirmationIngestionService, WfedConfirmationIngestionServicePending>();

        services.AddSingleton<IWfedTestTransmissionFileGenerator, WfedTestTransmissionFileGenerator>();
        services.AddSingleton<IWfedCheckImageToTiffConverter, WfedCheckImageToTiffConverter>();

        services.AddHostedService<WfedCutoffScheduledWorker>();

        return services;
    }
}
