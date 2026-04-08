using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.OpenApi.Models;
using RDC_API.Api.DependencyInjection;
using RDC_API.Api.Logging;
using RDC_API.Api.Middleware;
using RDC_API.Application.DependencyInjection;
using RDC_API.Application.Development;
using RDC_API.Infrastructure.DependencyInjection;
using RDC_API.Infrastructure.Development;
using Serilog;
using Serilog.Events;
using Serilog.Sinks.ApplicationInsights.TelemetryConverters;

var builder = WebApplication.CreateBuilder(args);

var localTestSession = LocalTestSessionBootstrap.TryCreateSession(builder.Environment, builder.Configuration);
if (localTestSession is not null)
    builder.Services.AddSingleton(localTestSession);

var devOpts = builder.Configuration.GetSection(DevelopmentTestingOptions.SectionName).Get<DevelopmentTestingOptions>()
    ?? new DevelopmentTestingOptions();

if (builder.Environment.IsDevelopment())
{
    var modesSelected = (devOpts.DevLocalJSON ? 1 : 0) + (devOpts.DevLocalDb ? 1 : 0) + (devOpts.DevClientDb ? 1 : 0);
    if (modesSelected > 1)
        throw new InvalidOperationException(
            "Only one of Development:DevLocalJSON, Development:DevLocalDb, or Development:DevClientDb can be true.");

    // Select the active DB connection string for SQL-backed repositories.
    // Repositories read ConnectionStrings:RdcDatabase; we populate it based on the chosen mode.
    var selected =
        devOpts.DevClientDb
            ? (builder.Configuration.GetConnectionString("RdcDatabaseClient") ?? builder.Configuration.GetConnectionString("RdcDatabase"))
            : devOpts.DevLocalDb
                ? (builder.Configuration.GetConnectionString("RdcDatabaseLocal") ?? builder.Configuration.GetConnectionString("RdcDatabase"))
                : builder.Configuration.GetConnectionString("RdcDatabase");

    if (!string.IsNullOrWhiteSpace(selected))
    {
        builder.Configuration.AddInMemoryCollection(
            new Dictionary<string, string?> { ["ConnectionStrings:RdcDatabase"] = selected });
    }
}

var activeRdcDbConnection = builder.Configuration.GetConnectionString("RdcDatabase");

var loggerConfig = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext();

var aiConnectionString = builder.Configuration["ApplicationInsights:ConnectionString"];

if (!string.IsNullOrWhiteSpace(aiConnectionString))
{
    loggerConfig.WriteTo.ApplicationInsights(aiConnectionString, TelemetryConverter.Traces);
}

if (localTestSession is not null && devOpts.DevJSONLogging)
{
    var logFile = Path.Combine(localTestSession.LogDataDirectory, "rdc-api-.log");
    loggerConfig = loggerConfig.WriteTo.File(
        logFile,
        rollingInterval: Serilog.RollingInterval.Day,
        shared: true);
}
else if (!string.IsNullOrWhiteSpace(activeRdcDbConnection))
{
    loggerConfig = loggerConfig.WriteTo.Sink(new SqlServerLogEventSink(activeRdcDbConnection));
}

Log.Logger = loggerConfig.CreateLogger();

builder.Host.UseSerilog();

if (!string.IsNullOrWhiteSpace(aiConnectionString))
{
    builder.Services.AddApplicationInsightsTelemetry(options => { options.ConnectionString = aiConnectionString; });
}

builder.Services.AddHttpContextAccessor();

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration, builder.Environment, localTestSession);

builder.Services.Configure<FormOptions>(options =>
{
    options.MultipartBodyLengthLimit = 40_000_000;
});

builder.Services.AddRdcAuthenticationServices(builder.Configuration, builder.Environment);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
    {
        options.JsonSerializerOptions.PropertyNameCaseInsensitive = true;
        options.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
    });

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo { Title = "RDC API", Version = "v1" });
    options.AddJwtBearerSecurity();
});

builder.Services.AddHealthChecks();

var corsOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
if (corsOrigins.Length > 0)
{
    builder.Services.AddCors(options =>
    {
        options.AddPolicy(
            "ConfiguredOrigins",
            policy => policy.WithOrigins(corsOrigins).AllowAnyHeader().AllowAnyMethod());
    });
}

var app = builder.Build();

Log.Information(
    "RDC_API startup configuration: {EnvironmentName}; DevelopmentFlags={@Flags}; DbConnection={@DbConnection}",
    builder.Environment.EnvironmentName,
    new
    {
        devOpts.DevLocalJSON,
        devOpts.DevJSONLogging,
        devOpts.DevLocalDb,
        devOpts.DevClientDb,
        devOpts.DevLocalFileSave
    },
    SanitizeConnectionString(activeRdcDbConnection));

if (localTestSession is not null)
{
    Log.Information(
        "LOCALTEST session {SessionId} at {SessionRoot}",
        localTestSession.SessionId,
        localTestSession.SessionRoot);
}

app.UseForwardedHeaders();

app.UseMiddleware<CorrelationIdMiddleware>();

app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        var ex = context.Features.Get<IExceptionHandlerPathFeature>()?.Error;
        var endpoint = context.GetEndpoint()?.DisplayName;
        var correlationId = context.Items.TryGetValue(CorrelationIdMiddleware.HttpContextItemKey, out var v) ? v?.ToString() : null;

        if (ex is not null)
        {
            Log.Error(
                ex,
                "Unhandled exception for {Method} {Path}; Endpoint={Endpoint}; CorrelationId={CorrelationId}",
                context.Request.Method,
                context.Request.Path.Value,
                endpoint,
                correlationId);
        }

        if (!context.Response.HasStarted)
        {
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            context.Response.ContentType = "application/problem+json";
            await context.Response.WriteAsJsonAsync(
                new ProblemDetails
                {
                    Status = StatusCodes.Status500InternalServerError,
                    Title = "An unexpected error occurred.",
                    Detail = "Check application logs with correlation id for details."
                });
        }
    });
});

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

// Path-only template; do not log query string, headers, or body (may contain tokens or account data).
app.UseSerilogRequestLogging(options =>
{
    options.MessageTemplate =
        "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0000} ms";
    options.EnrichDiagnosticContext = (diagnostics, httpContext) =>
    {
        diagnostics.Set("EndpointName", httpContext.GetEndpoint()?.DisplayName ?? "unknown");
        diagnostics.Set("CorrelationId",
            httpContext.Items.TryGetValue(CorrelationIdMiddleware.HttpContextItemKey, out var v) ? v?.ToString() : null);
        diagnostics.Set("RequestHost", httpContext.Request.Host.Value);
        diagnostics.Set("RequestScheme", httpContext.Request.Scheme);
    };
    options.GetLevel = (httpContext, _, ex) =>
    {
        if (httpContext.Request.Path.StartsWithSegments("/healthz"))
            return LogEventLevel.Verbose;
        return ex != null ? LogEventLevel.Error : LogEventLevel.Information;
    };
});

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// CORS must run before UseHttpsRedirection; otherwise redirect responses omit Access-Control-Allow-Origin and browsers block the SPA (e.g. localhost:4200 → API).
if (corsOrigins.Length > 0)
    app.UseCors("ConfiguredOrigins");

// In Development, HTTP-only Kestrel (e.g. port 5015) is typical for local tools; skip redirect to avoid breaking same-origin/CORS with ng serve.
if (!app.Environment.IsDevelopment())
    app.UseHttpsRedirection();

app.Use(async (context, next) =>
{
    context.Response.Headers.Append("X-Content-Type-Options", "nosniff");
    context.Response.Headers.Append("X-Frame-Options", "DENY");
    context.Response.Headers.Append("Referrer-Policy", "no-referrer");
    await next();
});

app.UseAuthentication();
app.UseAuthorization();

app.UseRateLimiter();

app.MapControllers();
app.MapHealthChecks("/healthz").AllowAnonymous();

try
{
    Log.Information("Starting RDC_API host");
    app.Run();
}
finally
{
    Log.CloseAndFlush();
}

static object? SanitizeConnectionString(string? connectionString)
{
    if (string.IsNullOrWhiteSpace(connectionString))
        return null;

    try
    {
        var csb = new SqlConnectionStringBuilder(connectionString);
        return new
        {
            csb.DataSource,
            csb.InitialCatalog,
            Authentication = csb.IntegratedSecurity ? "IntegratedSecurity" : "SqlLogin",
            csb.TrustServerCertificate
        };
    }
    catch
    {
        return new { Connection = "Unparseable" };
    }
}
