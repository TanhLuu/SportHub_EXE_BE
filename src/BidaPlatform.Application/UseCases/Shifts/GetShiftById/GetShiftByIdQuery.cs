using BidaPlatform.Application.Interfaces;
using BidaPlatform.Application.Models.Shifts.Common;
using BidaPlatform.Domain.Interfaces;
using MediatR;

namespace BidaPlatform.Application.UseCases.Shifts.GetShiftById;

public record GetShiftByIdQuery(Guid ActorUserId, Guid ShiftId) : IRequest<ShiftResponse>;

public class GetShiftByIdHandler : IRequestHandler<GetShiftByIdQuery, ShiftResponse>
{
    private readonly IWorkShiftRepository _workShiftRepository;
    private readonly IVenueAccessChecker _venueAccessChecker;

    public GetShiftByIdHandler(IWorkShiftRepository workShiftRepository, IVenueAccessChecker venueAccessChecker)
    {
        _workShiftRepository = workShiftRepository;
        _venueAccessChecker = venueAccessChecker;
    }

    public async Task<ShiftResponse> Handle(GetShiftByIdQuery request, CancellationToken ct)
    {
        var shift = await _workShiftRepository.GetByIdAsync(request.ShiftId, ct)
            ?? throw new NotFoundException("Không tìm thấy ca làm");

        // Staff see their own shifts; everyone else has to manage the venue.
        if (shift.StaffUserId != request.ActorUserId)
            await _venueAccessChecker.EnsureCanManageVenueAsync(request.ActorUserId, shift.VenueId, ct);

        return shift.ToResponse();
    }
}
