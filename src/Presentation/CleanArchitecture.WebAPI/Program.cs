using Mediator;
using Asp.Versioning;
using Asp.Versioning.ApiExplorer;
using CleanArchitecture.Application;
using CleanArchitecture.Infrastructure.Identity;
using CleanArchitecture.Infrastructure.Identity.Models;
#if (UseMessaging)
using CleanArchitecture.Infrastructure.Messaging;
#endif
using CleanArchitecture.Infrastructure.Persistence;
using CleanArchitecture.Infrastructure.Shared;
using CleanArchitecture.WebAPI.Middleware;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.RateLimiting;
#if (UseOpenTelemetry)
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using OpenTelemetry.Resources;
using OpenTelemetry.Exporter;
#endif
using System.Threading.RateLimiting;
#if (UseHangfire)
using Hangfire;
#endif
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Swashbuckle.AspNetCore.SwaggerGen;
using CleanArchitecture.WebAPI.Infrastructure;

[assembly: MediatorOptions(ServiceLifetime = ServiceLifetime.Scoped)]


var builder = WebApplication.CreateBuilder(args);

#if (UseOpenTelemetry)
// Configure OpenTelemetry Logging, Tracing, Metrics
#region OpenTelemetry
builder.Logging.ClearProviders();
builder.Logging.AddConsole();

var otlpEndpoint = builder.Configuration["OpenTelemetry:OtlpEndpoint"];
var enableOtelConsole = builder.Configuration.GetValue("OpenTelemetry:EnableConsoleExporter", false);
Uri? otlpUri = null;
if (!string.IsNullOrEmpty(otlpEndpoint))
    otlpUri = new Uri(otlpEndpoint);

builder.Services.AddOpenTelemetry()
    .ConfigureResource(resource => resource.AddService("CleanArchitecture-WebApi"))
    .WithTracing(tracing =>
    {
        tracing.AddAspNetCoreInstrumentation()
               .AddHttpClientInstrumentation();
        if (otlpUri is not null)
            tracing.AddOtlpExporter(options =>
            {
                options.Endpoint = otlpUri;
                options.Protocol = OtlpExportProtocol.Grpc;
            });
    })
    .WithMetrics(metric =>
    {
        if (enableOtelConsole)
            metric.AddConsoleExporter();
        if (otlpUri is not null)
            metric.AddOtlpExporter(options =>
            {
                options.Endpoint = otlpUri;
                options.Protocol = OtlpExportProtocol.Grpc;
            });
    })
    .WithLogging(logging =>
    {
        if (enableOtelConsole)
            logging.AddConsoleExporter();
        if (otlpUri is not null)
            logging.AddOtlpExporter(options =>
            {
                options.Endpoint = otlpUri;
                options.Protocol = OtlpExportProtocol.Grpc;
            });
    });
#endregion
#endif

// Add services to the container
builder.Services.AddControllers();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<CleanArchitecture.Application.Common.Interfaces.IIdempotencyKeyAccessor, CleanArchitecture.WebAPI.Services.HttpIdempotencyKeyAccessor>();

// Add Application Layer
builder.Services.AddApplication();
builder.Services.AddMediator();

// Add Infrastructure Layers
builder.Services.AddPersistence(builder.Configuration);
builder.Services.AddIdentityInfrastructure(builder.Configuration, builder.Environment);
builder.Services.AddSharedServices();

#if (UseMessaging)
// ─── Messaging (MassTransit) ─────────────────────────────────────────────────
// Default transport: InMemory (tidak perlu broker eksternal).
// Ubah "MassTransit:Transport" di appsettings.json ke "RabbitMQ" atau "ActiveMQ" untuk production.
// Disable: set "MassTransit:Enabled": false
builder.Services.AddMessaging(builder.Configuration);
#endif

// ─── API Versioning ───────────────────────────────────────────────────────────
builder.Services.AddApiVersioning(options =>
{
    options.DefaultApiVersion = new ApiVersion(1, 0);
    options.AssumeDefaultVersionWhenUnspecified = true;
    options.ReportApiVersions = true;
    options.ApiVersionReader = ApiVersionReader.Combine(
        new UrlSegmentApiVersionReader(),
        new HeaderApiVersionReader("X-Api-Version")
    );
})
.AddMvc()
.AddApiExplorer(options =>
{
    options.GroupNameFormat = "'v'VVV";
    options.SubstituteApiVersionInUrl = true;
});

// ─── Forwarded Headers (Reverse Proxy Client IP Support) ─────────────────────
// Secara default ASP.NET Core hanya memercayai loopback proxy (aman dari header spoofing).
// Di production di belakang reverse proxy eksternal, tambahkan IP proxy ke ForwardedHeaders:KnownProxies.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    var knownProxies = builder.Configuration.GetSection("ForwardedHeaders:KnownProxies").Get<string[]>();
    if (knownProxies is { Length: > 0 })
    {
        foreach (var proxyIp in knownProxies)
        {
            if (System.Net.IPAddress.TryParse(proxyIp, out var parsedIp))
            {
                options.KnownProxies.Add(parsedIp);
            }
        }
    }
});

// ─── Rate Limiting (Per-Client IP Partitioned) ───────────────────────────────
var rateLimitConfig = builder.Configuration.GetSection("RateLimiting");
builder.Services.AddRateLimiter(options =>
{
    static string GetClientIpPartition(HttpContext ctx) =>
        ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    // Per-IP fixed window policy for standard API endpoints
    options.AddPolicy("fixed", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: GetClientIpPartition(httpContext),
            factory: _ => new FixedWindowRateLimiterOptions
            {
                Window = TimeSpan.FromSeconds(rateLimitConfig.GetValue("WindowSeconds", 60)),
                PermitLimit = rateLimitConfig.GetValue("PermitLimit", 100),
                QueueLimit = rateLimitConfig.GetValue("QueueLimit", 0),
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst
            }));

    // Strict per-IP policy for auth endpoints (prevent brute-force without global DoS)
    options.AddPolicy("auth", httpContext =>
        RateLimitPartition.GetFixedWindowLimiter(
            partitionKey: GetClientIpPartition(httpContext),
            factory: _ => new FixedWindowRateLimiterOptions
            {
                Window = TimeSpan.FromSeconds(rateLimitConfig.GetValue("Auth:WindowSeconds", 60)),
                PermitLimit = rateLimitConfig.GetValue("Auth:PermitLimit", 10),
                QueueLimit = 0
            }));

    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, token) =>
    {
        context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        await context.HttpContext.Response.WriteAsJsonAsync(new
        {
            error = "Too many requests. Please try again later.",
            retryAfter = context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter)
                ? (int)retryAfter.TotalSeconds : 60
        }, token);
    };
});

// ─── Swagger / OpenAPI ────────────────────────────────────────────────────────
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddTransient<IConfigureOptions<SwaggerGenOptions>, ConfigureSwaggerOptions>();
builder.Services.AddSwaggerGen();

// ─── CORS ─────────────────────────────────────────────────────────────────────
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        var allowedOrigins = builder.Configuration
            .GetSection("Cors:AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

// ─── Output Cache ────────────────────────────────────────────────────────────
builder.Services.AddOutputCache(options =>
{
    // Default: cache GET responses for 60 seconds
    options.AddBasePolicy(policy => policy
        .Expire(TimeSpan.FromSeconds(60))
        .With(req => req.HttpContext.Request.Method == "GET")
        .Tag("all"));

#if (IncludeSample)
    // Named policy for products list (shorter TTL)
    options.AddPolicy("products", policy => policy
        .Expire(TimeSpan.FromSeconds(30))
        .SetVaryByQuery("pageNumber", "pageSize", "status", "searchTerm")
        .Tag("products"));
#endif
});

#if (UseHangfire)
// ─── Hangfire ─────────────────────────────────────────────────────────────────
builder.Services.AddHangfireInfrastructure(builder.Configuration, builder.Environment);
#endif

// ─── Health Checks ────────────────────────────────────────────────────────────
builder.Services.AddHealthChecks()
    .AddDbContextCheck<ApplicationDbContext>("Database")
    .AddDbContextCheck<IdentityDbContext>("Identity Database");

var app = builder.Build();

// ─── Middleware Pipeline ──────────────────────────────────────────────────────
app.UseForwardedHeaders();
app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();

    // Scalar API Reference UI — served fully offline via local /js/scalar.min.js static file
    app.MapGet("/scalar/{documentName}", (string documentName) =>
    {
        var specUrl = $"/swagger/{documentName}/swagger.json";
        var html = """
            <!doctype html>
            <html lang="en">
            <head>
                <title>Clean Architecture API</title>
                <meta charset="utf-8" />
                <meta name="viewport" content="width=device-width, initial-scale=1" />
                <style>body { margin: 0; }</style>
            </head>
            <body>
                <div id="app"></div>
                <script src="/js/scalar.min.js"></script>
                <script>
                    Scalar.createApiReference('#app', {
                        url: '__SPEC_URL__',
                        theme: 'purple',
                        defaultHttpClient: { targetKey: 'c#', clientKey: 'httpclient' },
                        authentication: { preferredSecurityScheme: 'Bearer' },
                        proxyUrl: '',
                        telemetry: false
                    })
                </script>
            </body>
            </html>
            """.Replace("__SPEC_URL__", specUrl);
        return Results.Content(html, "text/html");
    });
}

// Redirect root to Scalar UI
app.Use(async (context, next) =>
{
    if (context.Request.Path == "/")
    {
        context.Response.Redirect("/scalar/v1");
        return;
    }
    await next();
});

if (!app.Environment.IsDevelopment() && !app.Environment.IsEnvironment("Testing"))
{
    app.UseHsts();
}

app.UseStaticFiles();
app.UseHttpsRedirection();
app.UseCors();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.UseOutputCache();
#if (UseHangfire)
app.UseHangfireDashboardIfEnabled();
#endif

app.MapControllers();

// Health check endpoint
app.MapHealthChecks("/health", new HealthCheckOptions
{
    ResponseWriter = async (context, report) =>
    {
        context.Response.ContentType = "application/json";
        var result = System.Text.Json.JsonSerializer.Serialize(new
        {
            status = report.Status.ToString(),
            checks = report.Entries.Select(e => new
            {
                name = e.Key,
                status = e.Value.Status.ToString(),
                description = e.Value.Description,
                duration = e.Value.Duration.ToString()
            })
        });
        await context.Response.WriteAsync(result);
    }
});

try
{
    if (!app.Environment.IsEnvironment("Testing"))
    {
        using var scope = app.Services.CreateScope();
        var autoMigrate = app.Configuration.GetValue("Database:AutoMigrate", app.Environment.IsDevelopment());
        if (autoMigrate)
        {
            var appDb = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            if (appDb.Database.GetMigrations().Any())
            {
                await appDb.Database.MigrateAsync();
            }
            else
            {
                await appDb.Database.EnsureCreatedAsync();
            }

            var identityDb = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
            if (identityDb.Database.GetMigrations().Any())
            {
                await identityDb.Database.MigrateAsync();
            }
            else
            {
                await identityDb.Database.EnsureCreatedAsync();
            }
        }

        var seeder = scope.ServiceProvider.GetRequiredService<CleanArchitecture.Infrastructure.Identity.Services.IdentityDatabaseSeeder>();
        await seeder.SeedAsync();

        app.Lifetime.ApplicationStarted.Register(() =>
        {
            var server = app.Services.GetService<Microsoft.AspNetCore.Hosting.Server.IServer>();
            var rawAddresses = server?.Features
                .Get<Microsoft.AspNetCore.Hosting.Server.Features.IServerAddressesFeature>()?.Addresses;
            var addresses = (rawAddresses is { Count: > 0 } ? rawAddresses : app.Urls)
                .Select(static u => u
                    .Replace("://+", "://localhost", StringComparison.Ordinal)
                    .Replace("://*", "://localhost", StringComparison.Ordinal)
                    .Replace("://0.0.0.0", "://localhost", StringComparison.Ordinal)
                    .Replace("://[::]", "://localhost", StringComparison.Ordinal)
                    .TrimEnd('/'))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (addresses.Count == 0)
                return;

            var primaryUrl = addresses[0];
#if (UseHangfire)
            var hangfireEnabled = app.Configuration.GetValue("Hangfire:Dashboard:Enabled", app.Environment.IsDevelopment());
#endif

            Console.WriteLine();
            Console.WriteLine("  ──────────────────────────────────────────────────────────────");
            Console.WriteLine($"  CleanArchitecture.WebAPI ({app.Environment.EnvironmentName}) is ready!");
            foreach (var addr in addresses)
            {
                Console.WriteLine($"  Listening on      : {addr}");
            }
            if (app.Environment.IsDevelopment())
            {
                Console.WriteLine($"  Scalar API Docs   : {primaryUrl}/scalar/v1");
            }
#if (UseHangfire)
            if (hangfireEnabled)
            {
                Console.WriteLine($"  Hangfire Dashboard: {primaryUrl}/hangfire");
            }
#endif
            Console.WriteLine($"  Health Check      : {primaryUrl}/health");
            Console.WriteLine("  ──────────────────────────────────────────────────────────────");
            Console.WriteLine();
        });
    }

    var logger = app.Services.GetRequiredService<ILogger<Program>>();
    logger.LogInformation("Starting Clean Architecture Web API");
    app.Run();
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Application terminated unexpectedly: {ex}");
    throw;
}

public partial class Program { }
