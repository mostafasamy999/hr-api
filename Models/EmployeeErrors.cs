using HrApi.Common.Results;

namespace HrApi.Models;

// Every way an EMPLOYEE action can fail, defined ONCE.
// Services and use cases return these; they never build error text themselves.
public static class EmployeeErrors
{
    public static Error NotFound(int id) =>
        Error.NotFound("Employee.NotFound", $"Employee with id {id} does not exist.");

    public static Error Inactive(Employee e) =>
        Error.Conflict("Employee.Inactive", $"{e.Name} is not an active employee.");

    public static Error AlreadyInDepartment(Employee e, Department d) =>
        Error.BusinessRule("Employee.AlreadyInDepartment", $"{e.Name} is already in {d.Name}.");

    public static Error RaiseTooHigh(int max, int asked) =>
        Error.BusinessRule("Employee.RaiseTooHigh",
            $"A promotion raise can be at most {max}%. You asked for {asked}%.");
}
