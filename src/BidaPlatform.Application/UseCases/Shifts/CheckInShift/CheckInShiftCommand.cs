using BidaPlatform.Application.Interfaces;
using BidaPlatform.Application.Models.Shifts.Common;
using BidaPlatform.Domain.Interfaces;
using MediatR;

namespace BidaPlatform.Application.UseCases.Shifts.CheckInShift;

public record CheckInShiftCommand(Guid ActorUserId, Guid ShiftId) : IRequest<ShiftResponse>;

public class CheckInShiftHandler : IRequestHandler<CheckInShiftCommand, ShiftResponse>
{
    private readonly IWorkShiftRepository _workShiftRepository;
    private readonly IVenueAccessChecker _venueAccessChecker;

    public CheckInShiftHandler(IWorkShiftRepository workShiftRepository, IVenueAccessChecker venueAccessChecker)
    {
        _workShiftRepository = workShiftRepository;
        _venueAccessChecker = venueAccessChecker;
    }

    public async Task<ShiftResponse> Handle(CheckInShiftCommand request, CancellationToken ct)
    {
        var shift = await _workShiftRepository.GetByIdAsync(request.ShiftId, ct)
            ?? throw new NotFoundException("Không tìm thấy ca làm việc");

        if (shift.StaffUserId != request.ActorUserId)
            throw new ForbiddenException("Bạn chỉ có thể chấm công cho ca của mình");

        await _venueAccessChecker.EnsureCanAccessVenueAsync(request.ActorUserId, shift.VenueId, ct);

        // The first check-in is the record; a second one must not move it.
        if (shift.IsCheckedIn)
            throw new ConflictException("Ca này đã được chấm công");

        shift.IsCheckedIn = true;
        shift.CheckedInAt = DateTime.UtcNow;
        shift.UpdatedAt = DateTime.UtcNow;
        await _workShiftRepository.SaveChangesAsync(ct);

        return shift.ToResponse();
    }
}
