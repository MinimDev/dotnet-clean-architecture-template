using CleanArchitecture.WebUI.Components;
using CleanArchitecture.WebUI.Services;
using Microsoft.AspNetCore.Components.Authorization;
using MudBlazor;
using MudBlazor.Services;
#if (UseOpenTelemetry)
using OpenTelemetry.Exporter;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
#endif

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

#if (UseOpenTelemetry)
// Configure OpenTelemetry Logging, Tracing, Metrics

#region OpenTelemetry

builder.Logging.ClearProviders();
builder.Logging.AddConsole();

string? otlpEndpoint = builder.Configuration["OpenTelemetry:OtlpEndpoint"];
bool enableOtelConsole = builder.Configuration.GetValue("OpenTelemetry:EnableConsoleExporter", false);
Uri? otlpUri = null;
if (!string.IsNullOrEmpty(otlpEndpoint))
{
    otlpUri = new Uri(otlpEndpoint);
}

builder.Services.AddOpenTelemetry()
    .ConfigureResource(resource => resource.AddService("CleanArchitecture-WebUI"))
    .WithTracing(tracing =>
    {
        tracing.AddAspNetCoreInstrumentation()
            .AddHttpClientInstrumentation();
        if (otlpUri is not null)
        {
            tracing.AddOtlpExporter(options =>
            {
                options.Endpoint = otlpUri;
                options.Protocol = OtlpExportProtocol.Grpc;
            });
        }
    })
    .WithMetrics(metric =>
    {
        if (enableOtelConsole)
        {
            metric.AddConsoleExporter();
        }
        if (otlpUri is not null)
        {
            metric.AddOtlpExporter(options =>
            {
                options.Endpoint = otlpUri;
                options.Protocol = OtlpExportProtocol.Grpc;
            });
        }
    })
    .WithLogging(logging =>
    {
        if (enableOtelConsole)
        {
            logging.AddConsoleExporter();
        }
        if (otlpUri is not null)
        {
            logging.AddOtlpExporter(options =>
            {
                options.Endpoint = otlpUri;
                options.Protocol = OtlpExportProtocol.Grpc;
            });
        }
    });

#endregion
#endif

// Add MudBlazor services with premium snackbar configuration
builder.Services.AddMudServices(config =>
{
    config.SnackbarConfiguration.PositionClass = Defaults.Classes.Position.TopRight;
    config.SnackbarConfiguration.PreventDuplicates = false;
    config.SnackbarConfiguration.NewestOnTop = false;
    config.SnackbarConfiguration.ShowCloseIcon = true;
    config.SnackbarConfiguration.VisibleStateDuration = 4000;
    config.SnackbarConfiguration.HideTransitionDuration = 500;
    config.SnackbarConfiguration.ShowTransitionDuration = 500;
    config.SnackbarConfiguration.SnackbarVariant = Variant.Filled;
});

// Add services to the container.
Action<HttpClient> configureClient = client =>
{
    client.BaseAddress = new Uri(builder.Configuration["ApiBaseUrl"] ?? "http://localhost:5136");
};

IHttpClientBuilder httpClientBuilder = builder.Services.AddHttpClient("WebAPI", configureClient);
IHttpClientBuilder rawClientBuilder = builder.Services.AddHttpClient("WebAPI.Raw", configureClient);

// In Development: bypass SSL certificate validation for localhost dev certificate.
// In Production: standard SSL validation applies — a valid trusted certificate is required.
if (builder.Environment.IsDevelopment())
{
    httpClientBuilder.ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
    {
        // Bypass SSL validation for development only (localhost dev certificate is self-signed).
        ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
    });

    rawClientBuilder.ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
    {
        // Bypass SSL validation for development only (localhost dev certificate is self-signed).
        ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
    });
}

builder.Services.AddScoped<TokenProvider>();
builder.Services.AddScoped<AuthenticationStateProvider, ApiAuthenticationStateProvider>();
builder.Services.AddScoped<AuthorizedHttpClient>();
builder.Services.AddScoped<AuthClient>();
#if (IncludeSample)
builder.Services.AddScoped<ProductsClient>();
#endif
builder.Services.AddScoped<AuditLogsClient>();
builder.Services.AddScoped<AppSettingsClient>();
builder.Services.AddScoped<NotificationsClient>();
builder.Services.AddScoped<NotificationStateService>();
builder.Services.AddScoped<ThemeStateService>();

builder.Services.AddAuthorizationCore();
builder.Services.AddCascadingAuthenticationState();

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

WebApplication app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();


app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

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

    var apiBaseUrl = app.Configuration["ApiBaseUrl"] ?? "http://localhost:5136";

    Console.WriteLine();
    Console.WriteLine("  ──────────────────────────────────────────────────────────────");
    Console.WriteLine($"  CleanArchitecture.WebUI ({app.Environment.EnvironmentName}) is ready!");
    foreach (var addr in addresses)
    {
        Console.WriteLine($"  WebUI URL         : {addr}");
    }
    Console.WriteLine($"  Target WebAPI     : {apiBaseUrl}");
    Console.WriteLine("  ──────────────────────────────────────────────────────────────");
    Console.WriteLine();
});

app.Run();
