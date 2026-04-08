using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using RDC_API.Application.Development;
using RDC_API.Application.Wfed.Building;
using RDC_API.Infrastructure.Development;

namespace RDC_API.Infrastructure.DependencyInjection;

/// <summary>Points WFED build output at LOCALTEST/…/TRANSMITDATA/build when local dev flags are enabled.</summary>
/// <remarks>
/// Uses <see cref="IPostConfigureOptions{TOptions}"/> so this runs after <c>Configure&lt;T&gt;(IConfiguration)</c>
/// from <see cref="WfedServiceCollectionExtensions.AddWfedPipeline"/> — otherwise appsettings clears
/// <see cref="WfedDepositFileStorageOptions.BuildOutputRoot"/>.
/// </remarks>
internal sealed class WfedDepositFileStorageDevelopmentConfigure : IPostConfigureOptions<WfedDepositFileStorageOptions>
{
    private readonly LocalTestSessionPaths _paths;
    private readonly IHostEnvironment _env;
    private readonly DevelopmentTestingOptions _dev;

    public WfedDepositFileStorageDevelopmentConfigure(
        IOptions<DevelopmentTestingOptions> devOpts,
        LocalTestSessionPaths paths,
        IHostEnvironment env)
    {
        _paths = paths;
        _env = env;
        _dev = devOpts.Value;
    }

    public void PostConfigure(string? name, WfedDepositFileStorageOptions opts)
    {
        if (!DevelopmentTestingServiceCollectionExtensions.UseDevelopmentLocalStore(_env, _dev))
            return;
        opts.BuildOutputRoot = _paths.BuildOutputDirectory; // LOCALTEST/…/TRANSMITDATA/build
    }
}
