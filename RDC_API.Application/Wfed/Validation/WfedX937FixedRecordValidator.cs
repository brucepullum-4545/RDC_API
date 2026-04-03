using Ardalis.Result;
using RDC_API.Application.Wfed.Format;

namespace RDC_API.Application.Wfed.Validation;

/// <summary>
/// Validates individual 80-character fixed records for Wells Fargo Electronic Deposit (WFED) proprietary format
/// (X9.37-style layouts per WFED Reference Guide). Positions are 1-based in the bank document; this code uses 0-based indices.
/// </summary>
public static class WfedX937FixedRecordValidator
{
    private const int FixedRecordLength = 80;

    /// <summary>Validates a type 01 file header record (WFED proprietary).</summary>
    public static Result ValidateFileHeader(string line, bool strictWfedProprietary = true)
    {
        var e = Require80(line);
        if (e is not null)
            return e;

        var errs = new List<ValidationError>();
        if (!line.StartsWith("01", StringComparison.Ordinal))
            errs.Add(Ve("01", "Record must begin with 01."));

        var std = Slice(line, 2, 2);
        if (strictWfedProprietary)
        {
            if (std != WfedWellKnownValues.StandardLevel03)
                errs.Add(Ve("StandardLevel", "WFED: standard level must be 03."));
        }
        else if (std is not ("03" or "30" or "35"))
        {
            errs.Add(Ve("StandardLevel", "Standard level must be 03, 30, or 35."));
        }

        var test = line[4];
        if (test is not ('P' or 'T'))
            errs.Add(Ve("TestFileIndicator", "Test file indicator must be P or T."));

        if (!IsNineDigits(Slice(line, 5, 9)))
            errs.Add(Ve("ImmediateDestination", "Immediate destination must be 9 digits."));
        if (!IsNineDigits(Slice(line, 14, 9)))
            errs.Add(Ve("ImmediateOrigin", "Immediate origin must be 9 digits."));

        if (!IsEightDigitDate(Slice(line, 23, 8)))
            errs.Add(Ve("FileCreationDate", "File creation date must be YYYYMMDD numeric."));
        if (!IsFourDigitTime(Slice(line, 31, 4)))
            errs.Add(Ve("FileCreationTime", "File creation time must be HHMM numeric."));

        var resend = line[35];
        if (strictWfedProprietary)
        {
            if (resend != 'N')
                errs.Add(Ve("ResendIndicator", "WFED: resend indicator must be N."));
        }
        else if (resend is not ('N' or 'Y'))
        {
            errs.Add(Ve("ResendIndicator", "Resend indicator must be N or Y."));
        }

        if (strictWfedProprietary)
        {
            if (Slice(line, 5, 9) != WfedWellKnownValues.WellsFargoImmediateDestinationRouting)
                errs.Add(Ve("ImmediateDestination", "WFED: immediate destination routing must be 121000248."));

            if (Slice(line, 36, 18) != WfedWellKnownValues.ImmediateDestinationName)
                errs.Add(Ve("ImmediateDestinationName", "WFED: immediate destination name must be \"Wells Fargo Bank\" plus two spaces (18 characters)."));

            if (Slice(line, 73, 2) != "US")
                errs.Add(Ve("CountryCode", "WFED: country code must be US."));
        }

        return errs.Count > 0 ? Result.Invalid(errs) : Result.Success();
    }

    /// <summary>Validates a type 10 cash letter header record (WFED proprietary).</summary>
    public static Result ValidateCashLetterHeader(string line)
    {
        var e = Require80(line);
        if (e is not null)
            return e;

        var errs = new List<ValidationError>();
        if (!line.StartsWith("10", StringComparison.Ordinal))
            errs.Add(Ve("10", "Record must begin with 10."));

        if (Slice(line, 2, 2) != "01")
            errs.Add(Ve("CollectionType", "WFED: collection type must be 01."));

        if (!IsNineDigits(Slice(line, 4, 9)))
            errs.Add(Ve("DestinationRoutingNumber", "Destination routing number must be 9 digits."));
        if (!IsNineDigits(Slice(line, 13, 9)))
            errs.Add(Ve("ECEInstitutionRoutingNumber", "ECE institution routing number must be 9 digits."));

        if (!IsEightDigitDateOrSpaces(Slice(line, 22, 8)))
            errs.Add(Ve("CashLetterBusinessDate", "Cash letter business date must be YYYYMMDD or all spaces."));
        if (!IsEightDigitDate(Slice(line, 30, 8)))
            errs.Add(Ve("CashLetterCreationDate", "Cash letter creation date must be YYYYMMDD."));
        if (!IsFourDigitTime(Slice(line, 38, 4)))
            errs.Add(Ve("CashLetterCreationTime", "Cash letter creation time must be HHMM."));

        if (line[42] != 'I')
            errs.Add(Ve("CashLetterRecordType", "WFED: cash letter record type (position 43) must be I."));
        if (line[43] != 'G')
            errs.Add(Ve("CashLetterDocumentationType", "WFED: cash letter documentation type (position 44) must be G."));

        var fed = line[76];
        if (fed is not ('C' or 'D' or 'E' or 'H' or 'I'))
            errs.Add(Ve("FedWorkType", "WFED: Fed work type (position 77) must be C, D, E, H, or I."));

        if (!IsAllSpaces(Slice(line, 77, 2)))
            errs.Add(Ve("UserField", "WFED: user field (positions 78–79) must be space-filled."));
        if (line[79] != ' ')
            errs.Add(Ve("Reserved", "WFED: reserved (position 80) must be blank."));

        return errs.Count > 0 ? Result.Invalid(errs) : Result.Success();
    }

    /// <summary>Validates a type 20 bundle header record.</summary>
    public static Result ValidateBundleHeader(string line)
    {
        var e = Require80(line);
        if (e is not null)
            return e;

        var errs = new List<ValidationError>();
        if (!line.StartsWith("20", StringComparison.Ordinal))
            errs.Add(Ve("20", "Record must begin with 20."));

        if (Slice(line, 2, 2) != "01")
            errs.Add(Ve("CollectionType", "WFED: collection type must be 01."));

        if (!IsNineDigits(Slice(line, 4, 9)))
            errs.Add(Ve("DestinationRoutingNumber", "Destination routing number must be 9 digits."));
        if (!IsNineDigits(Slice(line, 13, 9)))
            errs.Add(Ve("ECEInstitutionRoutingNumber", "ECE institution routing number must be 9 digits."));

        if (!IsEightDigitDateOrSpaces(Slice(line, 22, 8)))
            errs.Add(Ve("BundleBusinessDate", "Bundle business date must be YYYYMMDD or all spaces."));
        if (!IsEightDigitDate(Slice(line, 30, 8)))
            errs.Add(Ve("BundleCreationDate", "Bundle creation date must be YYYYMMDD."));

        return errs.Count > 0 ? Result.Invalid(errs) : Result.Success();
    }

    /// <summary>Validates a type 25 check detail record (includes WFED EPC rule).</summary>
    public static Result ValidateCheckDetail(string line, decimal maxItemAmount = 99_999_999.99m)
    {
        var e = Require80(line);
        if (e is not null)
            return e;

        var errs = new List<ValidationError>();
        if (!line.StartsWith("25", StringComparison.Ordinal))
            errs.Add(Ve("25", "Record must begin with 25."));

        var epc = line[17];
        if (!WfedMicrFieldRules.IsAllowedWfedExternalProcessingCode(epc))
            errs.Add(Ve("ExternalProcessingCode", "WFED: EPC (position 18) must be space or 4."));

        if (!IsEightDigits(Slice(line, 18, 8)))
            errs.Add(Ve("PayorBankRoutingNumber", "Payor bank routing (8 digits) must be numeric."));

        if (!char.IsDigit(line[26]))
            errs.Add(Ve("PayorBankCheckDigit", "Payor bank check digit must be numeric."));

        // Positions 48–57 (1-based): 10-digit amount — indices 47–56
        var amountField = Slice(line, 47, 10);
        if (!IsAllNumeric(amountField))
            errs.Add(Ve("ItemAmount", "Item amount must be numeric (10 digits, implied decimal)."));
        else if (long.TryParse(amountField, out var cents))
        {
            var amount = cents / 100m;
            if (amount > maxItemAmount)
                errs.Add(Ve("ItemAmount", $"Item amount exceeds maximum ({maxItemAmount})."));
        }

        if (line[72] != 'G')
            errs.Add(Ve("DocumentationType", "WFED: documentation type (position 73) must be G."));

        var archive = line[79];
        if (archive is not ('A' or 'B' or 'C' or 'D' or 'E' or 'F' or 'G' or 'H' or 'I'))
            errs.Add(Ve("ArchiveType", "Archive type indicator (position 80) must be A–I; WFED recommends B."));

        return errs.Count > 0 ? Result.Invalid(errs) : Result.Success();
    }

    /// <summary>Validates a type 50 image view detail record (WFED).</summary>
    public static Result ValidateImageViewDetail(string line, bool requireWfedTiffGroup4 = true)
    {
        var e = Require80(line);
        if (e is not null)
            return e;

        var errs = new List<ValidationError>();
        if (!line.StartsWith("50", StringComparison.Ordinal))
            errs.Add(Ve("50", "Record must begin with 50."));

        if (line[2] != '1')
            errs.Add(Ve("ImageIndicator", "WFED: image indicator (position 3) must be 1."));

        if (!IsNineDigits(Slice(line, 3, 9)))
            errs.Add(Ve("ImageCreatorRoutingNumber", "Image creator routing number must be 9 digits."));
        if (!IsEightDigitDate(Slice(line, 12, 8)))
            errs.Add(Ve("ImageCreatorDate", "Image creator date must be YYYYMMDD."));

        if (requireWfedTiffGroup4)
        {
            var format = Slice(line, 20, 2);
            var compression = Slice(line, 22, 2);
            if (format != "00" || compression != "00")
                errs.Add(Ve("ImageViewFormat", "WFED TIFF Group 4: format 00 and compression 00 expected."));
        }

        if (!IsAllNumeric(Slice(line, 24, 7)))
            errs.Add(Ve("ImageViewDataSize", "Image view data size (positions 25–31) must be 7 digits."));

        var side = line[31];
        if (side is not ('0' or '1'))
            errs.Add(Ve("ViewSideIndicator", "View side must be 0 (front) or 1 (rear)."));

        if (Slice(line, 32, 2) != "00")
            errs.Add(Ve("ViewDescriptor", "WFED: view descriptor (positions 33–34) must be 00."));

        if (line[34] != '0')
            errs.Add(Ve("DigitalSignatureIndicator", "WFED: digital signature indicator (position 35) must be 0."));

        // Positions 36–56 (1-based): signature method, security key, protected data fields — space-filled for typical WFED files.
        if (!IsAllSpaces(Slice(line, 35, 21)))
            errs.Add(Ve("ImageViewDetail", "WFED: positions 36–56 must be space-filled."));

        if (line[56] is not ('0' or '1'))
            errs.Add(Ve("ImageReCreateIndicator", "Image re-create indicator (position 57) must be 0 or 1."));

        // Positions 66–80: reserved (15 spaces). Positions 58–65 are optional user field.
        if (!IsAllSpaces(Slice(line, 65, 15)))
            errs.Add(Ve("Reserved", "WFED: reserved (positions 66–80) must be space-filled."));

        return errs.Count > 0 ? Result.Invalid(errs) : Result.Success();
    }

    /// <summary>Validates a type 61 credit record (WFED proprietary — not ANSI X9.37 DSTU).</summary>
    public static Result ValidateCreditRecord(string line, bool requireDomesticCreditRouting = true)
    {
        var e = Require80(line);
        if (e is not null)
            return e;

        var errs = new List<ValidationError>();
        if (!line.StartsWith("61", StringComparison.Ordinal))
            errs.Add(Ve("61", "Record must begin with 61."));

        // Positions 3–14: 12-digit amount (cents)
        var amountField = Slice(line, 2, 12);
        if (!IsAllNumeric(amountField))
            errs.Add(Ve("AmountOfCredit", "Credit amount must be 12 numeric digits (positions 3–14)."));
        else if (long.TryParse(amountField, out var cents) && cents > 9_999_999_999L)
            errs.Add(Ve("AmountOfCredit", "WFED: credit amount cannot exceed $99,999,999.99."));

        // Positions 15–31: credit account (NBS — digits, right-justified, space-filled)
        if (!IsCreditAccountFieldValid(Slice(line, 14, 17)))
            errs.Add(Ve("CreditAccountNumber", "Credit account (positions 15–31) must be digits with space fill."));

        if (Slice(line, 31, 6) != WfedWellKnownValues.CreditProcessControl)
            errs.Add(Ve("ProcessControl", "WFED: process control (positions 32–37) must be two spaces followed by 6586."));

        var routing = Slice(line, 37, 9);
        if (requireDomesticCreditRouting && routing != WfedWellKnownValues.WellsFargoCreditRoutingDomestic)
            errs.Add(Ve("RoutingNumber", "WFED (domestic): routing (positions 38–46) must be 500000377."));

        // Positions 47–61: serial — may be blank
        if (line[76] != ' ')
            errs.Add(Ve("ExternalProcessingCode", "WFED: external processing code (position 77) must be blank."));
        if (line[77] != ' ')
            errs.Add(Ve("TypeOfAccountCode", "WFED: type of account code (position 78) must be blank."));

        if (line[78] != '3')
            errs.Add(Ve("SourceOfWorkCode", "WFED: source of work code (position 79) must be 3."));

        if (line[79] != ' ')
            errs.Add(Ve("Reserved", "WFED: reserved (position 80) must be blank."));

        return errs.Count > 0 ? Result.Invalid(errs) : Result.Success();
    }

    /// <summary>Validates a type 70 bundle control record (WFED).</summary>
    public static Result ValidateBundleControl(string line)
    {
        var e = Require80(line);
        if (e is not null)
            return e;

        var errs = new List<ValidationError>();
        if (!line.StartsWith("70", StringComparison.Ordinal))
            errs.Add(Ve("70", "Record must begin with 70."));

        if (!IsAllNumeric(Slice(line, 2, 4)))
            errs.Add(Ve("ItemsWithinBundleCount", "Items within bundle count (positions 3–6) must be 4 digits."));
        if (!IsAllNumeric(Slice(line, 6, 12)))
            errs.Add(Ve("BundleTotalAmount", "Bundle total amount (positions 7–18) must be 12 digits."));

        var micrValid = Slice(line, 18, 12);
        if (!IsAllSpaces(micrValid))
            errs.Add(Ve("MICRValidTotalAmount", "WFED: MICR valid total amount (positions 19–30) must be space-filled."));

        if (!IsAllNumeric(Slice(line, 30, 5)))
            errs.Add(Ve("ImagesWithinBundleCount", "Images within bundle count (positions 31–35) must be 5 digits."));

        if (!IsAllSpaces(Slice(line, 35, 45)))
            errs.Add(Ve("UserAndReserved", "WFED: user field and reserved (positions 36–80) must be space-filled."));

        return errs.Count > 0 ? Result.Invalid(errs) : Result.Success();
    }

    /// <summary>Validates a type 90 cash letter control record (WFED).</summary>
    public static Result ValidateCashLetterControl(string line)
    {
        var e = Require80(line);
        if (e is not null)
            return e;

        var errs = new List<ValidationError>();
        if (!line.StartsWith("90", StringComparison.Ordinal))
            errs.Add(Ve("90", "Record must begin with 90."));

        if (!IsAllNumeric(Slice(line, 2, 6)))
            errs.Add(Ve("BundleCount", "Bundle count (positions 3–8) must be 6 digits."));
        if (!IsAllNumeric(Slice(line, 8, 8)))
            errs.Add(Ve("ItemsWithinCashLetterCount", "Items within cash letter count (positions 9–16) must be 8 digits."));
        if (!IsAllNumeric(Slice(line, 16, 14)))
            errs.Add(Ve("CashLetterTotalAmount", "Cash letter total amount (positions 17–30) must be 14 digits."));
        if (!IsAllNumeric(Slice(line, 30, 9)))
            errs.Add(Ve("ImagesWithinCashLetterCount", "Images within cash letter count (positions 31–39) must be 9 digits."));

        if (!IsAllSpaces(Slice(line, 57, 8)))
            errs.Add(Ve("SettlementDate", "WFED: settlement date (positions 58–65) must be space-filled."));
        if (!IsAllSpaces(Slice(line, 65, 15)))
            errs.Add(Ve("Reserved", "WFED: reserved (positions 66–80) must be space-filled."));

        return errs.Count > 0 ? Result.Invalid(errs) : Result.Success();
    }

    /// <summary>Validates a type 99 file control record (WFED).</summary>
    public static Result ValidateFileControl(string line)
    {
        var e = Require80(line);
        if (e is not null)
            return e;

        var errs = new List<ValidationError>();
        if (!line.StartsWith("99", StringComparison.Ordinal))
            errs.Add(Ve("99", "Record must begin with 99."));

        if (!IsAllNumeric(Slice(line, 2, 6)))
            errs.Add(Ve("CashLetterCount", "Cash letter count (positions 3–8) must be 6 digits."));
        if (!IsAllNumeric(Slice(line, 8, 8)))
            errs.Add(Ve("TotalRecordCount", "Total record count (positions 9–16) must be 8 digits."));
        if (!IsAllNumeric(Slice(line, 16, 8)))
            errs.Add(Ve("TotalItemCount", "Total item count (positions 17–24) must be 8 digits."));
        if (!IsAllNumeric(Slice(line, 24, 16)))
            errs.Add(Ve("FileTotalAmount", "File total amount (positions 25–40) must be 16 digits."));

        if (!IsAllSpaces(Slice(line, 64, 16)))
            errs.Add(Ve("Reserved", "WFED: reserved (positions 65–80) must be space-filled."));

        return errs.Count > 0 ? Result.Invalid(errs) : Result.Success();
    }

    /// <summary>Validates a type 68 user record (80 bytes — discretionary fields per WFED).</summary>
    public static Result ValidateUserRecord(string line)
    {
        var e = Require80(line);
        if (e is not null)
            return e;

        if (!line.StartsWith("68", StringComparison.Ordinal))
            return Result.Invalid(Ve("68", "Record must begin with 68."));

        return Result.Success();
    }

    /// <summary>
    /// WFED proprietary: no X9.37 Annex F four-byte prefix; binary image follows fixed header (min length ~105 bytes).
    /// </summary>
    public static Result ValidateImageViewData52(ReadOnlySpan<byte> record, int minTotalLength = 117)
    {
        if (record.Length < minTotalLength)
        {
            return Result.Invalid(Ve(
                "52",
                $"Image view data record must be at least {minTotalLength} bytes (WFED — confirm minimum against PDF)."));
        }

        if (record[0] != (byte)'5' || record[1] != (byte)'2')
            return Result.Invalid(Ve("52", "Image view data must begin with ASCII '52'."));

        return Result.Success();
    }

    private static bool IsCreditAccountFieldValid(string field17)
    {
        if (field17.Length != 17)
            return false;

        var sawDigit = false;
        foreach (var c in field17)
        {
            if (c == ' ')
                continue;
            if (char.IsDigit(c))
                sawDigit = true;
            else
                return false;
        }

        return sawDigit;
    }

    private static Result? Require80(string? line)
    {
        if (line is null || line.Length != FixedRecordLength)
        {
            return Result.Invalid(Ve(
                "Length",
                $"Fixed record must be exactly {FixedRecordLength} characters (got {line?.Length ?? 0})."));
        }

        return null;
    }

    private static string Slice(string line, int start, int length) =>
        line.Substring(start, length);

    private static bool IsNineDigits(string s) => s.Length == 9 && IsAllNumeric(s);

    private static bool IsEightDigits(string s) => s.Length == 8 && IsAllNumeric(s);

    private static bool IsAllNumeric(string s)
    {
        foreach (var c in s)
        {
            if (!char.IsDigit(c))
                return false;
        }

        return true;
    }

    private static bool IsAllSpaces(string s)
    {
        foreach (var c in s)
        {
            if (c != ' ')
                return false;
        }

        return true;
    }

    private static bool IsEightDigitDate(string s)
    {
        if (!IsEightDigits(s))
            return false;
        return int.TryParse(s[..4], out var y) && y >= 1993 && y <= 9999;
    }

    private static bool IsEightDigitDateOrSpaces(string s)
    {
        if (s.Length != 8)
            return false;
        if (IsAllSpaces(s))
            return true;
        return IsEightDigitDate(s);
    }

    private static bool IsFourDigitTime(string s) =>
        s.Length == 4 && IsAllNumeric(s);

    private static ValidationError Ve(string id, string message) =>
        new(id, id, message, ValidationSeverity.Error);
}
