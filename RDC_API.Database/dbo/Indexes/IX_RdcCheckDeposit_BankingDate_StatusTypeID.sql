-- Supports nightly cutoff: queued items for a banking date.
CREATE NONCLUSTERED INDEX [IX_RdcCheckDeposit_BankingDate_StatusTypeID]
ON [dbo].[RdcCheckDeposit] ([BankingDate] ASC, [StatusTypeID] ASC)
INCLUDE ([RdcCheckDepositID]);
