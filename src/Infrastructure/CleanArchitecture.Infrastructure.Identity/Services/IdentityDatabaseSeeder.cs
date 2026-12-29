using CleanArchitecture.Application.Common.Interfaces;
using CleanArchitecture.Application.Common.Security;
using CleanArchitecture.Infrastructure.Identity.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace CleanArchitecture.Infrastructure.Identity.Services;

/// <summary>
/// Seeder database Identity yang sadar-environment (environment-aware):
/// - Selalu memastikan role dasar ("Admin", "Member") dan permission default tersedia.
/// - Akun demo (admin@localhost &amp; member@localhost) HANYA dibuat pada environment Development.
/// - Di luar Development (Production/Staging), initial admin hanya dibuat bila dikonfigurasi
///   secara eksplisit melalui konfigurasi/env var <c>Seed:Admin:Email</c> dan <c>Seed:Admin:Password</c>.
/// </summary>
public class IdentityDatabaseSeeder
{
    private static readonly string[] DefaultRoles = ["Admin", "Member"];

    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IPermissionService _permissionService;
    private readonly IConfiguration _configuration;
    private readonly IHostEnvironment _environment;
    private readonly ILogger<IdentityDatabaseSeeder> _logger;

    public IdentityDatabaseSeeder(
        RoleManager<IdentityRole> roleManager,
        UserManager<ApplicationUser> userManager,
        IPermissionService permissionService,
        IConfiguration configuration,
        IHostEnvironment environment,
        ILogger<IdentityDatabaseSeeder> logger)
    {
        _roleManager = roleManager;
        _userManager = userManager;
        _permissionService = permissionService;
        _configuration = configuration;
        _environment = environment;
        _logger = logger;
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        await SeedRolesAsync();
        await SeedRolePermissionsAsync(cancellationToken);

        if (_environment.IsDevelopment())
        {
            await SeedDevelopmentDemoUsersAsync();
        }
        else
        {
            await SeedConfiguredAdminAsync();
        }
    }

    private async Task SeedRolesAsync()
    {
        foreach (var role in DefaultRoles)
        {
            if (!await _roleManager.RoleExistsAsync(role))
            {
                await _roleManager.CreateAsync(new IdentityRole(role));
            }
        }
    }

    private async Task SeedRolePermissionsAsync(CancellationToken cancellationToken)
    {
        var adminPerms = await _permissionService.GetPermissionsForRoleAsync("Admin", cancellationToken);
        if (adminPerms.Count == 0)
        {
            await _permissionService.UpdateRolePermissionsAsync("Admin", Permissions.GetAll(), cancellationToken);
        }

        var memberPerms = await _permissionService.GetPermissionsForRoleAsync("Member", cancellationToken);
        if (memberPerms.Count == 0)
        {
#if (IncludeSample)
            string[] defaultMemberPerms = [Permissions.Products.View, Permissions.Notifications.View];
#else
            string[] defaultMemberPerms = [Permissions.Notifications.View];
#endif
            await _permissionService.UpdateRolePermissionsAsync("Member", defaultMemberPerms, cancellationToken);
        }
    }

    private async Task SeedDevelopmentDemoUsersAsync()
    {
        await EnsureUserInRoleAsync(
            email: "admin@localhost",
            password: "Admin123!",
            fullName: "System Administrator",
            role: "Admin");

        await EnsureUserInRoleAsync(
            email: "member@localhost",
            password: "Member123!",
            fullName: "Regular Member",
            role: "Member");
    }

    private async Task SeedConfiguredAdminAsync()
    {
        var adminEmail = _configuration["Seed:Admin:Email"];
        var adminPassword = _configuration["Seed:Admin:Password"];
        var adminFullName = _configuration["Seed:Admin:FullName"] ?? "System Administrator";

        if (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(adminPassword))
        {
            _logger.LogWarning(
                "Skipping initial admin user seeding in '{Environment}' because 'Seed:Admin:Email' and/or 'Seed:Admin:Password' are not configured.",
                _environment.EnvironmentName);
            return;
        }

        await EnsureUserInRoleAsync(adminEmail.Trim(), adminPassword, adminFullName, "Admin");
    }

    private async Task EnsureUserInRoleAsync(string email, string password, string fullName, string role)
    {
        if (await _userManager.FindByEmailAsync(email) != null)
        {
            return;
        }

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = fullName
        };

        var result = await _userManager.CreateAsync(user, password);
        if (result.Succeeded)
        {
            await _userManager.AddToRoleAsync(user, role);
            _logger.LogInformation("Seeded initial user '{Email}' with role '{Role}'.", email, role);
        }
        else
        {
            var errors = string.Join("; ", result.Errors.Select(e => e.Description));
            _logger.LogWarning("Failed to seed initial user '{Email}': {Errors}", email, errors);
        }
    }
}
