using CleanArchitecture.Application.Common.Interfaces;
using CleanArchitecture.Infrastructure.Identity;
using CleanArchitecture.Infrastructure.Identity.Models;
using CleanArchitecture.Infrastructure.Identity.Security;
using CleanArchitecture.Infrastructure.Identity.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Shouldly;

namespace CleanArchitecture.Application.IntegrationTests.Security;

public class StartupSecurityTests
{
    // ─── P1-3: JwtSecretValidator ────────────────────────────────────────────────

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void JwtSecretValidator_WhenEmpty_ThrowsInAnyEnvironment(string? secret)
    {
        Should.Throw<InvalidOperationException>(() =>
            JwtSecretValidator.Validate(secret, Environments.Development));

        Should.Throw<InvalidOperationException>(() =>
            JwtSecretValidator.Validate(secret, Environments.Production));
    }

    [Fact]
    public void JwtSecretValidator_WhenShorterThan32Bytes_Throws()
    {
        Should.Throw<InvalidOperationException>(() =>
            JwtSecretValidator.Validate("TooShortSecretKey123!", Environments.Development));
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    public void JwtSecretValidator_WhenPlaceholderInNonDevelopment_Throws(string environment)
    {
        var ex = Should.Throw<InvalidOperationException>(() =>
            JwtSecretValidator.Validate(JwtSecretValidator.DevelopmentPlaceholder, environment));

        ex.Message.ShouldContain("placeholder");
    }

    [Fact]
    public void JwtSecretValidator_WhenPlaceholderInDevelopment_Succeeds()
    {
        Should.NotThrow(() =>
            JwtSecretValidator.Validate(JwtSecretValidator.DevelopmentPlaceholder, Environments.Development));
    }

    [Fact]
    public void JwtSecretValidator_WhenStrongUniqueSecretInProduction_Succeeds()
    {
        Should.NotThrow(() =>
            JwtSecretValidator.Validate("Prod_9f8e7d6c5b4a39281716151413121110_StrongKey!", Environments.Production));
    }

    // ─── P1-2: IdentityDatabaseSeeder ────────────────────────────────────────────

    [Fact]
    public async Task Seeder_InProductionWithoutConfig_DoesNotSeedDemoUsers()
    {
        await using var harness = await SeederHarness.CreateAsync(Environments.Production);

        await harness.Seeder.SeedAsync();

        (await harness.RoleManager.RoleExistsAsync("Admin")).ShouldBeTrue();
        (await harness.RoleManager.RoleExistsAsync("Member")).ShouldBeTrue();
        (await harness.UserManager.FindByEmailAsync("admin@localhost")).ShouldBeNull();
        (await harness.UserManager.FindByEmailAsync("member@localhost")).ShouldBeNull();
    }

    [Fact]
    public async Task Seeder_InProductionWithConfiguredAdmin_SeedsOnlyConfiguredAdmin()
    {
        var config = new Dictionary<string, string?>
        {
            ["Seed:Admin:Email"] = "ops-admin@company.com",
            ["Seed:Admin:Password"] = "StrongProdPass123!",
            ["Seed:Admin:FullName"] = "Ops Admin"
        };

        await using var harness = await SeederHarness.CreateAsync(Environments.Production, config);

        await harness.Seeder.SeedAsync();

        (await harness.UserManager.FindByEmailAsync("admin@localhost")).ShouldBeNull();
        (await harness.UserManager.FindByEmailAsync("member@localhost")).ShouldBeNull();

        var prodAdmin = await harness.UserManager.FindByEmailAsync("ops-admin@company.com");
        prodAdmin.ShouldNotBeNull();
        (await harness.UserManager.IsInRoleAsync(prodAdmin!, "Admin")).ShouldBeTrue();
    }

    [Fact]
    public async Task Seeder_InDevelopment_SeedsDemoUsers()
    {
        await using var harness = await SeederHarness.CreateAsync(Environments.Development);

        await harness.Seeder.SeedAsync();

        (await harness.UserManager.FindByEmailAsync("admin@localhost")).ShouldNotBeNull();
        (await harness.UserManager.FindByEmailAsync("member@localhost")).ShouldNotBeNull();
    }

    private sealed class SeederHarness : IAsyncDisposable
    {
        private readonly SqliteConnection _connection;
        private readonly ServiceProvider _provider;
        private readonly IServiceScope _scope;

        private SeederHarness(SqliteConnection connection, ServiceProvider provider, IServiceScope scope)
        {
            _connection = connection;
            _provider = provider;
            _scope = scope;
        }

        public IdentityDatabaseSeeder Seeder => _scope.ServiceProvider.GetRequiredService<IdentityDatabaseSeeder>();
        public UserManager<ApplicationUser> UserManager => _scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        public RoleManager<IdentityRole> RoleManager => _scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();

        public static async Task<SeederHarness> CreateAsync(string environmentName, IDictionary<string, string?>? settings = null)
        {
            var connection = new SqliteConnection("DataSource=:memory:");
            await connection.OpenAsync();

            var configuration = new ConfigurationBuilder()
                .AddInMemoryCollection(settings ?? new Dictionary<string, string?>())
                .Build();

            var services = new ServiceCollection();
            services.AddLogging();
            services.AddMemoryCache();
            services.AddSingleton<IConfiguration>(configuration);
            services.AddSingleton<IHostEnvironment>(new StubHostEnvironment { EnvironmentName = environmentName });

            services.AddDbContext<IdentityDbContext>(opts => opts.UseSqlite(connection));
            services.AddIdentityCore<ApplicationUser>(opts =>
                {
                    opts.Password.RequireDigit = true;
                    opts.Password.RequireLowercase = true;
                    opts.Password.RequireUppercase = true;
                    opts.Password.RequireNonAlphanumeric = false;
                    opts.Password.RequiredLength = 6;
                })
                .AddRoles<IdentityRole>()
                .AddEntityFrameworkStores<IdentityDbContext>();

            services.AddScoped<IPermissionService, PermissionService>();
            services.AddScoped<IdentityDatabaseSeeder>();

            var provider = services.BuildServiceProvider();
            var scope = provider.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<IdentityDbContext>();
            await db.Database.EnsureCreatedAsync();

            return new SeederHarness(connection, provider, scope);
        }

        public async ValueTask DisposeAsync()
        {
            _scope.Dispose();
            await _provider.DisposeAsync();
            await _connection.DisposeAsync();
        }
    }

    private sealed class StubHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Production;
        public string ApplicationName { get; set; } = "CleanArchitecture.Tests";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
