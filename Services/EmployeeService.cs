using HrApi.Common.Results;
using HrApi.Dtos;
using HrApi.Models;
using HrApi.clock;

namespace HrApi.Services;

// The controller talks to this INTERFACE, not to a concrete class.
// Program.cs decides which implementation to inject (Dependency Injection).
// Tomorrow you swap InMemoryEmployeeService for an EF Core one — the controller doesn't change.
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

// Employee use cases. The data itself lives in HrDataStore (a singleton shared with departments),
// so this class keeps one job: the employee rules (SRP).
public class InMemoryEmployeeService(HrDataStore store,IClock clock) : IEmployeeService
{
    public Task<PagedResponse<EmployeeResponse>> GetAllAsync(
        EmployeeQuery q, CancellationToken ct)
    {
        lock (store.Gate)
        {
            var filtered = store.Employees.AsQueryable().ApplyFilters(q);
            var total = filtered.Count();

            var items = filtered
                .ApplySort(q)
                .ApplyPaging(q.Page, q.PageSize)
                .Select(e => e.ToResponse())
                .ToList();

            return Task.FromResult(new PagedResponse<EmployeeResponse>(total, items, q.Page, q.PageSize));
        }
    }

    public Task<EmployeeResponse?> GetByIdAsync(int id, CancellationToken ct)
    {
        lock (store.Gate) return Task.FromResult(store.Employees.FirstOrDefault(e => e.Id == id)?.ToResponse());
    }

    public Task<EmployeeResponse> CreateAsync(CreateEmployeeRequest r, CancellationToken ct)
    {
        lock (store.Gate)
        {
            var entity = new Employee
            {
                Id = store.NextEmployeeId(), Name = r.Name, Email = r.Email, DepartmentId = r.DepartmentId,
                Salary = r.Salary, HiredOn = clock.GetCurrentTime(),
                PasswordHash = Guid.NewGuid().ToString(),
            };
            store.Employees.Add(entity);
            return Task.FromResult(entity.ToResponse());
        }
    }

    public Task<EmployeeResponse?> UpdateAsync(int id, UpdateEmployeeRequest r, CancellationToken ct)
    {
        lock (store.Gate)
        {
            var e = store.Employees.FirstOrDefault(x => x.Id == id);
            if (e is null) return Task.FromResult<EmployeeResponse?>(null);
            e.Name = r.Name;
            e.Number = r.Number;
            e.DepartmentId = r.DepartmentId;
            e.Salary = r.Salary;
            return Task.FromResult<EmployeeResponse?>(e.ToResponse());
        }
    }

    public Task<bool> DeleteAsync(int id, CancellationToken ct)
    {
        lock (store.Gate) return Task.FromResult(store.Employees.RemoveAll(e => e.Id == id) > 0);
    }

    // BUSINESS RULE: lives here, not in an attribute. [Range(1, 100)] on the DTO only checks
    // the SHAPE of the input ("is it a sane percent?"). "Max 50%" is a company policy: it can
    // change, depend on role or data, and must hold for every caller (controller, tests).
    public const int MaxRaisePercent = 50;

    public Task<Result<EmployeeResponse>> PromoteAsync(int id, PromoteRequest r, CancellationToken ct)
    {
        lock (store.Gate) return Task.FromResult(Promote(id, r));
    }

    private Result<EmployeeResponse> Promote(int id, PromoteRequest r)
    {
        var e = store.Employees.FirstOrDefault(x => x.Id == id);
        if (e is null) return EmployeeErrors.NotFound(id);

        if (!e.CanChangeJob) return EmployeeErrors.Inactive(e);

        if (r.RaisePercent > MaxRaisePercent) return EmployeeErrors.RaiseTooHigh(MaxRaisePercent, r.RaisePercent);

        // No new department = stay where you are (but the salary band still applies).
        var targetId = r.NewDepartmentId ?? e.DepartmentId;
        var target = store.Departments.FindById(targetId);
        if (target is null) return DepartmentErrors.DoesNotExist(targetId, nameof(PromoteRequest.NewDepartmentId));

        // SAME entity rules as TransferEmployeeUseCase -> written once, on the entity.
        var newSalary = e.SalaryAfterRaise(r.RaisePercent);
        if (!target.AcceptsSalary(newSalary)) return DepartmentErrors.SalaryOutOfBand(target, newSalary);

        var headcount = store.Employees.CountInDepartment(target.Id);
        if (!e.IsIn(target) && !target.HasFreeSeat(headcount)) return DepartmentErrors.Full(target, headcount);

        e.MoveTo(target, newSalary);
        return e.ToResponse();
    }
    

    public Task<bool> EmailExistsAsync(string email, CancellationToken ct)
    {
        lock (store.Gate)
            return Task.FromResult(store.Employees.Any(e => e.Email.Equals(email, StringComparison.OrdinalIgnoreCase)));
    }

}