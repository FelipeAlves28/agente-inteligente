using MeetingAgent.Domain.Identity;
using MeetingAgent.Infrastructure.Identity;
using MeetingAgent.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace MeetingAgent.Tests.Users.Fakes;

/// <summary>
/// Identity real sobre SQLite em memória, com as mesmas opções de senha/e-mail da produção
/// (<c>Infrastructure/DependencyInjection.cs</c>), para exercitar hash, papéis e security stamp.
/// </summary>
public sealed class IdentityTestHost : IDisposable
{
    private readonly SqliteConnection _connection;

    public IdentityTestHost(Action<IServiceCollection>? configure = null, bool createSchema = true)
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<AppDbContext>(options => options.UseSqlite(_connection));
        services
            .AddIdentity<ApplicationUser, IdentityRole>(options =>
            {
                options.Password.RequiredLength = 8;
                options.User.RequireUniqueEmail = true;
            })
            .AddEntityFrameworkStores<AppDbContext>()
            .AddClaimsPrincipalFactory<AdditionalUserClaimsPrincipalFactory>()
            .AddDefaultTokenProviders();

        configure?.Invoke(services);

        Provider = services.BuildServiceProvider();

        if (!createSchema)
            return;

        using var scope = Provider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        dbContext.Database.EnsureCreated();

        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        foreach (var role in Roles.All)
            roleManager.CreateAsync(new IdentityRole(role)).GetAwaiter().GetResult();
    }

    public ServiceProvider Provider { get; }

    /// <summary>Cria o usuário diretamente no Identity, sem passar pelo serviço sob teste.</summary>
    public async Task<ApplicationUser> AddUserAsync(
        string email,
        string role,
        string password = "Senha#Valida1",
        string fullName = "Usuário de Teste",
        bool isActive = true)
    {
        using var scope = Provider.CreateScope();
        var provider = scope.ServiceProvider;

        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = fullName,
            EmailConfirmed = true,
            IsActive = isActive
        };

        var created = await userManager.CreateAsync(user, password);
        Assert.True(created.Succeeded, string.Join(", ", created.Errors.Select(error => error.Description)));
        await userManager.AddToRoleAsync(user, role);

        return user;
    }

    public void Dispose()
    {
        Provider.Dispose();
        _connection.Dispose();
    }
}
