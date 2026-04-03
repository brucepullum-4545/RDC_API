using System.Globalization;
using System.Linq;
using System.Text;
using Ardalis.Result;
using RDC_API.Application.Wfed.Validation;

namespace RDC_API.Infrastructure.Wfed;

/// <summary>
/// Scans a WFED proprietary deposit file as raw bytes (concatenated records; not newline-delimited).
/// Type 52 length uses the 7-digit image size field at bytes 111–117 (1-based positions 111–117) after the
/// <c>52</c> header, matching <see cref="TestTransmission.WfedMinimalIclFileBuilder"/> — confirm against the WFED PDF if your builder differs.
/// </summary>
public static class WfedProprietaryDepositFileScanner
{
    private const int Fixed80 = 80;

    /// <summary>Bytes before the variable TIFF payload in a type 52 record (includes the 7-digit length field).</summary>
    public const int Type52FixedHeaderLengthBytes = 117;

    /// <summary>Zero-based index of the 7-digit ASCII image length within a type 52 record.</summary>
    public const int Type52ImageLengthFieldOffset = 110;

    private static readonly Encoding Ascii = Encoding.ASCII;

    /// <summary>Validates an entire file buffer.</summary>
    public static Result Validate(ReadOnlySpan<byte> data, string fileLabel = "deposit")
    {
        if (data.Length == 0)
            return Result.Invalid(Ve("Empty", $"{fileLabel}: file is empty."));

        var errors = new List<ValidationError>();
        var offset = 0;
        var recordIndex = 0;

        while (offset < data.Length)
        {
            var remaining = data.Length - offset;
            if (remaining < 2)
            {
                errors.Add(Ve("Truncated", $"{fileLabel}: truncated record type at byte {offset}."));
                break;
            }

            var rt = Ascii.GetString(data.Slice(offset, 2));
            switch (rt)
            {
                case "01":
                    Merge(errors, ValidateFixed80(data, ref offset, fileLabel, recordIndex, line => WfedX937FixedRecordValidator.ValidateFileHeader(line)));
                    break;
                case "10":
                    Merge(errors, ValidateFixed80(data, ref offset, fileLabel, recordIndex, WfedX937FixedRecordValidator.ValidateCashLetterHeader));
                    break;
                case "20":
                    Merge(errors, ValidateFixed80(data, ref offset, fileLabel, recordIndex, WfedX937FixedRecordValidator.ValidateBundleHeader));
                    break;
                case "25":
                    Merge(errors, ValidateFixed80(data, ref offset, fileLabel, recordIndex, line => WfedX937FixedRecordValidator.ValidateCheckDetail(line)));
                    break;
                case "50":
                    Merge(errors, ValidateFixed80(data, ref offset, fileLabel, recordIndex, line => WfedX937FixedRecordValidator.ValidateImageViewDetail(line)));
                    break;
                case "52":
                    Merge(errors, ValidateType52(data, ref offset, fileLabel, recordIndex));
                    break;
                case "61":
                    Merge(errors, ValidateFixed80(data, ref offset, fileLabel, recordIndex, line => WfedX937FixedRecordValidator.ValidateCreditRecord(line)));
                    break;
                case "68":
                    Merge(errors, ValidateFixed80(data, ref offset, fileLabel, recordIndex, WfedX937FixedRecordValidator.ValidateUserRecord));
                    break;
                case "70":
                    Merge(errors, ValidateFixed80(data, ref offset, fileLabel, recordIndex, WfedX937FixedRecordValidator.ValidateBundleControl));
                    break;
                case "90":
                    Merge(errors, ValidateFixed80(data, ref offset, fileLabel, recordIndex, WfedX937FixedRecordValidator.ValidateCashLetterControl));
                    break;
                case "99":
                    Merge(errors, ValidateFixed80(data, ref offset, fileLabel, recordIndex, WfedX937FixedRecordValidator.ValidateFileControl));
                    break;
                default:
                    errors.Add(Ve(
                        "RecordType",
                        $"{fileLabel}: unsupported record type '{rt}' at byte {offset} (record #{recordIndex})."));
                    return Result.Invalid(errors);
            }

            recordIndex++;
            if (errors.Count > 200)
            {
                errors.Add(Ve("Limit", $"{fileLabel}: validation stopped after 200 issues."));
                break;
            }
        }

        return errors.Count > 0 ? Result.Invalid(errors) : Result.Success();
    }

    private static void Merge(List<ValidationError> errors, Result r)
    {
        if (r.IsSuccess)
            return;
        if (r.ValidationErrors is not null)
            errors.AddRange(r.ValidationErrors);
        else if (r.Errors is not null)
        {
            foreach (var e in r.Errors)
                errors.Add(new ValidationError(e, e, e, ValidationSeverity.Error));
        }
    }

    private static Result ValidateFixed80(
        ReadOnlySpan<byte> data,
        ref int offset,
        string fileLabel,
        int recordIndex,
        Func<string, Result> validateLine)
    {
        var recordStart = offset;
        if (offset + Fixed80 > data.Length)
        {
            offset = data.Length;
            return Result.Invalid(Ve(
                "Length",
                $"{fileLabel}: expected 80-byte record at byte {recordStart} (record #{recordIndex}); file truncated."));
        }

        var line = Ascii.GetString(data.Slice(offset, Fixed80));
        offset += Fixed80;
        var r = validateLine(line);
        if (r.IsSuccess)
            return Result.Success();

        return PrefixErrors(r, $"{fileLabel} record #{recordIndex} ({line[..2]}): ");
    }

    private static Result ValidateType52(ReadOnlySpan<byte> data, ref int offset, string fileLabel, int recordIndex)
    {
        var recordStart = offset;
        if (offset + Type52FixedHeaderLengthBytes > data.Length)
        {
            offset = data.Length;
            return Result.Invalid(Ve(
                "52",
                $"{fileLabel}: type 52 header truncated at byte {recordStart} (record #{recordIndex})."));
        }

        var lenSpan = data.Slice(offset + Type52ImageLengthFieldOffset, 7);
        var lenStr = Ascii.GetString(lenSpan);
        if (lenStr.Length != 7 || !lenStr.All(char.IsDigit))
        {
            offset = data.Length;
            return Result.Invalid(Ve(
                "52",
                $"{fileLabel}: type 52 image length (7 digits at offset {offset + Type52ImageLengthFieldOffset}) is invalid."));
        }

        var imageLen = int.Parse(lenStr, CultureInfo.InvariantCulture);
        if (imageLen < 0)
        {
            offset = data.Length;
            return Result.Invalid(Ve("52", $"{fileLabel}: type 52 image length must be non-negative."));
        }

        var total = Type52FixedHeaderLengthBytes + imageLen;
        if (offset + total > data.Length)
        {
            offset = data.Length;
            return Result.Invalid(Ve(
                "52",
                $"{fileLabel}: type 52 record extends past EOF (need {total} bytes from offset {recordStart})."));
        }

        var record = data.Slice(offset, total);
        offset += total;
        var r = WfedX937FixedRecordValidator.ValidateImageViewData52(record);
        return r.IsSuccess ? r : PrefixErrors(r, $"{fileLabel} record #{recordIndex} (52): ");
    }

    private static Result PrefixErrors(Result r, string prefix)
    {
        if (r.ValidationErrors is null || !r.ValidationErrors.Any())
            return r;

        var prefixed = r.ValidationErrors.Select(e =>
            new ValidationError(
                e.Identifier,
                e.ErrorCode,
                prefix + e.ErrorMessage,
                e.Severity)).ToList();
        return Result.Invalid(prefixed);
    }

    private static ValidationError Ve(string id, string message) =>
        new(id, id, message, ValidationSeverity.Error);
}
