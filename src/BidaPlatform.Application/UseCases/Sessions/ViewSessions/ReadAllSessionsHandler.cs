using BidaPlatform.Application.Interfaces;
using MediatR;
using BidaPlatform.Application.Models.Sessions.ViewSessions;
using BidaPlatform.Domain.Interfaces;

namespace BidaPlatform.Application.UseCases.Sessions.ViewSessions;

public class ReadAllSessionsHandler : IRequestHandler<ReadAllSessionsQuery, IEnumerable<SessionResponse>>
{
    private readonly IBilliardSessionRepository _sessionRepo;
    private readonly IVenueAccessChecker _venueAccessChecker;

    public ReadAllSessionsHandler(IBilliardSessionRepository sessionRepo, IVenueAccessChecker venueAccessChecker)
    {
        _sessionRepo = sessionRepo;
        _venueAccessChecker = venueAccessChecker;
    }

    public async Task<IEnumerable<SessionResponse>> Handle(ReadAllSessionsQuery request, CancellationToken ct)
    {
        await _venueAccessChecker.EnsureCanAccessVenueAsync(request.ActorUserId, request.VenueId, ct);

        var sessions = await _sessionRepo.GetByVenueIdAsync(request.VenueId, ct);

        return sessions.Select(s => new SessionResponse
        {
            Id = s.Id,
            TableId = s.TableId,
            TableName = s.Table.Name,
            StartedByUserName = s.StartedByUser.FullName,
            StartTime = s.StartTime,
            EndTime = s.EndTime,
            DurationMinutes = s.DurationMinutes,
            TotalPrice = s.TotalPrice,
            Status = s.Status.ToString(),
            Note = s.Note,
            PaymentMethod = s.PaymentMethod?.ToString(),
            PaymentStatus = s.PaymentStatus?.ToString()
        });
    }
}
