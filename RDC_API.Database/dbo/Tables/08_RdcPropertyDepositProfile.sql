-- Per-location configuration for building WFED deposit files (type 61 credit, cash letters, ISN scope) and nightly processing.
-- Aligns with WFED Reference Guide: credit account, routing, bundle method (large vs small), test vs production, ECE/vendor implementation fields.
CREATE TABLE [dbo].[RdcPropertyDepositProfile]
(
    [RdcPropertyDepositProfileID] BIGINT IDENTITY(1, 1) NOT NULL,
    [RecordCreatedUtc] DATETIME2 NOT NULL CONSTRAINT [DF_RdcPropertyDepositProfile_RecordCreatedUtc] DEFAULT (SYSUTCDATETIME()),
    [RecordUpdatedUtc] DATETIME2 NOT NULL CONSTRAINT [DF_RdcPropertyDepositProfile_RecordUpdatedUtc] DEFAULT (SYSUTCDATETIME()),
    [SiteID] INT NOT NULL,
    [PropertyLocationKey] NVARCHAR(64) NOT NULL,
    [DisplayName] NVARCHAR(256) NULL,
    [IsActive] BIT NOT NULL CONSTRAINT [DF_RdcPropertyDepositProfile_IsActive] DEFAULT ((1)),
    [WellsFargoDdaAccountNumber] VARCHAR(17) NOT NULL,
    [WellsFargoDdaRoutingNumber] VARCHAR(9) NOT NULL,
    [WfedVendorId] NVARCHAR(16) NULL,
    [WfedClientEceNumber] NVARCHAR(32) NULL,
    [CashLetterIdPattern] NVARCHAR(32) NULL,
    [DepositBundleMethod] TINYINT NOT NULL CONSTRAINT [DF_RdcPropertyDepositProfile_DepositBundleMethod] DEFAULT ((1)),
    [UseTestFileIndicator] BIT NOT NULL CONSTRAINT [DF_RdcPropertyDepositProfile_UseTestFileIndicator] DEFAULT ((0)),
    [ImmediateDestinationRoutingNumber] VARCHAR(9) NULL,
    [ImmediateOriginRoutingNumber] VARCHAR(9) NULL,
    [ImmediateOriginName] VARCHAR(23) NULL,
    [CompanyDiscretionaryData] VARCHAR(20) NULL,
    [RowVersion] ROWVERSION NOT NULL,
    CONSTRAINT [PK_RdcPropertyDepositProfile] PRIMARY KEY CLUSTERED ([RdcPropertyDepositProfileID] ASC),
    CONSTRAINT [UQ_RdcPropertyDepositProfile_SiteID] UNIQUE ([SiteID]),
    CONSTRAINT [UQ_RdcPropertyDepositProfile_PropertyLocationKey] UNIQUE ([PropertyLocationKey]),
    CONSTRAINT [CK_RdcPropertyDepositProfile_DepositBundleMethod] CHECK ([DepositBundleMethod] IN (1, 2))
);
