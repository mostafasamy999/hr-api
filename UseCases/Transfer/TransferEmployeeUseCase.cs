using HrApi.Common.Results;
using HrApi.Dtos;
using HrApi.Models;
using HrApi.Repositories;

namespace HrApi.UseCases.Transfer;

// ============================================================
// USE CASE = one business ACTION whose rules need more than one area of the system.
//   "Move employee X to department Y with salary Z" needs employee data AND department data.
//
// WHO DOES WHAT here:
//   Repositories -> LOAD the entities (no rules, no locking)
//   Entities     -> answer the RULES (CanChangeJob, AcceptsSalary, HasFreeSeat) and change themselves (MoveTo)
//   Errors       -> EmployeeErrors / DepartmentErrors describe each failure ONCE
//   Unit of work -> makes load + check + change ONE atomic step (no other request in the middle)
//   This class   -> only the ORDER of the steps; returns Result<T> (a value OR an Error)
//
// Why not call EmployeeService / DepartmentService?
//   Each service method locks and unlocks on its own (check and write would be separate steps -> race),
//   and they return DTOs, which don't have the entity rules.
//
// ORDER OF CHECKS: most basic first, so the client gets the most useful error:
//   does the employee exist? -> does the department exist? -> can THIS employee move? -> does the department allow it?
// ============================================================
public class TransferEmployeeUseCase(
    IEmployeeRepository employees,
    IDepartmentRepository departments,
    IUnitOfWork unitOfWork)
{
    public Task<Result<EmployeeResponse>> ExecuteAsync(int employeeId, TransferRequest r, CancellationToken ct) =>
        unitOfWork.ExecuteAsync(() => Transfer(employeeId, r), ct);

    // Runs INSIDE the unit of work.
    private Result<EmployeeResponse> Transfer(int employeeId, TransferRequest r)
    {
        // ---------- LOAD ----------
        var employee = employees.GetById(employeeId);
        if (employee is null) return EmployeeErrors.NotFound(employeeId);

        var target = departments.GetById(r.DepartmentId);
        if (target is null) return DepartmentErrors.DoesNotExist(r.DepartmentId, nameof(TransferRequest.DepartmentId));

        // ---------- ASK THE ENTITIES ----------
        if (!employee.CanChangeJob) return EmployeeErrors.Inactive(employee);

        if (employee.IsIn(target)) return EmployeeErrors.AlreadyInDepartment(employee, target);

        if (!target.AcceptsSalary(r.NewSalary)) return DepartmentErrors.SalaryOutOfBand(target, r.NewSalary);

        // The department can't count its own people (it can't see the list) -> the repository counts, we pass it in.
        var headcount = employees.CountInDepartment(target.Id);
        if (!target.HasFreeSeat(headcount)) return DepartmentErrors.Full(target, headcount);

        // ---------- CHANGE (only after EVERY check passed) ----------
        // The unit of work saves it (in-memory: already saved; EF Core: SaveChanges at the end).
        employee.MoveTo(target, r.NewSalary);
        return employee.ToResponse();
    }
}
