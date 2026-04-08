using Microsoft.Data.SqlClient;
using Serilog.Core;
using Serilog.Debugging;
using Serilog.Events;
using Serilog.Formatting.Json;

namespace RDC_API.Api.Logging;

/// <summary>
/// Minimal SQL sink for Serilog events into rdc.ApplicationLogs.
/// Failures are written to Serilog SelfLog and do not interrupt request processing.
/// </summary>
public sealed class SqlServerLogEventSink : ILogEventSink
{
    private const string InsertSql = """
        INSERT INTO [rdc].[ApplicationLogs]
        (
            [RecordDateTime],
            [Level],
            [Message],
            [MessageTemplate],
            [Exception],
            [PropertiesJson],
            [SourceContext],
            [TraceId],
            [SpanId]
        )
        VALUES
        (
            @RecordDateTime,
            @Level,
            @Message,
            @MessageTemplate,
            @Exception,
            @PropertiesJson,
            @SourceContext,
            @TraceId,
            @SpanId
        );
        """;

    private static readonly JsonValueFormatter JsonValueFormatter = new(typeTagName: null);
    private readonly string _connectionString;

    public SqlServerLogEventSink(string connectionString)
    {
        _connectionString = connectionString;
    }

    public void Emit(LogEvent logEvent)
    {
        try
        {
            using var connection = new SqlConnection(_connectionString);
            using var command = new SqlCommand(InsertSql, connection);
            connection.Open();

            command.Parameters.AddWithValue("@RecordDateTime", logEvent.Timestamp.UtcDateTime);
            command.Parameters.AddWithValue("@Level", logEvent.Level.ToString());
            command.Parameters.AddWithValue("@Message", logEvent.RenderMessage());
            command.Parameters.AddWithValue("@MessageTemplate", logEvent.MessageTemplate.Text);
            command.Parameters.AddWithValue("@Exception", (object?)logEvent.Exception?.ToString() ?? DBNull.Value);
            command.Parameters.AddWithValue("@PropertiesJson", SerializeProperties(logEvent));
            command.Parameters.AddWithValue("@SourceContext", (object?)GetScalarProperty(logEvent, "SourceContext") ?? DBNull.Value);
            command.Parameters.AddWithValue("@TraceId", (object?)GetScalarProperty(logEvent, "TraceId") ?? DBNull.Value);
            command.Parameters.AddWithValue("@SpanId", (object?)GetScalarProperty(logEvent, "SpanId") ?? DBNull.Value);

            _ = command.ExecuteNonQuery();
        }
        catch (Exception ex)
        {
            SelfLog.WriteLine("Failed to write SQL log event: {0}", ex);
        }
    }

    private static string SerializeProperties(LogEvent logEvent)
    {
        using var sw = new StringWriter();
        sw.Write('{');
        var first = true;
        foreach (var (key, value) in logEvent.Properties)
        {
            if (!first)
                sw.Write(',');
            first = false;
            sw.Write('"');
            sw.Write(key);
            sw.Write('"');
            sw.Write(':');
            JsonValueFormatter.Format(value, sw);
        }
        sw.Write('}');
        return sw.ToString();
    }

    private static string? GetScalarProperty(LogEvent logEvent, string name)
    {
        if (!logEvent.Properties.TryGetValue(name, out var value))
            return null;

        if (value is ScalarValue { Value: not null } scalar)
            return scalar.Value.ToString();

        return value.ToString();
    }
}

