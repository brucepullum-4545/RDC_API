using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using RDC_API.Application.CheckCapture;
using RDC_API.Application.Health;
using RDC_API.Application.Wfed;
using RDC_API.Infrastructure.CheckCapture;
using RDC_API.Infrastructure.Development;
using RDC_API.Infrastructure.Health;
using RDC_API.Infrastructure.Wfed;

namespace RDC_API.Infrastructure.DependencyInjection;

public static class InfrastructureServiceCollectionExtensions
{
    /// <summary>
    /// Registers infrastructure implementations (repositories, external clients).
    /// </summary>
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment hostEnvironment,
        LocalTestSessionPaths? localTestSession = null)
    {
        services.AddScoped<IHealthRepository, HealthRepository>();
        services.AddScoped<IRdcApplicationSettingsRepository, SqlRdcApplicationSettingsRepository>();
        services.AddScoped<IRdcPropertyDepositProfileRepository, SqlRdcPropertyDepositProfileRepository>();
        services.AddScoped<ICheckCapturePolicy, SqlCheckCapturePolicy>();
        // DevLocalJSON: AddDevelopmentTestingInfrastructure re-registers JSON repos last (overrides SQL above).
        services.AddDevelopmentTestingInfrastructure(configuration, hostEnvironment, localTestSession);
        services.AddScoped<ICheckImageFormatValidator, TiffCheckImageFormatValidator>();
        services.AddScoped<IPropertyDepositAccountResolver, DatabasePropertyDepositAccountResolver>();

        services.AddWfedPipeline(configuration, hostEnvironment);
        return services;
    }
}
