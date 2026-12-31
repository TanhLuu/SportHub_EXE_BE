using BidaPlatform.Application.Common.Errors;
using BidaPlatform.Application.Interfaces;
using BidaPlatform.Domain.Entities;
using BidaPlatform.Domain.Enums;
using BidaPlatform.Domain.Interfaces;

namespace BidaPlatform.Infrastructure.Security;

public class VenueAccessChecker : IVenueAccessChecker
{
    private readonly IUserRepository _userRepository;
    private readonly IVenueRepository _venueRepository;

    public VenueAccessChecker(IUserRepository userRepository, IVenueRepository venueRepository)
    {
        _userRepository = userRepository;
        _venueRepository = venueRepository;
    }

    public async Task EnsureCanAccessVenueAsync(Guid actorUserId, Guid venueId, CancellationToken ct = default)
    {
        var actor = await GetActiveUserAsync(actorUserId, ct);
        await EnsureBelongsToVenueAsync(actor, venueId, ct);
    }

    public async Task EnsureCanManageVenueAsync(Guid actorUserId, Guid venueId, CancellationToken ct = default)
    {
        var actor = await GetActiveUserAsync(actorUserId, ct);

        if (actor.Role is not (nameof(UserRole.SuperAdmin) or nameof(UserRole.Manager)))
            throw new ForbiddenException("Chỉ Manager hoặc SuperAdmin mới được quản lý quán");

        await EnsureBelongsToVenueAsync(actor, venueId, ct);
    }

    public async Task EnsureSuperAdminAsync(Guid actorUserId, CancellationToken ct = default)
    {
        var actor = await GetActiveUserAsync(actorUserId, ct);

        if (actor.Role != nameof(UserRole.SuperAdmin))
            throw new ForbiddenException("Chỉ SuperAdmin mới được xem dữ liệu toàn hệ thống");
    }

    private async Task<User> GetActiveUserAsync(Guid userId, CancellationToken ct)
    {
        var user = await _userRepository.GetByIdAsync(userId, ct);

        if (user is null || !user.IsActive)
            throw new ForbiddenException("Tài khoản không tồn tại hoặc đã bị khóa");

        return user;
    }

    private async Task EnsureBelongsToVenueAsync(User actor, Guid venueId, CancellationToken ct)
    {
        if (actor.Role == nameof(UserRole.SuperAdmin))
            return;

        if (actor.VenueId != venueId)
            throw new ForbiddenException("Bạn không thể truy cập dữ liệu của quán khác");

        var venue = await _venueRepository.GetByIdAsync(venueId, ct)
            ?? throw new NotFoundException("Không tìm thấy quán");

        if (venue.Status != VenueStatus.Approved)
            throw new ForbiddenException("Quán chưa được phê duyệt. Vui lòng chờ Admin duyệt.");

        if (!venue.IsActive)
            throw new ForbiddenException("Quán đang tạm ngưng hoạt động");
    }
}
