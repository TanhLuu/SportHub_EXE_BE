using System.Security.Claims;
using BidaPlatform.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace BidaPlatform.Presentation.Hubs;

/// <summary>
/// Puts each connection in the group of its own venue. The venue comes from the access token,
/// so a client cannot listen to another venue.
/// </summary>
[Authorize]
public abstract class VenueHub : Hub
{
    public const string SuperAdminGroup = "super-admins";

    public static string VenueGroup(Guid venueId) => $"venue:{venueId}";

    public override async Task OnConnectedAsync()
    {
        if (Guid.TryParse(Context.User?.FindFirstValue("venueId"), out var venueId))
            await Groups.AddToGroupAsync(Context.ConnectionId, VenueGroup(venueId));

        if (Context.User?.IsInRole(nameof(UserRole.SuperAdmin)) == true)
            await Groups.AddToGroupAsync(Context.ConnectionId, SuperAdminGroup);

        await base.OnConnectedAsync();
    }
}
