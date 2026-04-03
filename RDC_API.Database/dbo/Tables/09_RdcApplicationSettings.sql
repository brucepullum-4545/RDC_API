-- Singleton application configuration (admin-maintained). Connection strings and identity remain in host config.
CREATE TABLE [dbo].[RdcApplicationSettings]
(
    [RdcApplicationSettingsID] TINYINT NOT NULL,
    [FileStorageRootPath] NVARCHAR(2048) NOT NULL,
    [MinImageBytes] INT NOT NULL,
    [MaxFrontImageBytes] INT NOT NULL,
    [MaxRearImageBytes] INT NOT NULL,
    [AllowedDpiList] NVARCHAR(64) NOT NULL,
    [MinWidthInches] DECIMAL(9, 4) NOT NULL,
    [MaxWidthInches] DECIMAL(9, 4) NOT NULL,
    [MinHeightInches] DECIMAL(9, 4) NOT NULL,
    [MaxHeightInches] DECIMAL(9, 4) NOT NULL,
    [MaxCheckAmount] DECIMAL(18, 2) NOT NULL,
    [RecordUpdatedUtc] DATETIME2 NOT NULL CONSTRAINT [DF_RdcApplicationSettings_RecordUpdatedUtc] DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT [PK_RdcApplicationSettings] PRIMARY KEY CLUSTERED ([RdcApplicationSettingsID] ASC),
    CONSTRAINT [CK_RdcApplicationSettings_Singleton] CHECK ([RdcApplicationSettingsID] = 1)
);
