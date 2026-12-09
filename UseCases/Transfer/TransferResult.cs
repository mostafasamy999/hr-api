using HrApi.Dtos;

namespace HrApi.UseCases.Transfer;

// Every way a transfer can end. The use case decides WHICH one;
// the controller only decides the HTTP code for it.
public enum TransferStatus
{
    Success,
    EmployeeNotFound,    // -> 404 (the URL points to nothing)
    DepartmentNotFound,  // -> 400 (bad value in the body)
    EmployeeInactive,    // -> 409 (conflicts with the employee's current state)
    SameDepartment,      // -> 422 (valid input, but makes no sense as a transfer)
    SalaryOutOfBand,     // -> 422 (breaks the department's salary rule)
    DepartmentFull,      // -> 409 (conflicts with the department's current state)
}

public record TransferResult(TransferStatus Status, EmployeeResponse? Employee = null, string? Error = null)
{
    public static TransferResult Ok(EmployeeResponse employee) => new(TransferStatus.Success, employee);
    public static TransferResult Fail(TransferStatus status, string error) => new(status, Error: error);
}
