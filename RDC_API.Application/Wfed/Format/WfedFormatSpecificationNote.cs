namespace RDC_API.Application.Wfed.Format;

/// <summary>
/// <para>
/// Record layouts in this folder follow <strong>DSTU X9.37-2003</strong> Image Cash Letter fixed 80-byte text records
/// (except type 52 image data, which is variable and may contain binary).
/// </para>
/// <para>
/// <strong>Wells Fargo WFED</strong> uses a proprietary variant: confirm every field position, allowed character set,
/// and bank-specific rules against <c>Public Storage/WFED Reference Guide and File Spec Document.pdf</c> when that
/// document is available in the workspace. If the PDF disagrees with generic X9.37 layouts, <strong>the PDF wins</strong>.
/// </para>
/// </summary>
internal static class WfedFormatSpecificationNote
{
}
