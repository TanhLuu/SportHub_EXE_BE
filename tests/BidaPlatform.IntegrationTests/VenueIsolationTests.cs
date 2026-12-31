using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BidaPlatform.Domain.Entities;
using BidaPlatform.Domain.Enums;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BidaPlatform.IntegrationTests;

public class VenueIsolationTests(ApiFactory api) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task A_manager_cannot_touch_the_tables_of_another_venue()
    {
        var mine = await api.CreateVenueAsync();
        var other = await api.CreateVenueAsync();
        var client = mine.Manager.Client;
        var newTable = new { name = "X", type = "VIP", pricePerHour = 1 };

        // Both the other venue's id and the manager's own id must not help.
        foreach (var venueId in new[] { other.Id, mine.Id })
        {
            await Forbidden(client.PutAsJsonAsync($"/api/tables/{other.TableId}?venueId={venueId}", new { name = "X" }));
            await Forbidden(client.DeleteAsync($"/api/tables/{other.TableId}?venueId={venueId}"));
            await Forbidden(client.PatchAsync($"/api/tables/{other.TableId}/restore?venueId={venueId}", null));
            await Forbidden(client.PostAsync($"/api/tables/{other.TableId}/start?venueId={venueId}", null));
            await Forbidden(client.PostAsJsonAsync($"/api/tables/{other.TableId}/stop?venueId={venueId}", new { }));
            await Forbidden(client.GetAsync($"/api/tables/{other.TableId}/sessions?venueId={venueId}"));
        }

        await Forbidden(client.PostAsJsonAsync($"/api/tables?venueId={other.Id}", newTable));
        await Forbidden(client.GetAsync($"/api/tables?venueId={other.Id}"));
        await Forbidden(client.GetAsync($"/api/tables/sessions?venueId={other.Id}"));
        await Forbidden(client.PostAsync($"/api/tables/{other.TableId}/device/ping", null));

        var table = await api.QueryAsync(db => db.BilliardTables.SingleAsync(x => x.VenueId == other.Id));
        Assert.Equal("Table 1", table.Name);
        Assert.True(table.IsActive);
    }

    [Fact]
    public async Task Sessions_and_payments_stay_inside_the_venue()
    {
        var mine = await api.CreateVenueAsync();
        var other = await api.CreateVenueAsync();
        await PlayAsync(mine);
        var otherSession = await PlayAsync(other);

        var visible = await mine.Staff.Client.GetFromJsonAsync<JsonElement[]>($"/api/tables/sessions?venueId={mine.Id}");
        Assert.Single(visible!);

        await Forbidden(mine.Staff.Client.PatchAsJsonAsync(
            $"/api/tables/sessions/{otherSession}/payment", new { markAsPaid = true }));
        Assert.Null(await api.QueryAsync(async db => (await db.BilliardSessions.FindAsync(otherSession))!.PaymentStatus));
    }

    [Fact]
    public async Task Revenue_and_dashboard_without_a_venue_id_cover_only_the_own_venue()
    {
        var mine = await api.CreateVenueAsync();
        var other = await api.CreateVenueAsync();
        await AddPaidSessionAsync(mine, 100);
        await AddPaidSessionAsync(other, 7000);

        async Task<decimal> Total(string url) =>
            (await mine.Staff.Client.GetFromJsonAsync<JsonElement>(url)).GetProperty("totalRevenue").GetDecimal();

        Assert.Equal(100, await Total("/api/revenue?period=year"));
        Assert.Equal(100, await Total($"/api/revenue?period=year&venueId={other.Id}"));
        Assert.Equal(100, await Total("/api/dashboard"));

        var admin = await api.LoginAsAdminAsync();
        var system = await admin.Client.GetFromJsonAsync<JsonElement>("/api/dashboard");
        Assert.True(system.GetProperty("totalRevenue").GetDecimal() >= 7100);
    }

    [Fact]
    public async Task Shifts_stay_inside_the_venue_and_belong_to_one_person()
    {
        var mine = await api.CreateVenueAsync();
        var other = await api.CreateVenueAsync();
        var shift = await CreateShiftAsync(other, other.Staff.Id);
        var shiftId = shift.GetProperty("id").GetGuid();

        await Forbidden(mine.Manager.Client.GetAsync($"/api/shifts/{shiftId}"));
        await Forbidden(mine.Manager.Client.DeleteAsync($"/api/shifts/{shiftId}"));
        await Forbidden(mine.Manager.Client.GetAsync($"/api/shifts/venues/{other.Id}"));
        await Forbidden(mine.Staff.Client.PatchAsync($"/api/shifts/{shiftId}/check-in", null));
        Assert.Empty((await mine.Staff.Client.GetFromJsonAsync<JsonElement[]>("/api/shifts/my-shifts"))!);

        // Staff of another venue cannot be scheduled.
        var foreignStaff = await mine.Manager.Client.PostAsJsonAsync("/api/shifts", NewShift(other.Staff.Id));
        Assert.Equal(HttpStatusCode.BadRequest, foreignStaff.StatusCode);

        var own = Assert.Single((await other.Staff.Client.GetFromJsonAsync<JsonElement[]>("/api/shifts/my-shifts"))!);
        Assert.Equal("Test Staff", own.GetProperty("staffUserName").GetString());

        var checkIn = $"/api/shifts/{shiftId}/check-in";
        Assert.Equal(HttpStatusCode.OK, (await other.Staff.Client.PatchAsync(checkIn, null)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await other.Staff.Client.PatchAsync(checkIn, null)).StatusCode);
    }

    [Fact]
    public async Task Shift_hours_are_entered_in_vietnam_time()
    {
        var venue = await api.CreateVenueAsync();

        var shift = await CreateShiftAsync(venue, venue.Staff.Id);

        Assert.Equal(new DateTime(2030, 1, 15, 1, 0, 0), shift.GetProperty("startTime").GetDateTime());
        Assert.Equal(new DateTime(2030, 1, 15, 5, 30, 0), shift.GetProperty("endTime").GetDateTime());
    }

    [Fact]
    public async Task A_manager_cannot_lock_accounts_of_another_venue()
    {
        var mine = await api.CreateVenueAsync();
        var other = await api.CreateVenueAsync();

        await Forbidden(mine.Manager.Client.PatchAsync($"/api/users/{other.Staff.Id}/active?isActive=false", null));
        await Forbidden(mine.Manager.Client.PatchAsync($"/api/users/{other.Manager.Id}/active?isActive=false", null));
    }

    [Fact]
    public async Task Live_updates_need_a_token_and_reach_only_the_own_venue()
    {
        var mine = await api.CreateVenueAsync();
        var other = await api.CreateVenueAsync();

        var anonymous = await api.CreateClient().PostAsync("/hubs/tables/negotiate?negotiateVersion=1", null);
        Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);

        // Messages keep arriving while the list is checked below.
        var received = new ConcurrentQueue<Guid>();
        var ownUpdate = new TaskCompletionSource();
        await using var connection = new HubConnectionBuilder()
            // The query string asks for the other venue, as an attacker would.
            .WithUrl(new Uri(api.Server.BaseAddress, $"hubs/tables?venueId={other.Id}"), options =>
            {
                options.HttpMessageHandlerFactory = _ => api.Server.CreateHandler();
                options.Transports = HttpTransportType.LongPolling;
                options.AccessTokenProvider = () => Task.FromResult<string?>(mine.Staff.Tokens.AccessToken);
            })
            .Build();
        connection.On<JsonElement>("TableStatusChanged", message =>
        {
            var venueId = message.GetProperty("venueId").GetGuid();
            received.Enqueue(venueId);
            if (venueId == mine.Id)
                ownUpdate.TrySetResult();
        });
        await connection.StartAsync();

        await PlayAsync(other);
        await PlayAsync(mine);
        await ownUpdate.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.All(received, x => Assert.Equal(mine.Id, x));
    }

    private static async Task Forbidden(Task<HttpResponseMessage> request)
        => Assert.Equal(HttpStatusCode.Forbidden, (await request).StatusCode);

    private static object NewShift(Guid staffId) => new
    {
        name = "Morning",
        staffUserId = staffId,
        shiftDate = "2030-01-15",
        startTime = "08:00",
        endTime = "12:30"
    };

    private static async Task<JsonElement> CreateShiftAsync(TestVenue venue, Guid staffId)
    {
        var response = await venue.Manager.Client.PostAsJsonAsync("/api/shifts", NewShift(staffId));
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static async Task<Guid> PlayAsync(TestVenue venue)
    {
        (await venue.Staff.Client.PostAsync($"/api/tables/{venue.TableId}/start", null)).EnsureSuccessStatusCode();
        var stopped = await venue.Staff.Client.PostAsJsonAsync($"/api/tables/{venue.TableId}/stop", new { });
        stopped.EnsureSuccessStatusCode();
        return (await stopped.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    private Task AddPaidSessionAsync(TestVenue venue, decimal price) => api.QueryAsync(async db =>
    {
        db.BilliardSessions.Add(new BilliardSession
        {
            Id = Guid.NewGuid(),
            VenueId = venue.Id,
            TableId = venue.TableId,
            StartedByUserId = venue.Staff.Id,
            StartTime = DateTime.UtcNow,
            EndTime = DateTime.UtcNow,
            TotalPrice = price,
            Status = BilliardSessionStatus.Completed,
            PaymentMethod = BilliardPaymentMethod.Cash,
            PaymentStatus = BilliardPaymentStatus.Paid,
            CreatedAt = DateTime.UtcNow
        });
        return await db.SaveChangesAsync();
    });
}
