using BidaPlatform.Application.Services;
using MediatR;
using BidaPlatform.Application.Models.Venues.Common;
using BidaPlatform.Application.Models.Venues.RegisterVenue;
using BidaPlatform.Domain.Entities;
using BidaPlatform.Domain.Enums;
using BidaPlatform.Domain.Interfaces;
using BidaPlatform.Application.Interfaces;

namespace BidaPlatform.Application.UseCases.Venues.RegisterVenue;

public record RegisterVenueCommand(RegisterVenueRequest Request) : IRequest<VenueResponse>;

public class RegisterVenueHandler : IRequestHandler<RegisterVenueCommand, VenueResponse>
{
    private readonly AccountService _accounts;
    private readonly INotificationBroadcaster _notificationBroadcaster;

    public RegisterVenueHandler(AccountService accounts, INotificationBroadcaster notificationBroadcaster)
    {
        _accounts = accounts;
        _notificationBroadcaster = notificationBroadcaster;
    }

    public async Task<VenueResponse> Handle(RegisterVenueCommand request, CancellationToken ct)
    {
        var venue = new Venue
        {
            Id = Guid.NewGuid(),
            Name = request.Request.Name,
            Address = request.Request.Address,
            Phone = request.Request.Phone,
            OwnerName = request.Request.OwnerName,
            Status = VenueStatus.Pending,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        var manager = await _accounts.CreateWithNewVenueAsync(
            venue, request.Request.ManagerEmail, request.Request.ManagerFullName,
            $"Quán \"{venue.Name}\" đã được đăng ký và đang chờ SuperAdmin phê duyệt.", ct);

        await _notificationBroadcaster.BroadcastAsync("venue", "registered");

        return new VenueResponse
        {
            Id = venue.Id,
            Name = venue.Name,
            Address = venue.Address,
            Phone = venue.Phone,
            OwnerName = venue.OwnerName,
            Status = venue.Status.ToString(),
            IsActive = venue.IsActive,
            PrimaryManagerId = venue.PrimaryManagerId,
            PrimaryManagerName = manager.FullName,
            CreatedAt = venue.CreatedAt,
            UpdatedAt = venue.UpdatedAt
        };
    }
}
