using BidaPlatform.Application.Services;
using BidaPlatform.Domain.Enums;
using BidaPlatform.Domain.Interfaces;
using MediatR;

namespace BidaPlatform.Application.UseCases.Users.CreateManager;

public class CreateManagerHandler : IRequestHandler<CreateManagerCommand>
{
    private readonly IVenueRepository _venueRepo;
    private readonly AccountService _accounts;

    public CreateManagerHandler(IVenueRepository venueRepo, AccountService accounts)
    {
        _venueRepo = venueRepo;
        _accounts = accounts;
    }

    public async Task Handle(CreateManagerCommand request, CancellationToken ct)
    {
        var venue = await _venueRepo.GetByIdAsync(request.VenueId, ct)
            ?? throw new NotFoundException("Không tìm thấy quán");

        await _accounts.CreateForVenueAsync(
            venue.Id, UserRole.Manager, request.Email, request.FullName,
            $"Tài khoản Manager của quán \"{venue.Name}\" đã được tạo thành công.", ct);
    }
}
