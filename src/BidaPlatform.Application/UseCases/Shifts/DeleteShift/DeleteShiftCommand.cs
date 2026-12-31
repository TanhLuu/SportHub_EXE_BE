using BidaPlatform.Application.Interfaces;
using BidaPlatform.Domain.Interfaces;
using MediatR;

namespace BidaPlatform.Application.UseCases.Shifts.DeleteShift;

public record DeleteShiftCommand(Guid ActorUserId, Guid ShiftId) : IRequest<bool>;

public class DeleteShiftHandler : IRequestHandler<DeleteShiftCommand, bool>
{
    private readonly IWorkShiftRepository _workShiftRepository;
    private readonly IVenueAccessChecker _venueAccessChecker;
    private readonly INotificationBroadcaster _notificationBroadcaster;

    public DeleteShiftHandler(
        IWorkShiftRepository workShiftRepository,
        IVenueAccessChecker venueAccessChecker,
        INotificationBroadcaster notificationBroadcaster)
    {
        _workShiftRepository = workShiftRepository;
        _venueAccessChecker = venueAccessChecker;
        _notificationBroadcaster = notificationBroadcaster;
    }

    public async Task<bool> Handle(DeleteShiftCommand request, CancellationToken ct)
    {
        var shift = await _workShiftRepository.GetByIdAsync(request.ShiftId, ct)
            ?? throw new NotFoundException("Không tìm thấy ca làm");

        await _venueAccessChecker.EnsureCanManageVenueAsync(request.ActorUserId, shift.VenueId, ct);

        await _workShiftRepository.DeleteAsync(request.ShiftId, ct);
        await _workShiftRepository.SaveChangesAsync(ct);
        await _notificationBroadcaster.BroadcastAsync("shift", "deleted", shift.VenueId);

        return true;
    }
}
