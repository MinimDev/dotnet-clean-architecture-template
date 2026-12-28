using System.Data;
using Hangfire;
using Hangfire.Dashboard;
using Hangfire.SqlServer;
using Microsoft.Data.SqlClient;

namespace CleanArchitecture.WebAPI.Infrastructure;

/// <summary>
/// Konfigurasi Hangfire dengan default keamanan produksi:
/// - Pembuatan database otomatis (<c>Hangfire:AutoCreateDatabase</c>) hanya aktif by default di Development
///   dan menggunakan parameter SQL + <c>QUOTENAME</c> (tanpa string interpolation) agar bebas SQL injection
///   serta tidak memaksa hak <c>CREATE DATABASE</c> di Production.
/// - Dashboard (<c>Hangfire:Dashboard:Enabled</c>) nonaktif by default di luar Development, dan ketika diaktifkan
///   tetap dibatasi oleh <see cref="LocalRequestsOnlyAuthorizationFilter"/>.
///   CATATAN: Jika menaruh aplikasi di belakang reverse proxy, pastikan <c>ForwardedHeaders</c> dikonfigurasi
///   dengan <c>KnownProxies</c>/<c>KnownNetworks</c> agar koneksi eksternal tidak tampak sebagai loopback.
/// </summary>
public static class HangfireSetupExtensions
{
    public const string CreateDatabaseParameterizedSql = """
        IF DB_ID(@dbName) IS NULL
        BEGIN
            DECLARE @sql nvarchar(max) = N'CREATE DATABASE ' + QUOTENAME(@dbName);
            EXEC(@sql);
        END
        """;

    public static IServiceCollection AddHangfireInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        var hangfireConnectionString = configuration.GetConnectionString("HangfireConnection")
            ?? throw new InvalidOperationException("Hangfire connection string ('ConnectionStrings:HangfireConnection') not found.");

        if (environment.IsEnvironment("Testing"))
        {
            return services;
        }

        var autoCreateDatabase = configuration.GetValue("Hangfire:AutoCreateDatabase", environment.IsDevelopment());
        if (autoCreateDatabase)
        {
            EnsureHangfireDatabaseExists(hangfireConnectionString);
        }

        services.AddHangfire(cfg => cfg
            .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
            .UseSimpleAssemblyNameTypeSerializer()
            .UseRecommendedSerializerSettings()
            .UseSqlServerStorage(hangfireConnectionString, new SqlServerStorageOptions
            {
                CommandBatchMaxTimeout = TimeSpan.FromMinutes(5),
                SlidingInvisibilityTimeout = TimeSpan.FromMinutes(5),
                QueuePollInterval = TimeSpan.Zero,
                UseRecommendedIsolationLevel = true,
                DisableGlobalLocks = true
            }));

        services.AddHangfireServer();

        return services;
    }

    public static WebApplication UseHangfireDashboardIfEnabled(this WebApplication app)
    {
        if (app.Environment.IsEnvironment("Testing"))
        {
            return app;
        }

        var dashboardEnabled = app.Configuration.GetValue("Hangfire:Dashboard:Enabled", app.Environment.IsDevelopment());
        if (dashboardEnabled)
        {
            app.UseHangfireDashboard("/hangfire", new DashboardOptions
            {
                Authorization = [new LocalRequestsOnlyAuthorizationFilter()]
            });
        }

        return app;
    }

    public static void EnsureHangfireDatabaseExists(string hangfireConnectionString)
    {
        var builder = new SqlConnectionStringBuilder(hangfireConnectionString);
        var dbName = builder.InitialCatalog;
        if (string.IsNullOrWhiteSpace(dbName) || dbName.Length > 128)
        {
            throw new InvalidOperationException("Hangfire connection string must specify a valid InitialCatalog / Database name (1..128 chars).");
        }

        builder.InitialCatalog = "master";
        using var connection = new SqlConnection(builder.ConnectionString);
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = CreateDatabaseParameterizedSql;
        command.Parameters.Add("@dbName", SqlDbType.NVarChar, 128).Value = dbName;
        command.ExecuteNonQuery();
    }
}
