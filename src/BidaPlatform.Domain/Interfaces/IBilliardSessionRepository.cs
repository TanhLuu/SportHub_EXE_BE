using BidaPlatform.Domain.Entities;
using BidaPlatform.Domain.Enums;

namespace BidaPlatform.Domain.Interfaces;

public interface IBilliardSessionRepository
{
    Task<List<BilliardSession>> GetByVenueIdAsync(Guid venueId, CancellationToken ct = default);
    Task<List<BilliardSession>> GetByTableIdAsync(Guid tableId, CancellationToken ct = default);
    Task<BilliardSession?> GetActiveSessionByTableIdAsync(Guid tableId, CancellationToken ct = default);
    Task<BilliardSession?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task AddAsync(BilliardSession session, CancellationToken ct = default);
    void Update(BilliardSession session);
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
