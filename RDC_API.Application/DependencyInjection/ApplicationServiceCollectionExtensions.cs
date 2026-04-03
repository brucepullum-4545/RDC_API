using Microsoft.Extensions.DependencyInjection;
using RDC_API.Application.CheckCapture;
using RDC_API.Application.DepositProviders;
using RDC_API.Application.Health;
using RDC_API.Application.Wfed.Banking;
using RDC_API.Application.Wfed.Batch;

namespace RDC_API.Application.DependencyInjection;

public static class ApplicationServiceCollectionExtensions
{
    /// <summary>
    /// Registers application (service) layer types.
    /// </summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddSingleton<IWfedBankingDateResolver, DefaultWfedBankingDateResolver>();
        services.AddSingleton<IRdcDepositBankProvider, WellsFargoWfedDepositBankProvider>();
        services.AddScoped<IHealthService, HealthService>();
        services.AddScoped<ICheckCaptureValidationService, CheckCaptureValidationService>();
        services.AddScoped<IWfedCutoffBatchOrchestrator, WfedCutoffBatchOrchestrator>();
        return services;
    }
}
