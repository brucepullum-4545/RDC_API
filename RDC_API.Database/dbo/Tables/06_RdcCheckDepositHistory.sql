CREATE TABLE [dbo].[RdcCheckDepositHistory]
(
    [RdcCheckDepositHistoryID] BIGINT IDENTITY(1, 1) NOT NULL,
    [RecordDateTime] DATETIME2 NOT NULL CONSTRAINT [DF_RdcCheckDepositHistory_RecordDateTime] DEFAULT (SYSUTCDATETIME()),
    [LastUpdate] DATETIME2 NOT NULL CONSTRAINT [DF_RdcCheckDepositHistory_LastUpdate] DEFAULT (SYSUTCDATETIME()),
    [RdcCheckDepositID] BIGINT NOT NULL,
    [EmployeeID] INT NOT NULL,
    [StatusTypeID] INT NOT NULL,
    [FileName] VARCHAR(100) NOT NULL,
    [IPAddress] VARCHAR(50) NOT NULL,
    CONSTRAINT [PK_RdcCheckDepositHistory] PRIMARY KEY CLUSTERED ([RdcCheckDepositHistoryID] ASC),
    CONSTRAINT [FK_RdcCheckDepositHistory_Parent] FOREIGN KEY ([RdcCheckDepositID]) REFERENCES [dbo].[RdcCheckDeposit] ([RdcCheckDepositID]),
    CONSTRAINT [FK_RdcCheckDepositHistory_StatusType] FOREIGN KEY ([StatusTypeID]) REFERENCES [dbo].[RdcCheckDepositStatusType] ([StatusTypeID])
);
