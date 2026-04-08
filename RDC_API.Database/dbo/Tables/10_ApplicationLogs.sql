CREATE TABLE [rdc].[ApplicationLogs]
(
    [ApplicationLogID] BIGINT IDENTITY(1, 1) NOT NULL,
    [RecordDateTime] DATETIME2 NOT NULL CONSTRAINT [DF_ApplicationLogs_RecordDateTime] DEFAULT (SYSUTCDATETIME()),
    [Level] NVARCHAR(32) NOT NULL,
    [Message] NVARCHAR(MAX) NOT NULL,
    [MessageTemplate] NVARCHAR(MAX) NOT NULL,
    [Exception] NVARCHAR(MAX) NULL,
    [PropertiesJson] NVARCHAR(MAX) NULL,
    [SourceContext] NVARCHAR(256) NULL,
    [TraceId] VARCHAR(64) NULL,
    [SpanId] VARCHAR(32) NULL,
    CONSTRAINT [PK_ApplicationLogs] PRIMARY KEY CLUSTERED ([ApplicationLogID] ASC)
);

CREATE NONCLUSTERED INDEX [IX_ApplicationLogs_RecordDateTime]
    ON [rdc].[ApplicationLogs] ([RecordDateTime] DESC);

