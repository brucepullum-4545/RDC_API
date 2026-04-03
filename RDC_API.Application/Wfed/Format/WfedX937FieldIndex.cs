namespace RDC_API.Application.Wfed.Format;

/// <summary>
/// 0-based start indices for WFED proprietary fixed records (80 characters), aligned to the WFED Reference Guide
/// (Wells Fargo Electronic Deposit — positions are 1-based in the bank document; these are 0-based).
/// </summary>
public static class WfedX937FieldIndex
{
    public static class FileHeader01
    {
        public const int RecordType = 0;
        public const int StandardLevel = 2;
        public const int TestFileIndicator = 4;
        public const int ImmediateDestination = 5;
        public const int ImmediateOrigin = 14;
        public const int FileCreationDate = 23;
        public const int FileCreationTime = 31;
        public const int ResendIndicator = 35;
        public const int ImmediateDestinationName = 36;
        public const int CountryCode = 73;
    }

    public static class Credit61
    {
        public const int RecordType = 0;
        public const int AmountOfCredit = 2;
        public const int CreditAccountNumber = 14;
        public const int ProcessControl = 31;
        public const int RoutingNumber = 37;
        public const int ItemSequenceNumber = 61;
        public const int SourceOfWorkCode = 78;
    }

    public static class CheckDetail25
    {
        public const int RecordType = 0;
        public const int AuxiliaryOnUs = 2;
        public const int ExternalProcessingCode = 17;
        public const int PayorBankRoutingNumber = 18;
        public const int PayorBankCheckDigit = 26;
        public const int OnUs = 27;
        /// <summary>Positions 48–57 (1-based), 10-digit cents.</summary>
        public const int ItemAmount = 47;
        public const int ItemSequenceNumber = 57;
        public const int DocumentationTypeIndicator = 72;
    }

    public static class ImageViewDetail50
    {
        public const int RecordType = 0;
        public const int ImageViewFormatIndicator = 20;
        public const int ImageViewCompressionAlgorithm = 22;
        public const int ViewSideIndicator = 31;
    }
}
