namespace RDC_API.Application.Wfed.Format;

/// <summary>
/// <para>
/// WFED <strong>Wells Fargo proprietary format</strong> allows <strong>multiple deposits / multiple DDAs</strong> in one file:
/// one cash letter can contain many bundles; a bundle can contain <strong>multiple type 61 credits</strong> (small deposit method)
/// or one credit spanning bundles (large deposit method), subject to volume limits.
/// </para>
/// <para>
/// For Public Storage, <strong>one nightly transmission</strong> can aggregate all properties: each property’s Wells Fargo DDA
/// gets its own type <strong>61</strong> credit, followed by that property’s type <strong>25</strong> checks and image records,
/// using the <strong>small deposit method</strong> when several properties share a bundle (≤ 300 type 61 + type 25 records per bundle).
/// </para>
/// <para>
/// Do <strong>not</strong> mix large and small deposit methods in the same file. Totals on types <strong>70</strong>, <strong>90</strong>, and <strong>99</strong>
/// must balance per the WFED guide; credit dollar totals must match the related check detail totals for the cash letter/file.
/// </para>
/// </summary>
public static class WfedMultiPropertyTransmission
{
    /// <summary>SAFE / limits from WFED: max combined type 61 + type 25 per bundle.</summary>
    public const int MaxItemsPerBundle = 300;

    /// <summary>Max type 61 + type 25 per cash letter.</summary>
    public const int MaxItemsPerCashLetter = 9_750;

    /// <summary>Max bundles per cash letter.</summary>
    public const int MaxBundlesPerCashLetter = 299;
}
