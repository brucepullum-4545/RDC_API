CREATE UNIQUE NONCLUSTERED INDEX [UX_RdcCheckDeposit_ActiveImageHash]
    ON [rdc].[CheckDeposit] ([ImageFingerprintSha256])
    WHERE [StatusTypeID] IN (1, 2, 4);
