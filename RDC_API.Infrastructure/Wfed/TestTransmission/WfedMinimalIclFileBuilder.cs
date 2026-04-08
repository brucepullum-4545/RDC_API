using System.Globalization;
using System.Linq;
using System.Text;
using RDC_API.Application.Wfed.Batch;
using RDC_API.Application.Wfed.Format;

namespace RDC_API.Infrastructure.Wfed.TestTransmission;

/// <summary>
/// Builds a minimal single-cash-letter, single-bundle WFED file with one type 61 credit, one type 25 check,
/// and front/rear TIFFs for layout validation, unit tests, and Wells Fargo certification cycles. Uses WFED proprietary field layouts.
/// </summary>
public static class WfedMinimalIclFileBuilder
{
    private static readonly Encoding Ascii = Encoding.ASCII;

    /// <summary>Order: 01, 10, 20, 61, 25, 50, 52, 50, 52, 70, 90, 99 — no newline separators (binary concatenation).</summary>
    public static byte[] Build(ReadOnlySpan<byte> frontTiff, ReadOnlySpan<byte> rearTiff, DateOnly businessDate)
    {
        var yyyymmdd = businessDate.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
        var hhmm = DateTime.UtcNow.ToString("HHmm", CultureInfo.InvariantCulture);

        const string immediateDestination = WfedWellKnownValues.WellsFargoImmediateDestinationRouting;
        const string immediateOrigin = "123456789";
        const string eceRouting = "123456789";
        const string payorRt8 = "12300012";
        const string payorCheckDigit = "3";
        const int itemAmountCents = 4499;
        const string onUs20 = "0472001840          ";
        const string creditAccountDigits = "01234567890123456";

        var ms = new MemoryStream(500_000);

        var fileHeader = BuildFileHeader01(immediateDestination, immediateOrigin, yyyymmdd, hhmm);
        Write80(ms, fileHeader);

        var clHeader = BuildCashLetterHeader10(
            destinationRt: immediateDestination,
            eceRt: eceRouting,
            businessDate: yyyymmdd,
            creationDate: yyyymmdd,
            creationTime: hhmm,
            cashLetterId: "20010001");
        Write80(ms, clHeader);

        var bundleHeader = BuildBundleHeader20(
            destinationRt: immediateDestination,
            eceRt: eceRouting,
            businessDate: yyyymmdd,
            creationDate: yyyymmdd,
            bundleId: "BUNDLE0001",
            bundleSeq: 1);
        Write80(ms, bundleHeader);

        var credit = BuildCredit61(
            creditAccountDigits: creditAccountDigits,
            amountCents: itemAmountCents,
            isn: "000000000000001");
        Write80(ms, credit);

        var check25 = BuildCheckDetail25(
            payorRt8: payorRt8,
            payorCheckDigit: payorCheckDigit,
            onUs20: onUs20,
            amountCents: itemAmountCents,
            isn: "000000000000002",
            auxiliaryOnUs: null);
        Write80(ms, check25);

        var ivdFront = BuildImageViewDetail50(
            eceRouting,
            yyyymmdd,
            viewSide: 0,
            compressedSize: frontTiff.Length);
        Write80(ms, ivdFront);

        ms.Write(BuildImageViewData52(eceRouting, yyyymmdd, isn: "000000000000002", frontTiff));

        var ivdRear = BuildImageViewDetail50(
            eceRouting,
            yyyymmdd,
            viewSide: 1,
            compressedSize: rearTiff.Length);
        Write80(ms, ivdRear);

        ms.Write(BuildImageViewData52(eceRouting, yyyymmdd, isn: "000000000000002", rearTiff));

        const int bundleItemCount = 2;
        const long checkTotalCents = itemAmountCents;
        const int bundleImage52Count = 2;

        var b70 = BuildBundleControl70(
            bundleItemCount,
            checkTotalCents,
            bundleImage52Count);
        Write80(ms, b70);

        var cl90 = BuildCashLetterControl90(
            bundleCount: 1,
            itemCount: bundleItemCount,
            checkTotalCents: checkTotalCents,
            image52Count: bundleImage52Count);
        Write80(ms, cl90);

        const int totalRecords = 12;
        const int totalItems = 2;
        var fc99 = BuildFileControl99(
            cashLetterCount: 1,
            totalRecords: totalRecords,
            totalItems: totalItems,
            fileCheckTotalCents: checkTotalCents);
        Write80(ms, fc99);

        return ms.ToArray();
    }

    /// <summary>
    /// One nightly WFED proprietary file: single cash letter / single bundle containing every queued check.
    /// For each check: type 61 (credit to that row’s <see cref="WfedQueuedDepositDetail.DepositAccountNumber"/> DDA),
    /// then type 25 + front/rear images. Deposits are ordered by <see cref="WfedQueuedDepositDetail.SiteId"/>,
    /// then <see cref="WfedQueuedDepositDetail.RdcCheckDepositId"/> so property groups appear together.
    /// </summary>
    /// <param name="deposits">One entry per queued row; TIFF bytes must already be WFED Appendix B.</param>
    public static byte[] BuildNightlyCombined(
        IReadOnlyList<(WfedQueuedDepositDetail Detail, byte[] FrontTiff, byte[] RearTiff)> deposits,
        DateOnly businessDate)
    {
        if (deposits is null || deposits.Count == 0)
            throw new ArgumentException("At least one deposit is required for a combined nightly file.", nameof(deposits));

        var ordered = deposits
            .OrderBy(x => x.Detail.SiteId)
            .ThenBy(x => x.Detail.RdcCheckDepositId)
            .ToList();

        var yyyymmdd = businessDate.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
        var hhmm = DateTime.UtcNow.ToString("HHmm", CultureInfo.InvariantCulture);

        const string immediateDestination = WfedWellKnownValues.WellsFargoImmediateDestinationRouting;
        const string immediateOrigin = "123456789";
        const string eceRouting = "123456789";

        var ms = new MemoryStream(Math.Max(500_000, ordered.Count * 400_000));

        Write80(ms, BuildFileHeader01(immediateDestination, immediateOrigin, yyyymmdd, hhmm));
        Write80(ms, BuildCashLetterHeader10(
            destinationRt: immediateDestination,
            eceRt: eceRouting,
            businessDate: yyyymmdd,
            creationDate: yyyymmdd,
            creationTime: hhmm,
            cashLetterId: "20010001"));
        Write80(ms, BuildBundleHeader20(
            destinationRt: immediateDestination,
            eceRt: eceRouting,
            businessDate: yyyymmdd,
            creationDate: yyyymmdd,
            bundleId: "BUNDLE0001",
            bundleSeq: 1));

        long checkTotalCents = 0;
        var n = ordered.Count;
        for (var i = 0; i < n; i++)
        {
            var (detail, frontTiff, rearTiff) = ordered[i];
            var dda = DigitsOnly(detail.DepositAccountNumber);
            if (dda.Length is 0 or > 17)
                throw new InvalidOperationException(
                    $"RdcCheckDepositId {detail.RdcCheckDepositId}: DepositAccountNumber must be 1–17 digits for type 61 credit.");

            var amountCents = ToAmountCents(detail.Amount);
            checkTotalCents += amountCents;

            ParsePayorRouting(detail.RoutingNumber, out var payorRt8, out var payorCheckDigit);
            var onUs20 = FormatOnUs20FromMicr(detail.AccountNumber, detail.CheckNumber);
            var isnCredit = PadIsn15(2 * i + 1);
            var isnCheck = PadIsn15(2 * i + 2);

            Write80(ms, BuildCredit61(dda, amountCents, isnCredit));
            Write80(ms, BuildCheckDetail25(
                payorRt8,
                payorCheckDigit.ToString(),
                onUs20,
                amountCents,
                isnCheck,
                auxiliaryOnUs: null));
            Write80(ms, BuildImageViewDetail50(eceRouting, yyyymmdd, viewSide: 0, compressedSize: frontTiff.Length));
            ms.Write(BuildImageViewData52(eceRouting, yyyymmdd, isnCheck, frontTiff));
            Write80(ms, BuildImageViewDetail50(eceRouting, yyyymmdd, viewSide: 1, compressedSize: rearTiff.Length));
            ms.Write(BuildImageViewData52(eceRouting, yyyymmdd, isnCheck, rearTiff));
        }

        var bundleItemCount = 2 * n;
        var bundleImage52Count = 2 * n;
        var totalRecords = 6 + 6 * n;
        var totalItems = 2 * n;

        Write80(ms, BuildBundleControl70(bundleItemCount, checkTotalCents, bundleImage52Count));
        Write80(ms, BuildCashLetterControl90(
            bundleCount: 1,
            itemCount: bundleItemCount,
            checkTotalCents: checkTotalCents,
            image52Count: bundleImage52Count));
        Write80(ms, BuildFileControl99(
            cashLetterCount: 1,
            totalRecords: totalRecords,
            totalItems: totalItems,
            fileCheckTotalCents: checkTotalCents));

        return ms.ToArray();
    }

    private static string PadIsn15(int sequence)
    {
        var s = sequence.ToString(CultureInfo.InvariantCulture);
        if (s.Length > 15)
            throw new InvalidOperationException("ISN sequence overflow for combined file (max 15 digits).");
        return s.PadLeft(15, '0');
    }

    private static int ToAmountCents(decimal amount) =>
        (int)Math.Round(amount * 100m, MidpointRounding.AwayFromZero);

    private static string DigitsOnly(string? value) =>
        string.Concat((value ?? string.Empty).Where(char.IsDigit));

    private static void ParsePayorRouting(string? routingNumber, out string payorRt8, out char payorCheckDigit)
    {
        var d = DigitsOnly(routingNumber);
        if (d.Length < 9)
            d = d.PadLeft(9, '0');
        else if (d.Length > 9)
            d = d[..9];

        payorRt8 = d[..8];
        payorCheckDigit = d[8];
    }

    /// <summary>MICR on-us field (20 chars): digits from account + check, space-padded.</summary>
    private static string FormatOnUs20FromMicr(string? accountNumber, string? checkNumber)
    {
        var a = DigitsOnly(accountNumber);
        var c = DigitsOnly(checkNumber);
        var combined = a + c;
        if (combined.Length > 20)
            combined = combined[..20];
        return combined.PadRight(20);
    }

    /// <summary>
    /// WFED small deposit method: one bundle, two type 61 credits (different DDAs), two checks with images.
    /// Order: 01, 10, 20, 61, 25, 50, 52, 50, 52, 61, 25, 50, 52, 50, 52, 70, 90, 99.
    /// </summary>
    public static byte[] BuildTwoProperties(
        ReadOnlySpan<byte> propertyAFrontTiff,
        ReadOnlySpan<byte> propertyARearTiff,
        ReadOnlySpan<byte> propertyBFrontTiff,
        ReadOnlySpan<byte> propertyBRearTiff,
        DateOnly businessDate)
    {
        var yyyymmdd = businessDate.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
        var hhmm = DateTime.UtcNow.ToString("HHmm", CultureInfo.InvariantCulture);

        const string immediateDestination = WfedWellKnownValues.WellsFargoImmediateDestinationRouting;
        const string immediateOrigin = "123456789";
        const string eceRouting = "123456789";

        const int amountA = 4499;
        const string creditAccountA = "01234567890123456";
        const string payorRt8A = "12300012";
        const string payorCheckDigitA = "3";
        const string onUs20A = "0472001840          ";

        const int amountB = 4300;
        const string creditAccountB = "98765432109876543";
        const string payorRt8B = "00006789";
        const string payorCheckDigitB = "4";
        var onUs20B = " 12345678".PadRight(20);

        var ms = new MemoryStream(800_000);

        Write80(ms, BuildFileHeader01(immediateDestination, immediateOrigin, yyyymmdd, hhmm));
        Write80(ms, BuildCashLetterHeader10(immediateDestination, eceRouting, yyyymmdd, yyyymmdd, hhmm, "20010001"));
        Write80(ms, BuildBundleHeader20(immediateDestination, eceRouting, yyyymmdd, yyyymmdd, "BUNDLE0001", 1));

        Write80(ms, BuildCredit61(creditAccountA, amountA, "000000000000001"));
        Write80(ms, BuildCheckDetail25(payorRt8A, payorCheckDigitA, onUs20A, amountA, "000000000000002", null));
        Write80(ms, BuildImageViewDetail50(eceRouting, yyyymmdd, 0, propertyAFrontTiff.Length));
        ms.Write(BuildImageViewData52(eceRouting, yyyymmdd, "000000000000002", propertyAFrontTiff));
        Write80(ms, BuildImageViewDetail50(eceRouting, yyyymmdd, 1, propertyARearTiff.Length));
        ms.Write(BuildImageViewData52(eceRouting, yyyymmdd, "000000000000002", propertyARearTiff));

        Write80(ms, BuildCredit61(creditAccountB, amountB, "000000000000003"));
        Write80(ms, BuildCheckDetail25(payorRt8B, payorCheckDigitB, onUs20B, amountB, "000000000000004", "0101"));
        Write80(ms, BuildImageViewDetail50(eceRouting, yyyymmdd, 0, propertyBFrontTiff.Length));
        ms.Write(BuildImageViewData52(eceRouting, yyyymmdd, "000000000000004", propertyBFrontTiff));
        Write80(ms, BuildImageViewDetail50(eceRouting, yyyymmdd, 1, propertyBRearTiff.Length));
        ms.Write(BuildImageViewData52(eceRouting, yyyymmdd, "000000000000004", propertyBRearTiff));

        const int bundleItemCount = 4;
        const long checkTotalCents = amountA + amountB;
        const int bundleImage52Count = 4;

        Write80(ms, BuildBundleControl70(bundleItemCount, checkTotalCents, bundleImage52Count));
        Write80(ms, BuildCashLetterControl90(1, bundleItemCount, checkTotalCents, bundleImage52Count));

        const int totalRecords = 18;
        const int totalItems = 4;
        Write80(ms, BuildFileControl99(1, totalRecords, totalItems, checkTotalCents));

        return ms.ToArray();
    }

    private static void Write80(MemoryStream ms, string line)
    {
        if (line.Length != 80)
            throw new InvalidOperationException($"Expected 80-char record, got {line.Length}.");

        ms.Write(Ascii.GetBytes(line));
    }

    private static string BuildFileHeader01(string immediateDestination, string immediateOrigin, string yyyymmdd, string hhmm)
    {
        var sb = new StringBuilder(80);
        sb.Append("01");
        sb.Append(WfedWellKnownValues.StandardLevel03);
        sb.Append('T');
        sb.Append(PadLeft(immediateDestination, 9));
        sb.Append(PadLeft(immediateOrigin, 9));
        sb.Append(yyyymmdd);
        sb.Append(hhmm);
        sb.Append('N');
        sb.Append(WfedWellKnownValues.ImmediateDestinationName);
        sb.Append(PadRight("Public Storage ECE", 18));
        sb.Append('1');
        sb.Append("US");
        sb.Append("    ");
        sb.Append(' ');
        return PadTo80(sb);
    }

    private static string BuildCashLetterHeader10(
        string destinationRt,
        string eceRt,
        string businessDate,
        string creationDate,
        string creationTime,
        string cashLetterId)
    {
        var sb = new StringBuilder(80);
        sb.Append("10");
        sb.Append("01");
        sb.Append(PadLeft(destinationRt, 9));
        sb.Append(PadLeft(eceRt, 9));
        sb.Append(businessDate);
        sb.Append(creationDate);
        sb.Append(creationTime);
        sb.Append('I');
        sb.Append('G');
        sb.Append(PadRight(cashLetterId, 8));
        sb.Append(PadRight("CONTACT", 14));
        sb.Append(PadLeft("5551234567", 10));
        sb.Append('C');
        sb.Append("  ");
        sb.Append(' ');
        return PadTo80(sb);
    }

    private static string BuildBundleHeader20(
        string destinationRt,
        string eceRt,
        string businessDate,
        string creationDate,
        string bundleId,
        int bundleSeq)
    {
        var sb = new StringBuilder(80);
        sb.Append("20");
        sb.Append("01");
        sb.Append(PadLeft(destinationRt, 9));
        sb.Append(PadLeft(eceRt, 9));
        sb.Append(businessDate);
        sb.Append(creationDate);
        sb.Append(PadRight(bundleId, 10));
        sb.Append(PadLeft(bundleSeq.ToString(CultureInfo.InvariantCulture), 4));
        sb.Append("01");
        sb.Append(PadRight(string.Empty, 9));
        sb.Append(PadRight(string.Empty, 5));
        sb.Append(PadRight(string.Empty, 12));
        return PadTo80(sb);
    }

    /// <summary>WFED type 61 — amount 12 digits; credit routing 500000377 (domestic).</summary>
    private static string BuildCredit61(string creditAccountDigits, int amountCents, string isn)
    {
        var sb = new StringBuilder(80);
        sb.Append("61");
        sb.Append(PadLeft(amountCents, 12));
        sb.Append(PadCreditAccount17(creditAccountDigits));
        sb.Append(WfedWellKnownValues.CreditProcessControl);
        sb.Append(WfedWellKnownValues.WellsFargoCreditRoutingDomestic);
        sb.Append(PadRight(string.Empty, 15));
        sb.Append(PadLeft(isn, 15));
        sb.Append(' ');
        sb.Append(' ');
        sb.Append('3');
        sb.Append(' ');
        return PadTo80(sb);
    }

    private static string BuildCheckDetail25(
        string payorRt8,
        string payorCheckDigit,
        string onUs20,
        int amountCents,
        string isn,
        string? auxiliaryOnUs,
        char externalProcessingCode = ' ')
    {
        var sb = new StringBuilder(80);
        sb.Append("25");
        sb.Append(FormatAuxiliaryOnUs15(auxiliaryOnUs));
        sb.Append(externalProcessingCode);
        sb.Append(PadLeft(payorRt8, 8));
        sb.Append(payorCheckDigit[0]);
        sb.Append(PadRight(onUs20, 20));
        sb.Append(PadLeft(amountCents.ToString(CultureInfo.InvariantCulture), 10));
        sb.Append(PadLeft(isn, 15));
        sb.Append('G');
        sb.Append(' ');
        sb.Append(' ');
        sb.Append('U');
        sb.Append("00");
        sb.Append(' ');
        sb.Append('B');
        return PadTo80(sb);
    }

    /// <summary>MICR auxiliary on-us (field 2), up to 15 chars, right-justified with leading spaces.</summary>
    private static string FormatAuxiliaryOnUs15(string? micrAux)
    {
        if (string.IsNullOrWhiteSpace(micrAux))
            return new string(' ', 15);

        var t = micrAux.Trim();
        if (t.Length > 15)
            t = t[^15..];

        return t.PadLeft(15, ' ');
    }

    private static string BuildImageViewDetail50(string eceRouting9, string yyyymmdd, int viewSide, int compressedSize)
    {
        var sb = new StringBuilder(80);
        sb.Append("50");
        sb.Append('1');
        sb.Append(PadLeft(eceRouting9, 9));
        sb.Append(yyyymmdd);
        sb.Append("00");
        sb.Append("00");
        sb.Append(PadLeft(compressedSize.ToString(CultureInfo.InvariantCulture), 7));
        sb.Append(viewSide.ToString(CultureInfo.InvariantCulture)[0]);
        sb.Append("00");
        sb.Append('0');
        sb.Append("  ");
        sb.Append("     ");
        sb.Append("       ");
        sb.Append("       ");
        sb.Append('0');
        sb.Append(PadRight(string.Empty, 8));
        sb.Append(PadRight(string.Empty, 15));
        return PadTo80(sb);
    }

    private static byte[] BuildImageViewData52(string eceRouting9, string yyyymmdd, string isn, ReadOnlySpan<byte> tiffBytes)
    {
        // Fixed preamble through image length field (positions 1–117) + variable TIFF payload.
        var ms = new MemoryStream(117 + tiffBytes.Length);
        ms.Write(Ascii.GetBytes("52"));
        ms.Write(Ascii.GetBytes(PadLeft(eceRouting9, 9)));
        ms.Write(Ascii.GetBytes(yyyymmdd));
        ms.Write(Ascii.GetBytes("01"));
        ms.Write(Ascii.GetBytes(PadLeft(isn, 15)));
        ms.Write(Ascii.GetBytes(PadRight(string.Empty, 16)));
        ms.Write(Ascii.GetBytes(PadRight(string.Empty, 16)));
        ms.Write(Ascii.GetBytes(PadRight(string.Empty, 16)));
        ms.Write(Ascii.GetBytes("0"));
        ms.Write(Ascii.GetBytes(PadRight(string.Empty, 4)));
        ms.Write(Ascii.GetBytes(PadRight(string.Empty, 4)));
        ms.Write(Ascii.GetBytes(PadRight(string.Empty, 4)));
        ms.Write(Ascii.GetBytes(PadRight(string.Empty, 4)));
        ms.Write(Ascii.GetBytes("0000"));
        ms.Write(Ascii.GetBytes("00000"));
        var lenStr = PadLeft(tiffBytes.Length, 7);
        ms.Write(Ascii.GetBytes(lenStr));
        ms.Write(tiffBytes);
        return ms.ToArray();
    }

    private static string BuildBundleControl70(int bundleItems, long checkTotalCents, int image52Count)
    {
        var sb = new StringBuilder(80);
        sb.Append("70");
        sb.Append(PadLeft(bundleItems.ToString(CultureInfo.InvariantCulture), 4));
        sb.Append(PadLeft(checkTotalCents.ToString(CultureInfo.InvariantCulture), 12));
        sb.Append(PadRight(string.Empty, 12));
        sb.Append(PadLeft(image52Count.ToString(CultureInfo.InvariantCulture), 5));
        sb.Append(PadRight(string.Empty, 45));
        return PadTo80(sb);
    }

    private static string BuildCashLetterControl90(
        int bundleCount,
        int itemCount,
        long checkTotalCents,
        int image52Count)
    {
        var sb = new StringBuilder(80);
        sb.Append("90");
        sb.Append(PadLeft(bundleCount.ToString(CultureInfo.InvariantCulture), 6));
        sb.Append(PadLeft(itemCount.ToString(CultureInfo.InvariantCulture), 8));
        sb.Append(PadLeft(checkTotalCents.ToString(CultureInfo.InvariantCulture), 14));
        sb.Append(PadLeft(image52Count.ToString(CultureInfo.InvariantCulture), 9));
        sb.Append(PadRight("PS ECE INSTITUTION", 18));
        sb.Append(PadRight(string.Empty, 8));
        sb.Append(PadRight(string.Empty, 15));
        return PadTo80(sb);
    }

    private static string BuildFileControl99(
        int cashLetterCount,
        int totalRecords,
        int totalItems,
        long fileCheckTotalCents)
    {
        var sb = new StringBuilder(80);
        sb.Append("99");
        sb.Append(PadLeft(cashLetterCount.ToString(CultureInfo.InvariantCulture), 6));
        sb.Append(PadLeft(totalRecords.ToString(CultureInfo.InvariantCulture), 8));
        sb.Append(PadLeft(totalItems.ToString(CultureInfo.InvariantCulture), 8));
        sb.Append(PadLeft(fileCheckTotalCents.ToString(CultureInfo.InvariantCulture), 16));
        sb.Append(PadRight("SUPPORT", 14));
        sb.Append(PadLeft("8005551212", 10));
        sb.Append(PadRight(string.Empty, 16));
        return PadTo80(sb);
    }

    private static string PadCreditAccount17(string digits)
    {
        Span<char> buf = stackalloc char[17];
        buf.Fill(' ');
        var j = 16;
        for (var i = digits.Length - 1; i >= 0 && j >= 0; i--)
        {
            if (!char.IsDigit(digits[i]))
                continue;
            buf[j--] = digits[i];
        }

        return new string(buf);
    }

    private static string PadTo80(StringBuilder sb)
    {
        while (sb.Length < 80)
            sb.Append(' ');

        if (sb.Length > 80)
            return sb.ToString(0, 80);

        return sb.ToString();
    }

    private static string PadLeft(string value, int width)
    {
        value ??= string.Empty;
        if (value.Length >= width)
            return value[..width];

        return value.PadLeft(width, '0');
    }

    private static string PadLeft(int value, int width) =>
        value.ToString(CultureInfo.InvariantCulture).PadLeft(width, '0');

    private static string PadRight(string value, int width)
    {
        value ??= string.Empty;
        if (value.Length >= width)
            return value[..width];

        return value.PadRight(width, ' ');
    }
}
