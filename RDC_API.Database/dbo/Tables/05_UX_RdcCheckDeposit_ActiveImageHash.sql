CREATE UNIQUE NONCLUSTERED INDEX [UX_RdcCheckDeposit_ActiveImageHash]
    ON [dbo].[RdcCheckDeposit] ([ImageFingerprintSha256])
    WHERE [StatusTypeID] IN (1, 2, 4);
