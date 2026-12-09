using HrApi.Models;
using HrApi.Services;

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

public class InMemoryEmployeeRepository(HrDataStore store) : IEmployeeRepository
{
    public Employee? GetById(int id) => store.Employees.FirstOrDefault(e => e.Id == id);

    public int CountInDepartment(int departmentId) => store.Employees.CountInDepartment(departmentId);
}
