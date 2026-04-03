MERGE INTO [dbo].[RdcApplicationSettings] AS [target]
USING (
    SELECT
        1 AS [RdcApplicationSettingsID],
        N'App_Data/CheckImages' AS [FileStorageRootPath],
        500 AS [MinImageBytes],
        130000 AS [MaxFrontImageBytes],
        100000 AS [MaxRearImageBytes],
        N'200,240' AS [AllowedDpiList],
        CAST(5.5 AS DECIMAL(9, 4)) AS [MinWidthInches],
        CAST(8.75 AS DECIMAL(9, 4)) AS [MaxWidthInches],
        CAST(2.25 AS DECIMAL(9, 4)) AS [MinHeightInches],
        CAST(4.5 AS DECIMAL(9, 4)) AS [MaxHeightInches],
        CAST(99999999.99 AS DECIMAL(18, 2)) AS [MaxCheckAmount]
) AS [source]
ON [target].[RdcApplicationSettingsID] = [source].[RdcApplicationSettingsID]
WHEN NOT MATCHED BY TARGET THEN
    INSERT (
        [RdcApplicationSettingsID],
        [FileStorageRootPath],
        [MinImageBytes],
        [MaxFrontImageBytes],
        [MaxRearImageBytes],
        [AllowedDpiList],
        [MinWidthInches],
        [MaxWidthInches],
        [MinHeightInches],
        [MaxHeightInches],
        [MaxCheckAmount])
    VALUES (
        [source].[RdcApplicationSettingsID],
        [source].[FileStorageRootPath],
        [source].[MinImageBytes],
        [source].[MaxFrontImageBytes],
        [source].[MaxRearImageBytes],
        [source].[AllowedDpiList],
        [source].[MinWidthInches],
        [source].[MaxWidthInches],
        [source].[MinHeightInches],
        [source].[MaxHeightInches],
        [source].[MaxCheckAmount]);
