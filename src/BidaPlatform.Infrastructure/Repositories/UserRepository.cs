using BidaPlatform.Domain.Entities;
using BidaPlatform.Domain.Interfaces;
using BidaPlatform.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;

namespace BidaPlatform.Infrastructure.Repositories;

/// <summary>
/// Email and full name are encrypted by the value converters in UserConfiguration,
/// so this class and its callers only see plain text.
/// </summary>
public class UserRepository : IUserRepository
{
    private readonly AppDbContext _db;

    public UserRepository(AppDbContext db) => _db = db;

    public Task<List<User>> GetAllWithVenueAsync(CancellationToken ct = default)
        => _db.Users.AsNoTracking().Include(x => x.Venue).ToListAsync(ct);

    public Task<List<User>> GetByVenueAsync(Guid venueId, CancellationToken ct = default)
        => _db.Users.AsNoTracking()
            .Include(x => x.Venue)
            .Where(x => x.VenueId == venueId)
            .ToListAsync(ct);

    public Task<User?> GetByEmailAsync(string email, CancellationToken ct = default)
        => _db.Users.FirstOrDefaultAsync(x => x.Email == email, ct);

    public Task<User?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => _db.Users.FirstOrDefaultAsync(x => x.Id == id, ct);

    public Task<User?> GetByIdWithTokensAsync(Guid id, CancellationToken ct = default)
        => _db.Users.Include(x => x.AuthTokens).FirstOrDefaultAsync(x => x.Id == id, ct);

    public Task<bool> EmailExistsAsync(string email, Guid? exceptUserId = null, CancellationToken ct = default)
        => _db.Users.AnyAsync(x => x.Email == email && x.Id != exceptUserId, ct);

    public async Task AddAsync(User user, CancellationToken ct = default)
        => await _db.Users.AddAsync(user, ct);

    public Task<int> SaveChangesAsync(CancellationToken ct = default)
        => _db.SaveChangesAsync(ct);
}
