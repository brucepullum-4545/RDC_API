using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.OpenApi.Models;
using RDC_API.Api.DependencyInjection;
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

var loggerConfig = new LoggerConfiguration()
    .ReadFrom.Configuration(builder.Configuration)
    .Enrich.FromLogContext();

var aiConnectionString = builder.Configuration["ApplicationInsights:ConnectionString"];

if (!string.IsNullOrWhiteSpace(aiConnectionString))
{
    loggerConfig.WriteTo.ApplicationInsights(aiConnectionString, TelemetryConverter.Traces);
}

if (localTestSession is not null && devOpts.DevLogging)
{
    var logFile = Path.Combine(localTestSession.LogDataDirectory, "rdc-api-.log");
    loggerConfig = loggerConfig.WriteTo.File(
        logFile,
        rollingInterval: Serilog.RollingInterval.Day,
        shared: true);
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

if (localTestSession is not null)
{
    Log.Information(
        "LOCALTEST session {SessionId} at {SessionRoot}",
        localTestSession.SessionId,
        localTestSession.SessionRoot);
}

app.UseForwardedHeaders();

app.UseMiddleware<CorrelationIdMiddleware>();

if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}

// Path-only template; do not log query string, headers, or body (may contain tokens or account data).
app.UseSerilogRequestLogging(options =>
{
    options.MessageTemplate =
        "HTTP {RequestMethod} {RequestPath} responded {StatusCode} in {Elapsed:0.0000} ms";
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

app.UseHttpsRedirection();

if (corsOrigins.Length > 0)
    app.UseCors("ConfiguredOrigins");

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
