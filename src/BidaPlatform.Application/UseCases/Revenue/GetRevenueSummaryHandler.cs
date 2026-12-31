using MediatR;
using BidaPlatform.Application.Models.Revenue;
using BidaPlatform.Application.Interfaces;
using BidaPlatform.Domain.Interfaces;

namespace BidaPlatform.Application.UseCases.Revenue;

public class GetRevenueSummaryHandler
    : IRequestHandler<GetRevenueSummaryQuery, RevenueSummaryResponse>
{
    private readonly IRevenueService _revenueService;
    private readonly IVenueAccessChecker _venueAccessChecker;

    public GetRevenueSummaryHandler(
        IRevenueService revenueService,
        IVenueAccessChecker venueAccessChecker)
    {
        _revenueService = revenueService;
        _venueAccessChecker = venueAccessChecker;
    }

    public async Task<RevenueSummaryResponse> Handle(
        GetRevenueSummaryQuery request,
        CancellationToken ct)
    {
        var anchor = request.AnchorDate
            ?? DateTime.UtcNow.AddHours(7);

        if (request.VenueId is null)
            await _venueAccessChecker.EnsureSuperAdminAsync(request.ActorUserId, ct);
        else
            await _venueAccessChecker.EnsureCanAccessVenueAsync(request.ActorUserId, request.VenueId.Value, ct);

        return await _revenueService.GetSummaryAsync(
            request.VenueId,
            request.Period.ToLower(),
            anchor,
            ct);
    }
}
