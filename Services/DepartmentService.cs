using HrApi.Common.Results;
using HrApi.Dtos;
using HrApi.Models;

namespace HrApi.Services;

// ISP (Interface Segregation): EmployeesController only needs to ask "does department X exist?".
// It depends on this tiny interface, not on the whole department CRUD.
public interface IDepartmentLookup
{
    Task<bool> ExistsAsync(int departmentId, CancellationToken ct);
}

// The full department use cases. DepartmentsController depends on this INTERFACE (DIP),
// Program.cs decides the implementation (in-memory today, EF Core later).
public interface IDepartmentService : IDepartmentLookup
{
    Task<IReadOnlyList<DepartmentResponse>> GetAllAsync(CancellationToken ct);
    Task<DepartmentResponse?> GetByIdAsync(int id, CancellationToken ct);
    Task<Result<DepartmentResponse>> CreateAsync(CreateDepartmentRequest request, CancellationToken ct);
    Task<Result<DepartmentResponse>> UpdateAsync(int id, UpdateDepartmentRequest request, CancellationToken ct);
    Task<Result<Success>> DeleteAsync(int id, CancellationToken ct);
}

// SRP: this class owns the department RULES only. The data lives in HrDataStore.
public class InMemoryDepartmentService(HrDataStore store) : IDepartmentService
{
    public Task<IReadOnlyList<DepartmentResponse>> GetAllAsync(CancellationToken ct)
    {
        lock (store.Gate)
        {
            var counts = store.Employees.CountByDepartment();
            IReadOnlyList<DepartmentResponse> items = store.Departments
                .OrderBy(d => d.Id)
                .Select(d => d.ToResponse(counts.GetValueOrDefault(d.Id)))
                .ToList();
            return Task.FromResult(items);
        }
    }

    public Task<DepartmentResponse?> GetByIdAsync(int id, CancellationToken ct)
    {
        lock (store.Gate)
            return Task.FromResult(store.Departments.FindById(id)?.ToResponse(store.Employees.CountInDepartment(id)));
    }

    public Task<bool> ExistsAsync(int departmentId, CancellationToken ct)
    {
        lock (store.Gate)
            return Task.FromResult(store.Departments.FindById(departmentId) is not null);
    }

    // Pattern for the write methods below:
    //   public  method -> takes the lock + wraps in a Task (the "async shape")
    //   private method -> the logic, returns Result<T> (implicit conversion: return a value OR an Error)
    public Task<Result<DepartmentResponse>> CreateAsync(CreateDepartmentRequest r, CancellationToken ct)
    {
        lock (store.Gate) return Task.FromResult(Create(r));
    }

    public Task<Result<DepartmentResponse>> UpdateAsync(int id, UpdateDepartmentRequest r, CancellationToken ct)
    {
        lock (store.Gate) return Task.FromResult(Update(id, r));
    }

    public Task<Result<Success>> DeleteAsync(int id, CancellationToken ct)
    {
        lock (store.Gate) return Task.FromResult(Delete(id));
    }

    private Result<DepartmentResponse> Create(CreateDepartmentRequest r)
    {
        if (store.Departments.IsNameTaken(r.Name)) return DepartmentErrors.NameTaken(r.Name);

        var entity = new Department { Id = store.NextDepartmentId(), Name = r.Name.NormalizeName() };
        store.Departments.Add(entity);
        return entity.ToResponse(employeeCount: 0);
    }

    private Result<DepartmentResponse> Update(int id, UpdateDepartmentRequest r)
    {
        var d = store.Departments.FindById(id);
        if (d is null) return DepartmentErrors.NotFound(id);

        if (store.Departments.IsNameTaken(r.Name, exceptId: id)) return DepartmentErrors.NameTaken(r.Name);

        d.Name = r.Name.NormalizeName();
        return d.ToResponse(store.Employees.CountInDepartment(id));
    }

    // BUSINESS RULE: a department with employees can't be deleted, or those employees
    // would point to a department that doesn't exist (in SQL: a foreign key violation).
    private Result<Success> Delete(int id)
    {
        var d = store.Departments.FindById(id);
        if (d is null) return DepartmentErrors.NotFound(id);

        var employeeCount = store.Employees.CountInDepartment(id);
        if (employeeCount > 0) return DepartmentErrors.HasEmployees(d, employeeCount);

        store.Departments.Remove(d);
        return new Success();
    }
}
