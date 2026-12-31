using BidaPlatform.Application.Interfaces;
using MediatR;
using BidaPlatform.Domain.Enums;
using BidaPlatform.Domain.Interfaces;

namespace BidaPlatform.Application.UseCases.Sessions.UpdatePayment;

public class UpdateSessionPaymentHandler : IRequestHandler<UpdateSessionPaymentCommand>
{
    private readonly IBilliardSessionRepository _sessionRepo;
    private readonly IVenueAccessChecker _venueAccessChecker;

    public UpdateSessionPaymentHandler(IBilliardSessionRepository sessionRepo, IVenueAccessChecker venueAccessChecker)
    {
        _sessionRepo = sessionRepo;
        _venueAccessChecker = venueAccessChecker;
    }

    public async Task Handle(UpdateSessionPaymentCommand request, CancellationToken ct)
    {
        var session = await _sessionRepo.GetByIdAsync(request.SessionId, ct)
            ?? throw new NotFoundException($"Không tìm thấy phiên chơi {request.SessionId}");

        await _venueAccessChecker.EnsureCanAccessVenueAsync(request.ActorUserId, session.VenueId, ct);

        if (session.Status != BilliardSessionStatus.Completed)
            throw new ConflictException("Chỉ thanh toán được phiên chơi đã kết thúc");

        if (request.NewPaymentMethod.HasValue)
            session.PaymentMethod = request.NewPaymentMethod.Value;

        if (request.MarkAsPaid)
            session.PaymentStatus = BilliardPaymentStatus.Paid;

        _sessionRepo.Update(session);
        await _sessionRepo.SaveChangesAsync(ct);
    }
}
