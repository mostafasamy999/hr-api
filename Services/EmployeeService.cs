using HrApi.Common.Results;
using HrApi.Dtos;

namespace HrApi.Services;

// The controller talks to this INTERFACE, not to a concrete class.
// Program.cs decides which implementation to inject (Dependency Injection).
// Swap the implementation in Program.cs and the controller does not change (EfEmployeeService today).
public interface IEmployeeService
{
    Task<PagedResponse<EmployeeResponse>> GetAllAsync(EmployeeQuery query, CancellationToken ct);
    Task<EmployeeResponse?> GetByIdAsync(int id, CancellationToken ct);
    Task<EmployeeResponse> CreateAsync(CreateEmployeeRequest request, CancellationToken ct);
    Task<EmployeeResponse?> UpdateAsync(int id, UpdateEmployeeRequest request, CancellationToken ct);
    Task<bool> DeleteAsync(int id, CancellationToken ct);
    Task<Result<EmployeeResponse>> PromoteAsync(int id, PromoteRequest request, CancellationToken ct);
    Task<bool> EmailExistsAsync(string email, CancellationToken ct);
    // "Does department X exist?" is NOT an employee question -> moved to IDepartmentLookup (SRP + ISP).
}
