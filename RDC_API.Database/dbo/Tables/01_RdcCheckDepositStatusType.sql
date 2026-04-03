CREATE TABLE [dbo].[RdcCheckDepositStatusType]
(
    [StatusTypeID] INT NOT NULL,
    [Code] NVARCHAR(32) NOT NULL,
    [DisplayName] NVARCHAR(64) NOT NULL,
    CONSTRAINT [PK_RdcCheckDepositStatusType] PRIMARY KEY CLUSTERED ([StatusTypeID] ASC),
    CONSTRAINT [UX_RdcCheckDepositStatusType_Code] UNIQUE ([Code])
);
