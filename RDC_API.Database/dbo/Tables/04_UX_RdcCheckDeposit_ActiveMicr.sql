-- System-wide active MICR key (same physical check cannot be in-flight twice, including across properties).
CREATE UNIQUE NONCLUSTERED INDEX [UX_RdcCheckDeposit_ActiveMicr]
    ON [dbo].[RdcCheckDeposit] ([RoutingNumber], [CheckNumber], [Amount])
    WHERE [StatusTypeID] IN (1, 2, 4);
