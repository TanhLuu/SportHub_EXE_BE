using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BidaPlatform.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BidaPlatform.IntegrationTests;

public class TableSessionTests(ApiFactory api) : IClassFixture<ApiFactory>
{
    [Fact]
    public async Task Concurrent_start_and_stop_requests_count_once()
    {
        var venue = await api.CreateVenueAsync();
        var client = venue.Staff.Client;

        var starts = await Task.WhenAll(Enumerable.Range(0, 6)
            .Select(_ => client.PostAsync($"/api/tables/{venue.TableId}/start", null)));
        AssertOneSucceeded(starts);
        Assert.Equal(1, await api.QueryAsync(db => db.BilliardSessions.CountAsync(x => x.TableId == venue.TableId)));

        var stops = await Task.WhenAll(Enumerable.Range(0, 6)
            .Select(_ => client.PostAsJsonAsync($"/api/tables/{venue.TableId}/stop", new { })));
        AssertOneSucceeded(stops);

        var table = await api.QueryAsync(db => db.BilliardTables.SingleAsync(x => x.Id == venue.TableId));
        Assert.Equal(BilliardTableStatus.Available, table.Status);
    }

    [Fact]
    public async Task The_bill_is_charged_by_the_minute()
    {
        var venue = await api.CreateVenueAsync();
        (await venue.Staff.Client.PostAsync($"/api/tables/{venue.TableId}/start", null)).EnsureSuccessStatusCode();
        await api.QueryAsync(db => db.BilliardSessions
            .Where(x => x.TableId == venue.TableId)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.StartTime, DateTime.UtcNow.AddMinutes(-89.5))));

        var response = await venue.Staff.Client.PostAsJsonAsync(
            $"/api/tables/{venue.TableId}/stop", new { paymentMethod = "Cash" });

        var bill = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(90, bill.GetProperty("durationMinutes").GetInt32());
        Assert.Equal(90_000, bill.GetProperty("totalPrice").GetDecimal());
        Assert.Equal("Paid", bill.GetProperty("paymentStatus").GetString());
    }

    [Fact]
    public async Task A_running_session_cannot_be_marked_as_paid()
    {
        var venue = await api.CreateVenueAsync();
        (await venue.Staff.Client.PostAsync($"/api/tables/{venue.TableId}/start", null)).EnsureSuccessStatusCode();
        var sessionId = await api.QueryAsync(db =>
            db.BilliardSessions.Where(x => x.TableId == venue.TableId).Select(x => x.Id).SingleAsync());

        var response = await venue.Staff.Client.PatchAsJsonAsync(
            $"/api/tables/sessions/{sessionId}/payment", new { markAsPaid = true });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Theory]
    [InlineData("192.168.1.20", true)]
    [InlineData("10.0.0.5", true)]
    [InlineData("127.0.0.1", false)]
    [InlineData("169.254.169.254", false)]
    [InlineData("8.8.8.8", false)]
    [InlineData("db", false)]
    [InlineData("192.168.1.20/admin?", false)]
    public async Task Devices_must_have_a_lan_address(string deviceIpAddress, bool accepted)
    {
        var venue = await api.CreateVenueAsync();

        var created = await venue.Manager.Client.PostAsJsonAsync(
            $"/api/tables?venueId={venue.Id}",
            new { name = "New", type = "VIP", pricePerHour = 1000, deviceIpAddress });
        var updated = await venue.Manager.Client.PutAsJsonAsync(
            $"/api/tables/{venue.TableId}", new { deviceIpAddress });

        Assert.Equal(accepted ? HttpStatusCode.Created : HttpStatusCode.BadRequest, created.StatusCode);
        Assert.Equal(accepted ? HttpStatusCode.NoContent : HttpStatusCode.BadRequest, updated.StatusCode);
    }

    private static void AssertOneSucceeded(HttpResponseMessage[] responses)
    {
        Assert.Single(responses, x => x.IsSuccessStatusCode);
        Assert.All(responses.Where(x => !x.IsSuccessStatusCode),
            x => Assert.Equal(HttpStatusCode.Conflict, x.StatusCode));
    }
}
