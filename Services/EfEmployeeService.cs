using HrApi.Common.Results;
using HrApi.Data;
using HrApi.Dtos;
using HrApi.Models;
using HrApi.clock;
using Microsoft.EntityFrameworkCore;

namespace HrApi.Services;

// ============================================================
// The employee use cases. The data lives in Postgres; EF Core is the door to it (AppDbContext).
//   The controller only knows IEmployeeService: Program.cs picks this class.
//
// How EF Core works here:
//   - No lock: the database handles many requests at the same time.
//   - LINQ on db.Employees is NOT run in C#. EF turns it into SQL and Postgres runs it.
//   - Changing an entity is NOT saved until SaveChangesAsync() (one INSERT/UPDATE per change).
//   - AsNoTracking() for read-only queries: EF doesn't need to remember those entities -> faster.
//
// Lifetime: SCOPED, because it uses AppDbContext (scoped). See Program.cs.
// ============================================================
public class EfEmployeeService(AppDbContext db, IClock clock) : IEmployeeService
{
    public async Task<PagedResponse<EmployeeResponse>> GetAllAsync(EmployeeQuery q, CancellationToken ct)
    {
        // The pipeline steps (EmployeeQueryExtensions) build ONE SQL query; nothing runs until CountAsync/ToListAsync.
        var filtered = db.Employees.AsNoTracking().ApplyFilters(q);
        var total = await filtered.CountAsync(ct);          // SELECT COUNT(*) ...

        var items = await filtered
            .ApplySort(q)
            .ApplyPaging(q.Page, q.PageSize)                  // ... OFFSET x LIMIT y
            .Select(e => e.ToResponse())
            .ToListAsync(ct);

        return new PagedResponse<EmployeeResponse>(total, items, q.Page, q.PageSize);
    }

    public async Task<EmployeeResponse?> GetByIdAsync(int id, CancellationToken ct)
    {
        var e = await db.Employees.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        return e?.ToResponse();
    }

    public async Task<EmployeeResponse> CreateAsync(CreateEmployeeRequest r, CancellationToken ct)
    {
        var entity = new Employee
        {
            // No Id: Postgres generates it (the IDENTITY column). EF fills entity.Id after the INSERT.
            Name = r.Name, Email = r.Email, DepartmentId = r.DepartmentId,
            Salary = r.Salary, HiredOn = clock.GetCurrentTime(),
            PasswordHash = Guid.NewGuid().ToString(),
        };
        db.Employees.Add(entity);
        await db.SaveChangesAsync(ct);                        // INSERT INTO employees ...
        return entity.ToResponse();
    }

    public async Task<EmployeeResponse?> UpdateAsync(int id, UpdateEmployeeRequest r, CancellationToken ct)
    {
        // Tracked (no AsNoTracking): EF remembers the loaded values, so it knows what changed.
        var e = await db.Employees.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (e is null) return null;

        e.Name = r.Name;
        e.Number = r.Number;
        e.DepartmentId = r.DepartmentId;
        e.Salary = r.Salary;
        await db.SaveChangesAsync(ct);                        // UPDATE employees SET ... (changed columns only)
        return e.ToResponse();
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct)
    {
        // ONE "DELETE ... WHERE id = @id" without loading the employee first.
        var deleted = await db.Employees.Where(e => e.Id == id).ExecuteDeleteAsync(ct);
        return deleted > 0;
    }

    public async Task<Result<EmployeeResponse>> PromoteAsync(int id, PromoteRequest r, CancellationToken ct)
    {
        // ORDER OF CHECKS: most basic first (exists? -> can change? -> rules), like TransferEmployeeUseCase.
        var e = await db.Employees.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (e is null) return EmployeeErrors.NotFound(id);

        if (!e.CanChangeJob) return EmployeeErrors.Inactive(e);

        if (r.RaisePercent > Employee.MaxRaisePercent)
            return EmployeeErrors.RaiseTooHigh(Employee.MaxRaisePercent, r.RaisePercent);

        var targetId = r.NewDepartmentId ?? e.DepartmentId;
        var target = await db.Departments.AsNoTracking().FirstOrDefaultAsync(d => d.Id == targetId, ct);
        if (target is null) return DepartmentErrors.DoesNotExist(targetId, nameof(PromoteRequest.NewDepartmentId));

        var newSalary = e.SalaryAfterRaise(r.RaisePercent);
        if (!target.AcceptsSalary(newSalary)) return DepartmentErrors.SalaryOutOfBand(target, newSalary);

        var headcount = await db.Employees.CountAsync(x => x.DepartmentId == target.Id, ct);
        if (!e.IsIn(target) && !target.HasFreeSeat(headcount)) return DepartmentErrors.Full(target, headcount);

        // NOTE: there is no lock or transaction here. Two promotions at the SAME moment
        // could both see "1 free seat". The fix is a DB transaction -> the job of IUnitOfWork (next step).
        e.MoveTo(target, newSalary);
        await db.SaveChangesAsync(ct);
        return e.ToResponse();
    }

    public Task<bool> EmailExistsAsync(string email, CancellationToken ct) =>
        // StringComparison.OrdinalIgnoreCase can't become SQL -> compare lower-case on both sides.
        db.Employees.AnyAsync(e => e.Email.ToLower() == email.ToLower(), ct);
}
