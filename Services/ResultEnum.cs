using HrApi.Dtos;

namespace HrApi.Services;

// A promotion can fail in more than one way, so returning null is not enough anymore.
// The SERVICE decides what went wrong (business rules); the controller/endpoint only
// turns each status into the right HTTP response.
public enum ResultEnum
{
    Success,
    EmployeeNotFound,     // -> 404
    DepartmentNotFound,   // -> 400 (bad input, same as create/update)
    RaiseTooHigh,         // -> 422 (valid input, but breaks a business rule)
    EmployeeInactive,     // -> 409 (resigned employees can't be promoted)
    SalaryOutOfBand,      // -> 422 (new salary is outside the department's band)
    DepartmentFull,       // -> 409 (new department has no free seat)
}

public record ResultStatus(ResultEnum Enum, EmployeeResponse? Employee = null, string? Error = null)
{
    public static ResultStatus Ok(EmployeeResponse employee) => new(ResultEnum.Success, employee);
    public static ResultStatus Fail(ResultEnum @enum, string error) => new(@enum, Error: error);
}
