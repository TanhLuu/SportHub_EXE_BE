using MediatR;
using BidaPlatform.Application.Interfaces;
using BidaPlatform.Application.Models.Dashboard;

namespace BidaPlatform.Application.UseCases.Dashboard.GetDashboardSummary;

public record GetDashboardSummaryQuery(Guid ActorUserId, Guid? VenueId) : IRequest<DashboardSummaryResponse>;

public class GetDashboardSummaryHandler : IRequestHandler<GetDashboardSummaryQuery, DashboardSummaryResponse>
{
    private readonly IDashboardService _dashboardService;
    private readonly IVenueAccessChecker _venueAccessChecker;

    public GetDashboardSummaryHandler(IDashboardService dashboardService, IVenueAccessChecker venueAccessChecker)
    {
        _dashboardService = dashboardService;
        _venueAccessChecker = venueAccessChecker;
    }

    public async Task<DashboardSummaryResponse> Handle(GetDashboardSummaryQuery request, CancellationToken ct)
    {
        if (request.VenueId is null)
        {
            await _venueAccessChecker.EnsureSuperAdminAsync(request.ActorUserId, ct);
            return await _dashboardService.GetSystemDashboardAsync(ct);
        }

        await _venueAccessChecker.EnsureCanAccessVenueAsync(request.ActorUserId, request.VenueId.Value, ct);
        return await _dashboardService.GetVenueDashboardAsync(request.VenueId.Value, ct);
    }
}
