using Microsoft.EntityFrameworkCore.Storage;
using BidaPlatform.Domain.Interfaces;

namespace BidaPlatform.Infrastructure.Identity;

public class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _dbContext;
    private IDbContextTransaction? _transaction;

    public UnitOfWork(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task BeginTransactionAsync(CancellationToken ct = default)
    {
        _transaction = await _dbContext.Database.BeginTransactionAsync(ct);
    }

    public async Task CommitAsync(CancellationToken ct = default)
    {
        if (_transaction is null)
            return;

        await _dbContext.SaveChangesAsync(ct);
        await _transaction.CommitAsync(ct);
        await DisposeTransactionAsync();
    }

    public async Task RollbackAsync(CancellationToken ct = default)
    {
        if (_transaction is null)
            return;

        // The request may already be cancelled; the rollback still has to run.
        await _transaction.RollbackAsync(CancellationToken.None);
        await DisposeTransactionAsync();
        _dbContext.ChangeTracker.Clear();
    }

    private async Task DisposeTransactionAsync()
    {
        await _transaction!.DisposeAsync();
        _transaction = null;
    }
}
