using BidaPlatform.Application.Models.Shifts.Common;
using MediatR;

using BidaPlatform.Domain.Interfaces;

namespace BidaPlatform.Application.UseCases.Shifts.GetMyShifts;

public record GetMyShiftsQuery(Guid ActorUserId) : IRequest<List<ShiftResponse>>;

public class GetMyShiftsHandler : IRequestHandler<GetMyShiftsQuery, List<ShiftResponse>>
{
    private readonly IWorkShiftRepository _workShiftRepository;

    public GetMyShiftsHandler(IWorkShiftRepository workShiftRepository)
        => _workShiftRepository = workShiftRepository;

    public async Task<List<ShiftResponse>> Handle(GetMyShiftsQuery request, CancellationToken ct)
    {
        var shifts = await _workShiftRepository.GetByStaffUserIdAsync(request.ActorUserId, ct);
        return shifts.Select(x => x.ToResponse()).ToList();
    }
}
