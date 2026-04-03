using System.Globalization;
using System.Text;
using RDC_API.Infrastructure.Wfed;

namespace RDC_API.Infrastructure.Development;

/// <summary>Writes a human-readable walk of WFED proprietary record types (80-byte and 52 variable) for local inspection.</summary>
public static class WfedIclExpandedLayoutWriter
{
    private static readonly Encoding Ascii = Encoding.ASCII;

    /// <summary>Writes <paramref name="outputBasePath"/>.txt (one record per block).</summary>
    public static void Write(string outputBasePath, string iclPath)
    {
        var data = File.ReadAllBytes(iclPath);
        var sb = new StringBuilder();
        sb.AppendLine(CultureInfo.InvariantCulture, $"File: {iclPath}");
        sb.AppendLine(CultureInfo.InvariantCulture, $"Total bytes: {data.Length}");
        sb.AppendLine();

        var offset = 0;
        var recordIndex = 0;
        while (offset < data.Length)
        {
            var remaining = data.Length - offset;
            if (remaining < 2)
            {
                sb.AppendLine($"[{recordIndex}] TRUNCATED at byte {offset}");
                break;
            }

            var rt = Ascii.GetString(data.AsSpan(offset, 2));
            switch (rt)
            {
                case "52":
                    if (offset + WfedProprietaryDepositFileScanner.Type52FixedHeaderLengthBytes > data.Length)
                    {
                        sb.AppendLine($"[{recordIndex}] 52 TRUNCATED header at {offset}");
                        offset = data.Length;
                        break;
                    }

                    var lenStr = Ascii.GetString(
                        data.AsSpan(offset + WfedProprietaryDepositFileScanner.Type52ImageLengthFieldOffset, 7));
                    var imageLen = int.Parse(lenStr, CultureInfo.InvariantCulture);
                    var total = WfedProprietaryDepositFileScanner.Type52FixedHeaderLengthBytes + imageLen;
                    sb.AppendLine(
                        CultureInfo.InvariantCulture,
                        $"[{recordIndex}] RecordType 52 at byte {offset}, image payload bytes: {imageLen}, total record: {total}");
                    offset += total;
                    break;

                default:
                    if (remaining < 80)
                    {
                        sb.AppendLine($"[{recordIndex}] {rt} TRUNCATED (need 80 bytes) at {offset}");
                        offset = data.Length;
                        break;
                    }

                    var line = Ascii.GetString(data.AsSpan(offset, 80));
                    var preview = line.Replace('\r', ' ').Replace('\n', ' ');
                    if (preview.Length > 72)
                        preview = preview[..72] + "…";
                    sb.AppendLine(CultureInfo.InvariantCulture, $"[{recordIndex}] {rt} @ {offset}: {preview}");
                    offset += 80;
                    break;
            }

            recordIndex++;
            if (recordIndex > 500)
            {
                sb.AppendLine("… layout truncated after 500 records …");
                break;
            }
        }

        File.WriteAllText(outputBasePath + ".txt", sb.ToString(), Encoding.UTF8);
    }
}
