using System.Security.Cryptography;
using System.Text;
using BidaPlatform.Domain.Entities;
using BidaPlatform.Domain.Enums;
using BidaPlatform.Domain.Interfaces;
using BidaPlatform.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;

namespace BidaPlatform.Infrastructure.Repositories;

public class AuthTokenRepository : IAuthTokenRepository
{
    private readonly AppDbContext _db;
    public AuthTokenRepository(AppDbContext db) => _db = db;

    public async Task<AuthToken?> GetActiveTokenAsync(
        string token,
        AuthTokenType type,
        CancellationToken ct = default)
    {
        var hash = Hash(token);

        return await _db.AuthTokens
            .Include(t => t.User)
            .ThenInclude(u => u.AuthTokens)
            .FirstOrDefaultAsync(t =>
                t.RefreshToken == hash &&
                t.Type == type &&
                !t.IsRevoked,
                ct);
    }


    public async Task SaveTokenAsync(AuthToken token, CancellationToken ct = default)
    {
        token.RefreshToken = Hash(token.RefreshToken);

        if (token.AccessToken.Length > 0)
            token.AccessToken = Hash(token.AccessToken);

        await _db.AuthTokens.AddAsync(token, ct);
    }

    private static string Hash(string token)
        => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    public async Task UpdateAsync(AuthToken token, CancellationToken ct = default)
    {
        _db.AuthTokens.Update(token);
        await SaveChangeAsync(ct);
    }

    public void Update(AuthToken token)
        => _db.AuthTokens.Update(token);

    public Task SaveChangeAsync(CancellationToken ct = default)
        => _db.SaveChangesAsync(ct);

    public async Task<int> DeleteRevokedOlderThanAsync(DateTime cutoffUtc, CancellationToken ct = default)
    {
        return await _db.AuthTokens
            .Where(x =>
                x.IsRevoked &&
                x.CreatedAt <= cutoffUtc)
            .ExecuteDeleteAsync(ct);
    }

    public async Task<int> DeleteExpiredOrRevokedAsync(
    DateTime revokedCutoffUtc,
    DateTime nowUtc,
    CancellationToken ct = default)
    {
        return await _db.AuthTokens
            .Where(x =>
                // 🔥 Case 1: revoked lâu hơn TTL
                (x.IsRevoked && x.CreatedAt <= revokedCutoffUtc)

                // 🔥 Case 2: refresh token hết hạn
                || x.RefreshTokenExpiresAt <= nowUtc
            )
            .ExecuteDeleteAsync(ct);
    }


}


