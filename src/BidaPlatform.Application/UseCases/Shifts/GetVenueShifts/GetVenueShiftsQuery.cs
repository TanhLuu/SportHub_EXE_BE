using BidaPlatform.Application.Interfaces;
using BidaPlatform.Application.Models.Shifts.Common;
using BidaPlatform.Domain.Interfaces;
using MediatR;

namespace BidaPlatform.Application.UseCases.Shifts.GetVenueShifts;

public record GetVenueShiftsQuery(Guid ActorUserId, Guid VenueId) : IRequest<List<ShiftResponse>>;

public class GetVenueShiftsHandler : IRequestHandler<GetVenueShiftsQuery, List<ShiftResponse>>
{
    private readonly IWorkShiftRepository _workShiftRepository;
    private readonly IVenueAccessChecker _venueAccessChecker;

    public GetVenueShiftsHandler(IWorkShiftRepository workShiftRepository, IVenueAccessChecker venueAccessChecker)
    {
        _workShiftRepository = workShiftRepository;
        _venueAccessChecker = venueAccessChecker;
    }

    public async Task<List<ShiftResponse>> Handle(GetVenueShiftsQuery request, CancellationToken ct)
    {
        await _venueAccessChecker.EnsureCanManageVenueAsync(request.ActorUserId, request.VenueId, ct);

        var shifts = await _workShiftRepository.GetByVenueIdAsync(request.VenueId, ct);
        return shifts.Select(x => x.ToResponse()).ToList();
    }
}
