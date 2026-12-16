using HrApi.Data;
using HrApi.Models;

namespace HrApi.Repositories;

// ============================================================
// REPOSITORY = load and save ENTITIES. Nothing else.
//   - Returns ENTITIES (Employee), not DTOs -> the caller can use the entity rules (CanChangeJob, MoveTo).
//   - NO business rules here ("is the department full?" is the entity's / use case's job).
//   - NO locking here: call it inside IUnitOfWork.ExecuteAsync, which makes the whole action atomic.
//     (Same as EF Core: a repository never commits; the unit of work does.)
// Only the methods a caller needs today. Add more when a caller needs them.
// ============================================================
public interface IEmployeeRepository
{
    Employee? GetById(int id);
    int CountInDepartment(int departmentId);
}

// EF Core version. Runs inside EfUnitOfWork, which shares the SAME AppDbContext (one per request).
//   - GetById is TRACKED (no AsNoTracking): the use case changes the employee (MoveTo), and the
//     unit of work's SaveChanges() can only save changes the context is tracking.
//   - Sync methods, because IUnitOfWork runs a sync Func<T>. (Making it all async is a later step.)
public class EfEmployeeRepository(AppDbContext db) : IEmployeeRepository
{
    public Employee? GetById(int id) => db.Employees.FirstOrDefault(e => e.Id == id);

    public int CountInDepartment(int departmentId) => db.Employees.Count(e => e.DepartmentId == departmentId);
}
