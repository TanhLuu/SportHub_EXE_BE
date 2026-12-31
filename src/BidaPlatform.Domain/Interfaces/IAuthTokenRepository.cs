using BidaPlatform.Domain.Entities;
using BidaPlatform.Domain.Enums;

namespace BidaPlatform.Domain.Interfaces;

/// <summary>
/// Defines repository operations for authentication tokens (Access / Refresh).
/// </summary>
public interface IAuthTokenRepository
{
    /// <summary>
    /// Finds an unrevoked token of the given type. Only a hash of the token is stored.
    /// </summary>
    Task<AuthToken?> GetActiveTokenAsync(string token, AuthTokenType type, CancellationToken ct = default);

    /// <summary>
    /// Stores a new token. The raw values are replaced by their SHA-256 hash.
    /// </summary>
    Task SaveTokenAsync(AuthToken token, CancellationToken ct = default);

    /// <summary>
    /// Updates token entity and saves immediately.
    /// </summary>
    Task UpdateAsync(AuthToken token, CancellationToken ct = default);

    /// <summary>
    /// Updates token entity without saving (batch / transaction).
    /// </summary>
    void Update(AuthToken token);

    /// <summary>
    /// Saves database changes.
    /// </summary>
    Task SaveChangeAsync(CancellationToken ct = default);

    Task<int> DeleteRevokedOlderThanAsync(DateTime cutoffUtc, CancellationToken ct = default);
    Task<int> DeleteExpiredOrRevokedAsync(DateTime revokedCutoffUtc, DateTime nowUtc, CancellationToken ct = default);

}
