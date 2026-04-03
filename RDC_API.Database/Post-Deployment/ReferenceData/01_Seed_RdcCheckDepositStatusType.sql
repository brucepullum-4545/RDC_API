MERGE INTO [dbo].[RdcCheckDepositStatusType] AS [target]
USING (
    SELECT 1 AS [StatusTypeID], N'Queued' AS [Code], N'Queued' AS [DisplayName]
    UNION ALL SELECT 2, N'Processing', N'Processing'
    UNION ALL SELECT 3, N'Rejected', N'Rejected'
    UNION ALL SELECT 4, N'Deposited', N'Deposited'
) AS [source] ([StatusTypeID], [Code], [DisplayName])
ON [target].[StatusTypeID] = [source].[StatusTypeID]
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([StatusTypeID], [Code], [DisplayName])
    VALUES ([source].[StatusTypeID], [source].[Code], [source].[DisplayName]);
