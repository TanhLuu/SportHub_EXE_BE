using System.Globalization;
using BidaPlatform.Application.Common.Time;
using BidaPlatform.Application.Interfaces;
using BidaPlatform.Application.Models.Shifts.Common;
using BidaPlatform.Application.Models.Shifts.CreateShift;
using BidaPlatform.Domain.Entities;
using BidaPlatform.Domain.Enums;
using BidaPlatform.Domain.Interfaces;
using MediatR;

namespace BidaPlatform.Application.UseCases.Shifts.CreateShift;

public record CreateShiftCommand(Guid ActorUserId, CreateShiftRequest Request) : IRequest<ShiftResponse>;

public class CreateShiftHandler : IRequestHandler<CreateShiftCommand, ShiftResponse>
{
    private readonly IWorkShiftRepository _workShiftRepository;
    private readonly IUserRepository _userRepository;
    private readonly IVenueAccessChecker _venueAccessChecker;
    private readonly INotificationBroadcaster _notificationBroadcaster;

    public CreateShiftHandler(
        IWorkShiftRepository workShiftRepository,
        IUserRepository userRepository,
        IVenueAccessChecker venueAccessChecker,
        INotificationBroadcaster notificationBroadcaster)
    {
        _workShiftRepository = workShiftRepository;
        _userRepository = userRepository;
        _venueAccessChecker = venueAccessChecker;
        _notificationBroadcaster = notificationBroadcaster;
    }

    public async Task<ShiftResponse> Handle(CreateShiftCommand request, CancellationToken ct)
    {
        var input = request.Request;
        var actor = await _userRepository.GetByIdAsync(request.ActorUserId, ct);
        var venueId = input.VenueId ?? actor?.VenueId
            ?? throw new BadRequestException("VenueId không hợp lệ");

        await _venueAccessChecker.EnsureCanManageVenueAsync(request.ActorUserId, venueId, ct);

        var staff = input.StaffUserId.HasValue
            ? await GetStaffOfVenueAsync(input.StaffUserId.Value, venueId, ct)
            : null;

        // The formats were checked by CreateShiftValidator.
        var date = DateTime.ParseExact(input.ShiftDate, "yyyy-MM-dd", CultureInfo.InvariantCulture);
        var start = TimeSpan.ParseExact(input.StartTime, @"hh\:mm", CultureInfo.InvariantCulture);
        var end = TimeSpan.ParseExact(input.EndTime, @"hh\:mm", CultureInfo.InvariantCulture);

        var shift = new WorkShift
        {
            Id = Guid.NewGuid(),
            VenueId = venueId,
            StaffUserId = staff?.Id,
            StaffUser = staff,
            Name = input.Name,
            ShiftDate = DateTime.SpecifyKind(date, DateTimeKind.Utc),
            StartTime = VietnamTime.ToUtc(date + start),
            EndTime = VietnamTime.ToUtc(date + end),
            IsCheckedIn = false,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _workShiftRepository.AddAsync(shift, ct);
        await _workShiftRepository.SaveChangesAsync(ct);
        await _notificationBroadcaster.BroadcastAsync("shift", "created", shift.VenueId);

        return shift.ToResponse();
    }

    private async Task<User> GetStaffOfVenueAsync(Guid staffUserId, Guid venueId, CancellationToken ct)
    {
        var staff = await _userRepository.GetByIdAsync(staffUserId, ct);

        if (staff is null || !staff.IsActive || staff.VenueId != venueId || staff.Role != nameof(UserRole.Staff))
            throw new BadRequestException("Nhân viên không thuộc quán này hoặc đã bị khóa");

        return staff;
    }
}
