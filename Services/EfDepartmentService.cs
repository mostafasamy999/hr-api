using HrApi.Common.Results;
using HrApi.Data;
using HrApi.Dtos;
using HrApi.Models;
using Microsoft.EntityFrameworkCore;

namespace HrApi.Services;

// ============================================================
// The department use cases (IDepartmentService + IDepartmentLookup), with the data in Postgres.
// Every rule returns a Result: a value OR an Error (DepartmentErrors).
//
// Lifetime: SCOPED (it uses AppDbContext). See Program.cs.
// ============================================================
public class EfDepartmentService(AppDbContext db) : IDepartmentService
{
    public async Task<IReadOnlyList<DepartmentResponse>> GetAllAsync(CancellationToken ct)
    {
        // ONE SQL query: every department + a sub-query that counts its employees.
        //   SELECT d.*, (SELECT count(*) FROM employees e WHERE e.department_id = d.id) ...
        var rows = await db.Departments
            .AsNoTracking()
            .OrderBy(d => d.Id)
            .Select(d => new { Department = d, Count = db.Employees.Count(e => e.DepartmentId == d.Id) })
            .ToListAsync(ct);

        return rows.Select(x => x.Department.ToResponse(x.Count)).ToList();
    }

    public async Task<DepartmentResponse?> GetByIdAsync(int id, CancellationToken ct)
    {
        var d = await db.Departments.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (d is null) return null;

        return d.ToResponse(await CountEmployeesAsync(id, ct));
    }

    public Task<bool> ExistsAsync(int departmentId, CancellationToken ct) =>
        db.Departments.AnyAsync(d => d.Id == departmentId, ct);

    public async Task<Result<DepartmentResponse>> CreateAsync(CreateDepartmentRequest r, CancellationToken ct)
    {
        if (await IsNameTakenAsync(r.Name, exceptId: null, ct)) return DepartmentErrors.NameTaken(r.Name);

        // No Id: Postgres generates it. MaxHeadcount/MinSalary/MaxSalary keep their C# defaults.
        var entity = new Department { Name = r.Name.NormalizeName() };
        db.Departments.Add(entity);
        await db.SaveChangesAsync(ct);
        return entity.ToResponse(employeeCount: 0);
    }

    public async Task<Result<DepartmentResponse>> UpdateAsync(int id, UpdateDepartmentRequest r, CancellationToken ct)
    {
        var d = await db.Departments.FirstOrDefaultAsync(x => x.Id == id, ct);   // tracked: we change it
        if (d is null) return DepartmentErrors.NotFound(id);

        if (await IsNameTakenAsync(r.Name, exceptId: id, ct)) return DepartmentErrors.NameTaken(r.Name);

        d.Name = r.Name.NormalizeName();
        await db.SaveChangesAsync(ct);
        return d.ToResponse(await CountEmployeesAsync(id, ct));
    }

    // BUSINESS RULE: a department with employees can't be deleted.
    // Postgres ALSO protects this (the foreign key on employees.department_id), but checking here first
    // gives the client a clear 409 instead of a database exception (500).
    public async Task<Result<Success>> DeleteAsync(int id, CancellationToken ct)
    {
        var d = await db.Departments.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (d is null) return DepartmentErrors.NotFound(id);

        var employeeCount = await CountEmployeesAsync(id, ct);
        if (employeeCount > 0) return DepartmentErrors.HasEmployees(d, employeeCount);

        db.Departments.Remove(d);
        await db.SaveChangesAsync(ct);
        return new Success();
    }

    private Task<int> CountEmployeesAsync(int departmentId, CancellationToken ct) =>
        db.Employees.CountAsync(e => e.DepartmentId == departmentId, ct);

    // exceptId: when renaming department 2, its own current name does not count as "taken".
    // Written so EF can translate it to SQL:
    // string.Equals(..., OrdinalIgnoreCase) works only in C#, so we compare lower-case on both sides.
    private Task<bool> IsNameTakenAsync(string name, int? exceptId, CancellationToken ct)
    {
        var normalized = name.NormalizeName().ToLower();
        return db.Departments.AnyAsync(d => d.Id != exceptId && d.Name.ToLower() == normalized, ct);
    }
}
