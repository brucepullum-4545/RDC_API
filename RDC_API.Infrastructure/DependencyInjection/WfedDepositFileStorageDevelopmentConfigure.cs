using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using RDC_API.Application.Development;
using RDC_API.Application.Wfed.Building;
using RDC_API.Infrastructure.Development;

namespace RDC_API.Infrastructure.DependencyInjection;

/// <summary>Points WFED build output at LOCALTEST/…/TRANSMITDATA/build when local dev flags are enabled.</summary>
internal sealed class WfedDepositFileStorageDevelopmentConfigure : IConfigureOptions<WfedDepositFileStorageOptions>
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

    public void Configure(WfedDepositFileStorageOptions opts)
    {
        if (!DevelopmentTestingServiceCollectionExtensions.UseDevelopmentLocalStore(_env, _dev))
            return;
        opts.BuildOutputRoot = _paths.BuildOutputDirectory; // LOCALTEST/…/TRANSMITDATA/build
    }
}
