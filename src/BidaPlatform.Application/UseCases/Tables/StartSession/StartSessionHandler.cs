using BidaPlatform.Application.Interfaces;
using BidaPlatform.Domain.Entities;
using BidaPlatform.Domain.Enums;
using BidaPlatform.Domain.Interfaces;
using MediatR;

namespace BidaPlatform.Application.UseCases.Tables.StartSession;

public class StartSessionHandler : IRequestHandler<StartSessionCommand>
{
    private readonly IBilliardTableRepository _tableRepo;
    private readonly IBilliardSessionRepository _sessionRepo;
    private readonly IVenueAccessChecker _venueAccessChecker;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IIoTControlService _iotService;
    private readonly ITableNotifier _tableNotifier;

    public StartSessionHandler(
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

    public async Task Handle(StartSessionCommand request, CancellationToken ct)
    {
        var table = await _tableRepo.GetByIdWithDeviceAsync(request.TableId, ct)
            ?? throw new NotFoundException($"Không tìm thấy bàn {request.TableId}");

        await _venueAccessChecker.EnsureCanAccessVenueAsync(request.ActorUserId, table.VenueId, ct);

        if (!table.IsActive)
            throw new ConflictException("Bàn này không còn hoạt động.");

        if (table.Status == BilliardTableStatus.Maintenance)
            throw new ConflictException("Bàn này đang bảo trì.");

        await _unitOfWork.BeginTransactionAsync(ct);

        try
        {
            // Two people can press "start" at the same time; only one of them gets the table.
            if (!await _tableRepo.TryChangeStatusAsync(
                    table.Id, BilliardTableStatus.Available, BilliardTableStatus.Playing, ct))
                throw new ConflictException("Bàn này đang có người chơi.");

            await _sessionRepo.AddAsync(new BilliardSession
            {
                Id = Guid.NewGuid(),
                VenueId = table.VenueId,
                TableId = table.Id,
                StartedByUserId = request.ActorUserId,
                StartTime = DateTime.UtcNow,
                Status = BilliardSessionStatus.Active,
                CreatedAt = DateTime.UtcNow
            }, ct);

            await _unitOfWork.CommitAsync(ct);
        }
        catch
        {
            await _unitOfWork.RollbackAsync(ct);
            throw;
        }

        if (table.IoTDevice is { IsOnline: true } device)
            await _iotService.TurnOnAsync(device.IpAddress, ct);

        await _tableNotifier.NotifyTableStatusChangedAsync(
            table.VenueId, table.Id, table.Name, nameof(BilliardTableStatus.Playing), ct);
    }
}
