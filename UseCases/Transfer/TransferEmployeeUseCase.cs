using HrApi.Dtos;
using HrApi.Services;

namespace HrApi.UseCases.Transfer;

// ============================================================
// USE CASE = one business ACTION whose rules need more than one area of the system.
//   "Move employee X to department Y with salary Z" needs:
//     - employee data   (exists? active? current department?)
//     - department data (exists? salary band? free seat?)
//   No single service owns all of that, so the rules live HERE, in one place.
//   The controller calls only this class; EmployeeService and DepartmentService don't know about each other.
//
// CHECK + WRITE TOGETHER:
//   All reads and the write happen under ONE lock. If we checked "free seat" in one call and
//   saved in another, two HR users could both take the last seat (race condition).
//   With EF Core this lock becomes a DbContext transaction + DB constraints.
//
// ORDER OF CHECKS: most basic first, so the client gets the most useful error:
//   does the employee exist? -> does the department exist? -> can THIS employee move? -> does the department allow it?
// ============================================================
public class TransferEmployeeUseCase(HrDataStore store)
{
    public Task<TransferResult> ExecuteAsync(int employeeId, TransferRequest r, CancellationToken ct)
    {
        lock (store.Gate)
        {
            // ---------- READ + CHECK ----------
            var employee = store.Employees.FirstOrDefault(e => e.Id == employeeId);
            if (employee is null)
                return Fail(TransferStatus.EmployeeNotFound, $"Employee with id {employeeId} does not exist.");

            var target = store.Departments.FindById(r.DepartmentId);
            if (target is null)
                return Fail(TransferStatus.DepartmentNotFound, $"Department with id {r.DepartmentId} does not exist.");

            // The use case does NOT know the rules. It ASKS the entities (each rule lives in one place)
            // and only decides the ORDER and which status to return.
            if (!employee.CanChangeJob)
                return Fail(TransferStatus.EmployeeInactive, $"{employee.Name} is not an active employee.");

            if (employee.IsIn(target))
                return Fail(TransferStatus.SameDepartment, $"{employee.Name} is already in {target.Name}.");

            if (!target.AcceptsSalary(r.NewSalary))
                return Fail(TransferStatus.SalaryOutOfBand,
                    $"{target.Name} salaries must be {target.SalaryBand}. You sent {r.NewSalary:N0}.");

            // The department can't count its own people (it can't see the list) -> we count and pass it in.
            var headcount = store.Employees.CountInDepartment(target.Id);
            if (!target.HasFreeSeat(headcount))
                return Fail(TransferStatus.DepartmentFull,
                    $"{target.Name} is full ({headcount}/{target.MaxHeadcount}).");

            // ---------- WRITE (only after EVERY check passed) ----------
            employee.MoveTo(target, r.NewSalary);
            return Task.FromResult(TransferResult.Ok(employee.ToResponse()));
        }
    }

    private static Task<TransferResult> Fail(TransferStatus status, string error) =>
        Task.FromResult(TransferResult.Fail(status, error));
}
