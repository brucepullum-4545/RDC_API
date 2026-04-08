-- Supports nightly cutoff: queued items for a banking date.
CREATE NONCLUSTERED INDEX [IX_RdcCheckDeposit_BankingDate_StatusTypeID]
ON [rdc].[CheckDeposit] ([BankingDate] ASC, [StatusTypeID] ASC)
INCLUDE ([RdcCheckDepositID]);
