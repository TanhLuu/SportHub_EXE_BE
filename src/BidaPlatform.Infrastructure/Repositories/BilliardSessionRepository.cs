using BidaPlatform.Domain.Entities;
using BidaPlatform.Domain.Enums;
using BidaPlatform.Domain.Interfaces;
using BidaPlatform.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;

namespace BidaPlatform.Infrastructure.Repositories;

public class BilliardSessionRepository : IBilliardSessionRepository
{
    private readonly AppDbContext _db;

    public BilliardSessionRepository(AppDbContext db) => _db = db;

    public Task<List<BilliardSession>> GetByVenueIdAsync(Guid venueId, CancellationToken ct = default)
        => _db.BilliardSessions
            .AsNoTracking()
            .Where(x => x.VenueId == venueId)
            .Include(x => x.Table)
            .Include(x => x.StartedByUser)
            .OrderByDescending(x => x.StartTime)
            .ToListAsync(ct);

    public Task<List<BilliardSession>> GetByTableIdAsync(Guid tableId, CancellationToken ct = default)
        => _db.BilliardSessions
            .AsNoTracking()
            .Where(x => x.TableId == tableId)
            .Include(x => x.Table)
            .Include(x => x.StartedByUser)
            .OrderByDescending(x => x.StartTime)
            .ToListAsync(ct);

    public async Task<BilliardSession?> GetActiveSessionByTableIdAsync(Guid tableId, CancellationToken ct = default)
        => await _db.BilliardSessions
            .FirstOrDefaultAsync(x => x.TableId == tableId && x.Status == BilliardSessionStatus.Active, ct);

    public async Task<BilliardSession?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await _db.BilliardSessions
            .FirstOrDefaultAsync(x => x.Id == id, ct);

    public async Task AddAsync(BilliardSession session, CancellationToken ct = default)
        => await _db.BilliardSessions.AddAsync(session, ct);

    public void Update(BilliardSession session)
        => _db.BilliardSessions.Update(session);

    public Task<int> SaveChangesAsync(CancellationToken ct = default)
        => _db.SaveChangesAsync(ct);
}
