#if (UseSqlServer)
using System.Data;
using Hangfire.SqlServer;
using Microsoft.Data.SqlClient;
#elif (UsePostgreSql)
using Hangfire.PostgreSql;
using Npgsql;
#endif
using Hangfire;
using Hangfire.Dashboard;

namespace CleanArchitecture.WebAPI.Infrastructure;

/// <summary>
/// Konfigurasi Hangfire dengan default keamanan produksi:
/// - Pembuatan database otomatis (<c>Hangfire:AutoCreateDatabase</c>) hanya aktif by default di Development.
/// - Dashboard (<c>Hangfire:Dashboard:Enabled</c>) nonaktif by default di luar Development, dan ketika diaktifkan
///   tetap dibatasi oleh <see cref="LocalRequestsOnlyAuthorizationFilter"/>.
///   CATATAN: Jika menaruh aplikasi di belakang reverse proxy, pastikan <c>ForwardedHeaders</c> dikonfigurasi
///   dengan <c>KnownProxies</c>/<c>KnownNetworks</c> agar koneksi eksternal tidak tampak sebagai loopback.
/// </summary>
public static class HangfireSetupExtensions
{
#if (UseSqlServer)
    public const string CreateDatabaseParameterizedSql = """
        IF DB_ID(@dbName) IS NULL
        BEGIN
            DECLARE @sql nvarchar(max) = N'CREATE DATABASE ' + QUOTENAME(@dbName);
            EXEC(@sql);
        END
        """;
#endif

    public static IServiceCollection AddHangfireInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
#if (UseSqlServer || UsePostgreSql)
        var hangfireConnectionString = configuration.GetConnectionString("HangfireConnection")
            ?? throw new InvalidOperationException("Hangfire connection string ('ConnectionStrings:HangfireConnection') not found.");
#endif

        if (environment.IsEnvironment("Testing"))
        {
            return services;
        }

#if (UseSqlServer || UsePostgreSql)
        var autoCreateDatabase = configuration.GetValue("Hangfire:AutoCreateDatabase", environment.IsDevelopment());
        if (autoCreateDatabase)
        {
            EnsureHangfireDatabaseExists(hangfireConnectionString);
        }
#endif

        services.AddHangfire(cfg => cfg
            .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
            .UseSimpleAssemblyNameTypeSerializer()
            .UseRecommendedSerializerSettings()
#if (UseSqlServer)
            .UseSqlServerStorage(hangfireConnectionString, new SqlServerStorageOptions
            {
                CommandBatchMaxTimeout = TimeSpan.FromMinutes(5),
                SlidingInvisibilityTimeout = TimeSpan.FromMinutes(5),
                QueuePollInterval = TimeSpan.Zero,
                UseRecommendedIsolationLevel = true,
                DisableGlobalLocks = true
            }));
#elif (UsePostgreSql)
            .UsePostgreSqlStorage(options => options.UseNpgsqlConnection(hangfireConnectionString)));
#else
            .UseInMemoryStorage());
#endif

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

#if (UseSqlServer)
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
#elif (UsePostgreSql)
    public static void EnsureHangfireDatabaseExists(string hangfireConnectionString)
    {
        var builder = new NpgsqlConnectionStringBuilder(hangfireConnectionString);
        var dbName = builder.Database;
        if (string.IsNullOrWhiteSpace(dbName) || dbName.Length > 63)
        {
            throw new InvalidOperationException("Hangfire connection string must specify a valid PostgreSQL Database name (1..63 chars).");
        }

        builder.Database = "postgres";
        using var connection = new NpgsqlConnection(builder.ConnectionString);
        connection.Open();

        using var checkCmd = connection.CreateCommand();
        checkCmd.CommandText = "SELECT 1 FROM pg_database WHERE datname = @dbName";
        checkCmd.Parameters.AddWithValue("dbName", dbName);
        var exists = checkCmd.ExecuteScalar() is not null;

        if (!exists)
        {
            var quotedIdentifier = "\"" + dbName.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
            using var createCmd = connection.CreateCommand();
            createCmd.CommandText = $"CREATE DATABASE {quotedIdentifier}";
            createCmd.ExecuteNonQuery();
        }
    }
#endif
}
