using BidaPlatform.Application.Services;
using BidaPlatform.Domain.Entities;
using BidaPlatform.Domain.Enums;
using MediatR;

namespace BidaPlatform.Application.UseCases.Users.CreateManager;

public class CreateManagerWithVenueHandler : IRequestHandler<CreateManagerWithVenueCommand>
{
    private readonly AccountService _accounts;

    public CreateManagerWithVenueHandler(AccountService accounts) => _accounts = accounts;

    public async Task Handle(CreateManagerWithVenueCommand request, CancellationToken ct)
    {
        var venue = new Venue
        {
            Id = Guid.NewGuid(),
            Name = request.VenueName,
            Address = request.Address,
            Phone = request.Phone,
            OwnerName = request.OwnerName,
            Status = VenueStatus.Pending,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _accounts.CreateWithNewVenueAsync(
            venue, request.Email, request.FullName,
            $"Tài khoản Manager và quán \"{venue.Name}\" đã được tạo thành công.", ct);
    }
}
