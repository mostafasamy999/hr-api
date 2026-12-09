using HrApi.Services;

namespace HrApi.Repositories;

// ============================================================
// UNIT OF WORK = "everything inside runs as ONE atomic step".
//   A use case loads entities through repositories, asks them the rules, changes them,
//   and all of that must succeed or fail TOGETHER (no other request in the middle).
//
//   In-memory today : run the work under the store lock. Changing an entity = already saved.
//   EF Core later   : begin a DB transaction, run the work, call SaveChanges() once, commit.
//                     The use case doesn't change, only this class.
// ============================================================
public interface IUnitOfWork
{
    Task<T> ExecuteAsync<T>(Func<T> work, CancellationToken ct);
}

public class InMemoryUnitOfWork(HrDataStore store) : IUnitOfWork
{
    public Task<T> ExecuteAsync<T>(Func<T> work, CancellationToken ct)
    {
        lock (store.Gate)
            return Task.FromResult(work());
    }
}
