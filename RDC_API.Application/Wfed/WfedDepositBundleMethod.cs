namespace RDC_API.Application.Wfed;

/// <summary>
/// WFED deposit bundle method: large vs small — must not be mixed in a single file (WFED Reference Guide).
/// </summary>
public enum WfedDepositBundleMethod : byte
{
    Large = 1,
    Small = 2
}
