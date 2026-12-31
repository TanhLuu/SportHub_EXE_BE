namespace BidaPlatform.Application.Interfaces;

public interface ICurrentUserContext
{
    Guid UserId { get; }
    string Role { get; }
    Guid? VenueId { get; }
    bool IsAuthenticated { get; }

    /// <summary>
    /// The venue a request is about: SuperAdmin chooses one, everyone else always gets their own.
    /// </summary>
    Guid? ResolveVenueId(Guid? requested);
}
