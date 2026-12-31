using BidaPlatform.Application.Models.Shifts.Common;
using BidaPlatform.Domain.Entities;

namespace BidaPlatform.Application.UseCases.Shifts;

internal static class ShiftMapper
{
    public static ShiftResponse ToResponse(this WorkShift shift) => new()
    {
        Id = shift.Id,
        VenueId = shift.VenueId,
        StaffUserId = shift.StaffUserId,
        StaffUserName = shift.StaffUser?.FullName,
        Name = shift.Name,
        ShiftDate = shift.ShiftDate,
        StartTime = shift.StartTime,
        EndTime = shift.EndTime,
        IsCheckedIn = shift.IsCheckedIn,
        CheckedInAt = shift.CheckedInAt,
        IsActive = shift.IsActive
    };
}
