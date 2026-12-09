using HrApi.Common.Results;

namespace HrApi.Models;

// Every way a DEPARTMENT action can fail, defined ONCE.
public static class DepartmentErrors
{
    // The department id is in the URL (/api/departments/99) -> 404.
    public static Error NotFound(int id) =>
        Error.NotFound("Department.NotFound", $"Department with id {id} does not exist.");

    // The department id is in the BODY ({ "departmentId": 99 }) -> 400 on that field.
    // Same fact, different HTTP meaning: the URL is fine, the INPUT is wrong.
    public static Error DoesNotExist(int id, string field) =>
        Error.Validation("Department.DoesNotExist", $"Department with id {id} does not exist.", field);

    public static Error NameTaken(string name) =>
        Error.Conflict("Department.NameTaken", $"A department named '{name.Trim()}' already exists.");

    public static Error HasEmployees(Department d, int count) =>
        Error.Conflict("Department.HasEmployees",
            $"Department '{d.Name}' still has {count} employee(s). Move them first.");

    public static Error Full(Department d, int headcount) =>
        Error.Conflict("Department.Full", $"{d.Name} is full ({headcount}/{d.MaxHeadcount}).");

    public static Error SalaryOutOfBand(Department d, decimal salary) =>
        Error.BusinessRule("Department.SalaryOutOfBand",
            $"{d.Name} salaries must be {d.SalaryBand}. Got {salary:N0}.");
}
