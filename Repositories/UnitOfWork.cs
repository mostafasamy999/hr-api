using HrApi.Data;

namespace HrApi.Repositories;

// ============================================================
// UNIT OF WORK = "everything inside runs as ONE atomic step".
//   A use case loads entities through repositories, asks them the rules, changes them,
//   and all of that must succeed or fail TOGETHER.
//   The use case only knows this interface: HOW it is atomic (a DB transaction) is hidden here.
// ============================================================
public interface IUnitOfWork
{
    Task<T> ExecuteAsync<T>(Func<T> work, CancellationToken ct);
}

// EF Core version:
//   1. BEGIN a transaction       -> every read and write below is one atomic step
//   2. run the work              -> repositories load entities, the entities change themselves
//   3. SaveChanges() once        -> EF writes every tracked change (UPDATE employees ...)
//   4. COMMIT                    -> Postgres makes it permanent
// If anything throws, the transaction is disposed WITHOUT Commit -> automatic ROLLBACK.
//
// How does it save an employee that the REPOSITORY loaded? Both get the SAME AppDbContext:
// it is Scoped, so there is exactly one per HTTP request, and it tracks everything it loaded.
//
// If the work returns an ERROR (e.g. "department full"), SaveChanges() has nothing to save:
// the use case calls MoveTo() only after every check passed.
//
// NOTE: Postgres's default isolation (Read Committed) does NOT stop two transfers into the LAST
// free seat at the same moment. IsolationLevel.Serializable would (and fail one of them) -> later step.
public class EfUnitOfWork(AppDbContext db) : IUnitOfWork
{
    public async Task<T> ExecuteAsync<T>(Func<T> work, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var result = work();
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return result;
    }
}
