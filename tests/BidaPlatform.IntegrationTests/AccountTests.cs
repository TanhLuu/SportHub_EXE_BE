using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using BidaPlatform.Infrastructure.Seed;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace BidaPlatform.IntegrationTests;

public class AccountTests(ApiFactory api) : IClassFixture<ApiFactory>
{
    private const string NewPassword = "Another-password-456!";

    [Fact]
    public async Task A_registered_venue_works_only_after_approval()
    {
        var email = NewEmail();
        var registered = await api.CreateClient().PostAsJsonAsync("/api/venues/register", NewVenue(email));
        Assert.Equal(HttpStatusCode.Created, registered.StatusCode);
        var venueId = (await registered.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var manager = await api.LoginAsync(email, SentPassword(email));
        Task<HttpResponseMessage> ReadTables() => manager.Client.GetAsync($"/api/tables?venueId={venueId}");
        Assert.Equal(HttpStatusCode.Forbidden, (await ReadTables()).StatusCode);

        var admin = await api.LoginAsAdminAsync();
        (await admin.Client.PatchAsync($"/api/venues/{venueId}/approve", null)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.OK, (await ReadTables()).StatusCode);

        var detail = await admin.Client.GetFromJsonAsync<JsonElement>($"/api/venues/{venueId}");
        Assert.Equal("New Manager", detail.GetProperty("primaryManagerName").GetString());

        (await admin.Client.PatchAsync($"/api/venues/{venueId}/active?isActive=false", null)).EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.Forbidden, (await ReadTables()).StatusCode);
    }

    [Fact]
    public async Task Registration_can_be_repeated_after_the_email_failed()
    {
        var client = api.CreateClient();
        var request = NewVenue(NewEmail());

        api.Emails.Fail = true;
        try
        {
            var failed = await client.PostAsJsonAsync("/api/venues/register", request);
            Assert.Equal(HttpStatusCode.ServiceUnavailable, failed.StatusCode);
        }
        finally
        {
            api.Emails.Fail = false;
        }

        Assert.Equal(HttpStatusCode.Created, (await client.PostAsJsonAsync("/api/venues/register", request)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await client.PostAsJsonAsync("/api/venues/register", request)).StatusCode);
    }

    [Fact]
    public async Task Created_managers_and_staff_can_sign_in()
    {
        var venue = await api.CreateVenueAsync();
        var admin = await api.LoginAsAdminAsync();
        var managerEmail = NewEmail();
        var staffEmail = NewEmail();

        (await admin.Client.PostAsJsonAsync("/api/users/create-manager",
            new { email = managerEmail, fullName = "Second Manager", venueId = venue.Id })).EnsureSuccessStatusCode();
        (await venue.Manager.Client.PostAsJsonAsync("/api/users/create-staff",
            new { email = staffEmail, fullName = "New Staff" })).EnsureSuccessStatusCode();

        await api.LoginAsync(managerEmail, SentPassword(managerEmail));
        var staff = await api.LoginAsync(staffEmail, SentPassword(staffEmail));
        Assert.Equal(HttpStatusCode.OK, (await staff.Client.GetAsync($"/api/tables?venueId={venue.Id}")).StatusCode);
    }

    [Fact]
    public async Task A_locked_account_stops_working_and_can_be_unlocked()
    {
        var venue = await api.CreateVenueAsync();
        Task<HttpResponseMessage> SetActive(bool isActive) => venue.Manager.Client.PatchAsync(
            $"/api/users/{venue.Staff.Id}/active?isActive={isActive}", null);

        Assert.Equal(HttpStatusCode.NoContent, (await SetActive(false)).StatusCode);

        // The access token issued before is still valid, but the account is checked on every request.
        Assert.Equal(HttpStatusCode.Forbidden,
            (await venue.Staff.Client.GetAsync($"/api/tables?venueId={venue.Id}")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(venue.Staff.Tokens.RefreshToken)).StatusCode);

        // The manager still sees the locked account and can unlock it.
        Assert.Contains(venue.Staff.Email, await venue.Manager.Client.GetStringAsync("/api/users"));
        Assert.Equal(HttpStatusCode.NoContent, (await SetActive(true)).StatusCode);
        await api.LoginAsync(venue.Staff.Email);
    }

    [Fact]
    public async Task Names_and_emails_are_encrypted_and_survive_a_profile_change()
    {
        var staff = (await api.CreateVenueAsync()).Staff;

        (await staff.Client.PutAsJsonAsync("/api/users/profile", new { fullName = "Renamed" })).EnsureSuccessStatusCode();

        var again = await api.LoginAsync(staff.Email);
        Assert.Contains("Renamed", await again.Client.GetStringAsync("/api/users/me"));

        var raw = await api.QueryAsync(db => db.Database
            .SqlQuery<string>($"""SELECT "Email" || ' ' || "FullName" AS "Value" FROM users WHERE "Id" = {staff.Id}""")
            .SingleAsync());
        Assert.DoesNotContain("Renamed", raw);
        Assert.DoesNotContain("test.local", raw);
    }

    [Fact]
    public async Task Refresh_tokens_are_hashed_rotated_and_cannot_reset_a_password()
    {
        var staff = (await api.CreateVenueAsync()).Staff;
        var token = staff.Tokens.RefreshToken;

        Assert.False(await api.QueryAsync(db => db.AuthTokens.AnyAsync(x =>
            x.RefreshToken == token || x.AccessToken == staff.Tokens.AccessToken)));
        Assert.Equal(HttpStatusCode.BadRequest, (await ResetAsync(token)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await RefreshAsync(token)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(token)).StatusCode);
    }

    [Fact]
    public async Task Resetting_or_changing_a_password_ends_every_session()
    {
        var staff = (await api.CreateVenueAsync()).Staff;
        (await staff.Client.PostAsJsonAsync("/api/auth/forgot-password", new { email = staff.Email }))
            .EnsureSuccessStatusCode();
        var body = api.Emails.Sent.Last(x => x.To == staff.Email).Body;
        var token = Uri.UnescapeDataString(Regex.Match(body, @"token=(\S+)").Groups[1].Value);

        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(token)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await ResetAsync(token)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await ResetAsync(token)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(staff.Tokens.RefreshToken)).StatusCode);

        var again = await api.LoginAsync(staff.Email, NewPassword);
        var changed = await again.Client.PostAsJsonAsync("/api/auth/change-password",
            new { currentPassword = NewPassword, newPassword = "Third-password-789!" });
        Assert.Equal(HttpStatusCode.NoContent, changed.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await RefreshAsync(again.Tokens.RefreshToken)).StatusCode);
        await api.LoginAsync(staff.Email, "Third-password-789!");
    }

    [Fact]
    public async Task Forgot_password_answers_the_same_for_unknown_emails_and_smtp_failures()
    {
        var staff = (await api.CreateVenueAsync()).Staff;
        Task<HttpResponseMessage> Forgot(string email) =>
            api.CreateClient().PostAsJsonAsync("/api/auth/forgot-password", new { email });
        var unknown = await Forgot("nobody@test.local");

        api.Emails.Fail = true;
        try
        {
            var known = await Forgot(staff.Email);
            Assert.Equal(unknown.StatusCode, known.StatusCode);
            Assert.Equal(await unknown.Content.ReadAsStringAsync(), await known.Content.ReadAsStringAsync());
        }
        finally
        {
            api.Emails.Fail = false;
        }
    }

    [Fact]
    public async Task Starting_again_never_removes_data()
    {
        var venue = await api.CreateVenueAsync();

        await api.QueryAsync(async db =>
        {
            await DbSeeder.SeedSuperAdminAsync(db, "second@test.local", NewPassword, NullLogger.Instance);
            await DbSeeder.SeedDemoDataAsync(db, NewPassword, NullLogger.Instance);
            return true;
        });

        await api.LoginAsync(venue.Staff.Email);
        Assert.False(await api.QueryAsync(db => db.Users.AnyAsync(x =>
            x.Email == "second@test.local" || x.Email == "manager1@demo.local")));
    }

    private static string NewEmail() => $"{Guid.NewGuid():N}@test.local";

    private static object NewVenue(string email) => new
    {
        name = "New venue",
        ownerName = "Owner",
        managerEmail = email,
        managerFullName = "New Manager"
    };

    private string SentPassword(string email)
        => Regex.Match(api.Emails.Sent.Last(x => x.To == email).Body, @"Mật khẩu tạm thời: (\S+)").Groups[1].Value;

    private Task<HttpResponseMessage> RefreshAsync(string refreshToken)
        => api.CreateClient().PostAsJsonAsync("/api/auth/refresh-token", new { refreshToken });

    private Task<HttpResponseMessage> ResetAsync(string token)
        => api.CreateClient().PostAsJsonAsync("/api/auth/reset-password", new { token, newPassword = NewPassword });
}
