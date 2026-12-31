using BidaPlatform.Application.Interfaces;
using BidaPlatform.Application.Services;
using BidaPlatform.Domain.Enums;
using BidaPlatform.Domain.Interfaces;
using MediatR;

namespace BidaPlatform.Application.UseCases.Users.CreateUser;

public class CreateUserHandler : IRequestHandler<CreateUserCommand>
{
    private readonly IUserRepository _userRepo;
    private readonly IVenueAccessChecker _venueAccessChecker;
    private readonly AccountService _accounts;
    private readonly INotificationBroadcaster _broadcaster;

    public CreateUserHandler(
        IUserRepository userRepo,
        IVenueAccessChecker venueAccessChecker,
        AccountService accounts,
        INotificationBroadcaster broadcaster)
    {
        _userRepo = userRepo;
        _venueAccessChecker = venueAccessChecker;
        _accounts = accounts;
        _broadcaster = broadcaster;
    }

    public async Task Handle(CreateUserCommand request, CancellationToken ct)
    {
        var creator = await _userRepo.GetByIdAsync(request.CreatorUserId, ct);
        var venueId = creator?.VenueId
            ?? throw new ForbiddenException("Chỉ Manager của quán mới được tạo tài khoản Staff");

        await _venueAccessChecker.EnsureCanManageVenueAsync(request.CreatorUserId, venueId, ct);

        await _accounts.CreateForVenueAsync(
            venueId, UserRole.Staff, request.Email, request.FullName,
            "Tài khoản nhân viên của bạn đã được tạo thành công.", ct);

        await _broadcaster.BroadcastAsync("user", "created", venueId);
    }
}
