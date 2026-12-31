using BidaPlatform.Application.Interfaces;
using MediatR;
using BidaPlatform.Application.Models.Sessions.ViewSessions;
using BidaPlatform.Domain.Interfaces;

namespace BidaPlatform.Application.UseCases.Sessions.ViewTableSessions;

public class ReadTableSessionsHandler : IRequestHandler<ReadTableSessionsQuery, IEnumerable<SessionResponse>>
{
    private readonly IBilliardSessionRepository _sessionRepo;
    private readonly IBilliardTableRepository _tableRepo;
    private readonly IVenueAccessChecker _venueAccessChecker;

    public ReadTableSessionsHandler(IBilliardSessionRepository sessionRepo, IBilliardTableRepository tableRepo, IVenueAccessChecker venueAccessChecker)
    {
        _sessionRepo = sessionRepo;
        _tableRepo = tableRepo;
        _venueAccessChecker = venueAccessChecker;
    }

    public async Task<IEnumerable<SessionResponse>> Handle(ReadTableSessionsQuery request, CancellationToken ct)
    {
        var table = await _tableRepo.GetByIdAsync(request.TableId, ct)
            ?? throw new NotFoundException($"Không tìm thấy bàn {request.TableId}");

        await _venueAccessChecker.EnsureCanAccessVenueAsync(request.ActorUserId, table.VenueId, ct);

        var sessions = await _sessionRepo.GetByTableIdAsync(request.TableId, ct);

        return sessions.Select(s => new SessionResponse
        {
            Id = s.Id,
            TableId = s.TableId,
            TableName = table.Name,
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
