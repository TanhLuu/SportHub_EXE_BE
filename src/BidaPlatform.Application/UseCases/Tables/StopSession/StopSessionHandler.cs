using MediatR;
using BidaPlatform.Application.Interfaces;
using BidaPlatform.Application.Models.Sessions.ViewSessions;
using BidaPlatform.Domain.Enums;
using BidaPlatform.Domain.Interfaces;

namespace BidaPlatform.Application.UseCases.Tables.StopSession;

public class StopSessionHandler : IRequestHandler<StopSessionCommand, SessionResponse>
{
    private readonly IBilliardTableRepository _tableRepo;
    private readonly IBilliardSessionRepository _sessionRepo;
    private readonly IVenueAccessChecker _venueAccessChecker;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IIoTControlService _iotService;
    private readonly ITableNotifier _tableNotifier;

    public StopSessionHandler(
        IBilliardTableRepository tableRepo,
        IBilliardSessionRepository sessionRepo,
        IVenueAccessChecker venueAccessChecker,
        IUnitOfWork unitOfWork,
        IIoTControlService iotService,
        ITableNotifier tableNotifier)
    {
        _tableRepo = tableRepo;
        _sessionRepo = sessionRepo;
        _venueAccessChecker = venueAccessChecker;
        _unitOfWork = unitOfWork;
        _iotService = iotService;
        _tableNotifier = tableNotifier;
    }

    public async Task<SessionResponse> Handle(StopSessionCommand request, CancellationToken ct)
    {
        var table = await _tableRepo.GetByIdWithDeviceAsync(request.TableId, ct)
            ?? throw new NotFoundException($"Không tìm thấy bàn {request.TableId}");

        await _venueAccessChecker.EnsureCanAccessVenueAsync(request.ActorUserId, table.VenueId, ct);

        if (table.Status != BilliardTableStatus.Playing)
            throw new ConflictException("Bàn này không đang trong trạng thái chơi.");

        var session = await _sessionRepo.GetActiveSessionByTableIdAsync(request.TableId, ct)
            ?? throw new ConflictException("Không tìm thấy session đang hoạt động cho bàn này.");

        var endTime = DateTime.UtcNow;
        var durationMinutes = (int)Math.Ceiling((endTime - session.StartTime).TotalMinutes);
        var totalPrice = Math.Ceiling(durationMinutes / 60m * table.PricePerHour);

        session.EndTime = endTime;
        session.DurationMinutes = durationMinutes;
        session.TotalPrice = totalPrice;
        session.Status = BilliardSessionStatus.Completed;
        if (!string.IsNullOrWhiteSpace(request.Note))
            session.Note = request.Note.Trim();

        if (request.PaymentMethod.HasValue)
        {
            session.PaymentMethod = request.PaymentMethod.Value;
            session.PaymentStatus = request.PaymentMethod.Value == BilliardPaymentMethod.Cash
                ? BilliardPaymentStatus.Paid
                : BilliardPaymentStatus.Pending;
        }

        await _unitOfWork.BeginTransactionAsync(ct);

        try
        {
            // Two people can press "stop" at the same time; the bill is written once.
            if (!await _tableRepo.TryChangeStatusAsync(
                    table.Id, BilliardTableStatus.Playing, BilliardTableStatus.Available, ct))
                throw new ConflictException("Bàn này không đang trong trạng thái chơi.");

            await _unitOfWork.CommitAsync(ct);
        }
        catch
        {
            await _unitOfWork.RollbackAsync(ct);
            throw;
        }

        if (table.IoTDevice is { IsOnline: true } device)
            await _iotService.TurnOffAsync(device.IpAddress, ct);

        await _tableNotifier.NotifyTableStatusChangedAsync(table.VenueId, table.Id, table.Name, nameof(BilliardTableStatus.Available), ct);

        return new SessionResponse
        {
            Id = session.Id,
            TableId = table.Id,
            TableName = table.Name,
            StartedByUserName = string.Empty,
            StartTime = session.StartTime,
            EndTime = session.EndTime,
            DurationMinutes = session.DurationMinutes,
            TotalPrice = session.TotalPrice,
            Status = session.Status.ToString(),
            Note = session.Note,
            PaymentMethod = session.PaymentMethod?.ToString(),
            PaymentStatus = session.PaymentStatus?.ToString()
        };
    }
}
