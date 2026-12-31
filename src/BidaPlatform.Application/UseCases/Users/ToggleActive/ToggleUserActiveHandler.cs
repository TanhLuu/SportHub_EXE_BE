using BidaPlatform.Application.Interfaces;
using BidaPlatform.Domain.Enums;
using BidaPlatform.Domain.Interfaces;
using MediatR;

namespace BidaPlatform.Application.UseCases.Users.ToggleActive;

public class ToggleUserActiveHandler : IRequestHandler<ToggleUserActiveCommand>
{
    private readonly IUserRepository _userRepo;
    private readonly IVenueAccessChecker _venueAccessChecker;
    private readonly INotificationBroadcaster _broadcaster;

    public ToggleUserActiveHandler(
        IUserRepository userRepo,
        IVenueAccessChecker venueAccessChecker,
        INotificationBroadcaster broadcaster)
    {
        _userRepo = userRepo;
        _venueAccessChecker = venueAccessChecker;
        _broadcaster = broadcaster;
    }

    public async Task Handle(ToggleUserActiveCommand request, CancellationToken ct)
    {
        var target = await _userRepo.GetByIdAsync(request.TargetUserId, ct)
            ?? throw new NotFoundException("Không tìm thấy người dùng");

        // Managers lock their staff; managers themselves are locked by a SuperAdmin.
        if (target.Role == nameof(UserRole.Staff) && target.VenueId.HasValue)
            await _venueAccessChecker.EnsureCanManageVenueAsync(request.RequesterId, target.VenueId.Value, ct);
        else
            await _venueAccessChecker.EnsureSuperAdminAsync(request.RequesterId, ct);

        if (target.Role == nameof(UserRole.SuperAdmin))
            throw new ConflictException("Không thể thay đổi trạng thái SuperAdmin");

        target.IsActive = request.IsActive;
        target.UpdatedAt = DateTime.UtcNow;
        await _userRepo.SaveChangesAsync(ct);

        await _broadcaster.BroadcastAsync("user", "updated", target.VenueId);
    }
}
