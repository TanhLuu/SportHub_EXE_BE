namespace BidaPlatform.Application.Interfaces;

/// <summary>
/// Decides who may use a venue. Role and venue are read from the database, never from the
/// caller, so a client cannot widen its access by sending another venue id.
/// </summary>
public interface IVenueAccessChecker
{
    /// <summary>SuperAdmin, or an active Manager or Staff of this approved venue.</summary>
    Task EnsureCanAccessVenueAsync(Guid actorUserId, Guid venueId, CancellationToken ct = default);

    /// <summary>SuperAdmin, or the active Manager of this approved venue.</summary>
    Task EnsureCanManageVenueAsync(Guid actorUserId, Guid venueId, CancellationToken ct = default);

    /// <summary>For data that covers every venue.</summary>
    Task EnsureSuperAdminAsync(Guid actorUserId, CancellationToken ct = default);
}
