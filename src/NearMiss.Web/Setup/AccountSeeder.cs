using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NearMiss.Application.Users;
using NearMiss.Infrastructure.Identity;
using NearMiss.Infrastructure.Tenancy;

namespace NearMiss.Web.Setup;

/// <summary>Creates the first accounts on an empty database: a configured admin, or the demo people.</summary>
public sealed class AccountSeeder(UserManager<AppUser> users, IOptions<InitialAdminOptions> admin, ILogger<AccountSeeder> logger)
{
    public static readonly IReadOnlyList<(string Email, string Name, Role Role)> DemoPeople =
    [
        ("ada@nearmiss.demo", "Ada Admin", Role.Admin),
        ("sam@nearmiss.demo", "Sam Supervisor", Role.Supervisor),
        ("sofia@nearmiss.demo", "Sofia Supervisor", Role.Supervisor),
        ("rita@nearmiss.demo", "Rita Reporter", Role.Reporter),
        ("walter@nearmiss.demo", "Walter Worker", Role.Reporter),
    ];

    private readonly UserManager<AppUser> _users = users;
    private readonly InitialAdminOptions _admin = admin.Value;
    private readonly ILogger<AccountSeeder> _logger = logger;

    public Task<bool> AnyAccountAsync() => _users.Users.AnyAsync();

    /// <summary>Creates the admin from configuration (Admin:Email, Admin:Password) when there is no account yet.</summary>
    public async Task SeedInitialAdminAsync()
    {
        if (string.IsNullOrWhiteSpace(_admin.Email) || string.IsNullOrWhiteSpace(_admin.Password) || await AnyAccountAsync())
        {
            return;
        }

        await CreateAsync(_admin.Email, _admin.Name, Role.Admin, _admin.Password, Workspace.DefaultId);
        _logger.LogInformation("Created the initial admin account {Email}", _admin.Email);
    }

    /// <summary>The one-click people of the shared sample space.</summary>
    public async Task<IReadOnlyList<AppUser>> CreateSamplePeopleAsync(string password)
    {
        var created = new List<AppUser>();
        foreach (var (email, name, role) in DemoPeople)
        {
            created.Add(await CreateAsync(email, name, role, password, Workspace.SampleId));
        }

        return created;
    }

    /// <summary>A colleague in a test space; it has no password, so nobody can sign in as it.</summary>
    public Task<AppUser> CreateColleagueAsync(string email, string name, Role role, Guid workspace) =>
        CreateAsync(email, name, role, null, workspace);

    private async Task<AppUser> CreateAsync(string email, string name, Role role, string? password, Guid workspace)
    {
        var user = new AppUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            DisplayName = name,
            Role = role,
            WorkspaceId = workspace,
        };
        var result = password is null ? await _users.CreateAsync(user) : await _users.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            throw new InvalidOperationException(
                $"Could not create {email}: {string.Join(' ', result.Errors.Select(e => e.Description))}");
        }

        return user;
    }
}
