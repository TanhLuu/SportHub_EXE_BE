using System.Net.Http.Headers;
using System.Net.Http.Json;
using BidaPlatform.Domain.Entities;
using BidaPlatform.Domain.Enums;
using BidaPlatform.Domain.Interfaces;
using BidaPlatform.Infrastructure.Identity;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;
using Xunit;

namespace BidaPlatform.IntegrationTests;

/// <summary>Runs the real API against a throwaway PostgreSQL container.</summary>
public class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string AdminEmail = "root@test.local";
    public const string Password = "Test-password-123";

    private readonly PostgreSqlContainer _postgres =
        new PostgreSqlBuilder("postgres:16-alpine").Build();

    public FakeEmailService Emails { get; } = new();

    public Task InitializeAsync() => _postgres.StartAsync();

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:DefaultConnection", _postgres.GetConnectionString());
        builder.UseSetting("Security:EncryptionKey", Convert.ToBase64String(new byte[32]));
        builder.UseSetting("Jwt:SecretKey", "integration-tests-only-0123456789abcdef");
        builder.UseSetting("SeedAdmin:Email", AdminEmail);
        builder.UseSetting("SeedAdmin:Password", Password);
        builder.UseSetting("DemoData:Enabled", "false");
        builder.UseSetting("IoT:Enabled", "false");
        builder.UseSetting("RateLimiting:AuthPerMinute", "1000");

        builder.ConfigureTestServices(services => services.AddSingleton<IEmailService>(Emails));
    }

    public async Task<T> QueryAsync<T>(Func<AppDbContext, Task<T>> query)
    {
        using var scope = Services.CreateScope();
        return await query(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    public Task<TestUser> LoginAsAdminAsync() => LoginAsync(AdminEmail);

    public async Task<TestUser> LoginAsync(string email, string password = Password)
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new { email, password });
        response.EnsureSuccessStatusCode();

        var tokens = (await response.Content.ReadFromJsonAsync<Tokens>())!;
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", tokens.AccessToken);

        var profile = (await client.GetFromJsonAsync<Profile>("/api/users/me"))!;
        return new TestUser(profile.Id, email, client, tokens);
    }

    /// <summary>An approved venue with a manager, one staff member, one table, and its device.</summary>
    public async Task<TestVenue> CreateVenueAsync()
    {
        var venue = new Venue
        {
            Id = Guid.NewGuid(),
            Name = "Venue",
            Status = VenueStatus.Approved,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        var manager = NewUser(venue.Id, UserRole.Manager);
        var staff = NewUser(venue.Id, UserRole.Staff);
        var table = new BilliardTable
        {
            Id = Guid.NewGuid(),
            VenueId = venue.Id,
            Name = "Table 1",
            PricePerHour = 60_000,
            Status = BilliardTableStatus.Available,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await QueryAsync(async db =>
        {
            db.Venues.Add(venue);
            db.Users.AddRange(manager, staff);
            db.BilliardTables.Add(table);
            db.IoTDevices.Add(new IoTDevice
            {
                Id = Guid.NewGuid(),
                VenueId = venue.Id,
                TableId = table.Id,
                IpAddress = "192.168.1.10",
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
            venue.PrimaryManagerId = manager.Id;
            return await db.SaveChangesAsync();
        });

        return new TestVenue(
            venue.Id, table.Id, await LoginAsync(manager.Email), await LoginAsync(staff.Email));
    }

    private static User NewUser(Guid venueId, UserRole role) => new()
    {
        Id = Guid.NewGuid(),
        VenueId = venueId,
        Email = $"{Guid.NewGuid():N}@test.local",
        FullName = $"Test {role}",
        Password = BCrypt.Net.BCrypt.HashPassword(Password, workFactor: 4),
        Role = role.ToString(),
        IsActive = true,
        CreatedAt = DateTime.UtcNow,
        UpdatedAt = DateTime.UtcNow
    };

    private record Profile(Guid Id);
}

public record Tokens(string AccessToken, string RefreshToken);

public record TestUser(Guid Id, string Email, HttpClient Client, Tokens Tokens);

public record TestVenue(Guid Id, Guid TableId, TestUser Manager, TestUser Staff);

public class FakeEmailService : IEmailService
{
    public bool Fail { get; set; }
    public List<(string To, string Body)> Sent { get; } = new();

    public Task SendAsync(string to, string subject, string body)
    {
        if (Fail)
            throw new InvalidOperationException("SMTP is down");

        Sent.Add((to, body));
        return Task.CompletedTask;
    }
}
