using Liber.Application.Common;

namespace Liber.Infrastructure.Persistence;

internal sealed class UnitOfWork(LiberDbContext db) : IUnitOfWork
{
    public Task SaveChangesAsync(CancellationToken ct) => db.SaveChangesAsync(ct);

    public async Task<TResult> InTransactionAsync<TResult>(Func<Task<TResult>> operation, CancellationToken ct)
        where TResult : Result
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var result = await operation();
        if (result.IsSuccess) await transaction.CommitAsync(ct);
        return result;
    }
}
