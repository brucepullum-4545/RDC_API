namespace RDC_API.Application.Wfed.Format;

/// <summary>
/// Constants from the Wells Fargo Electronic Deposit (WFED) reference guide (Wells Fargo proprietary format).
/// </summary>
public static class WfedWellKnownValues
{
    /// <summary>Immediate destination routing (type 01, 10, 20).</summary>
    public const string WellsFargoImmediateDestinationRouting = "121000248";

    /// <summary>Type 61 credit record: Wells Fargo routing (domestic depositors).</summary>
    public const string WellsFargoCreditRoutingDomestic = "500000377";

    /// <summary>Type 61 positions 32–37: two spaces + <c>6586</c>.</summary>
    public const string CreditProcessControl = "  6586";

    /// <summary>File header immediate destination name: positions 37–54 (18 chars).</summary>
    public const string ImmediateDestinationName = "Wells Fargo Bank  ";

    /// <summary>Standard level for WFED proprietary files.</summary>
    public const string StandardLevel03 = "03";
}
