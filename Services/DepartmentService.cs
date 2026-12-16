using HrApi.Common.Results;
using HrApi.Dtos;

namespace HrApi.Services;

// ISP (Interface Segregation): EmployeesController only needs to ask "does department X exist?".
// It depends on this tiny interface, not on the whole department CRUD.
public interface IDepartmentLookup
{
    Task<bool> ExistsAsync(int departmentId, CancellationToken ct);
}

// The full department use cases. DepartmentsController depends on this INTERFACE (DIP),
// Program.cs decides the implementation (EfDepartmentService, Postgres).
public interface IDepartmentService : IDepartmentLookup
{
    Task<IReadOnlyList<DepartmentResponse>> GetAllAsync(CancellationToken ct);
    Task<DepartmentResponse?> GetByIdAsync(int id, CancellationToken ct);
    Task<Result<DepartmentResponse>> CreateAsync(CreateDepartmentRequest request, CancellationToken ct);
    Task<Result<DepartmentResponse>> UpdateAsync(int id, UpdateDepartmentRequest request, CancellationToken ct);
    Task<Result<Success>> DeleteAsync(int id, CancellationToken ct);
}
