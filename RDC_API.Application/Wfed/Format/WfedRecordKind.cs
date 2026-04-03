namespace RDC_API.Application.Wfed.Format;

/// <summary>X9.37 / WFED record type identifiers (numeric code).</summary>
public enum WfedRecordKind
{
    FileHeader = 1,
    CashLetterHeader = 10,
    BundleHeader = 20,
    CheckDetail = 25,
    ImageViewDetail = 50,
    ImageViewData = 52,
    Credit = 61,
    UserRecord = 68,
    BundleControl = 70,
    CashLetterControl = 90,
    FileControl = 99
}
