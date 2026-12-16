namespace HrApi.Models;

// The ENTITY: how data is stored (in a real app, an EF Core table).
// Mutable class, and it has fields the client must never see (PasswordHash).
// It never leaves the server — controllers return DTOs instead.
//
// It also owns the rules that need ONLY its own data (no list, no database, no DI).
// Rules that need OTHER employees (e.g. "is this email unique?") stay in the service.
public class Employee
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string Number { get; set; } = "";
    public int DepartmentId { get; set; }
    public decimal Salary { get; set; }
    public DateOnly HiredOn { get; set; }
    public string PasswordHash { get; set; } = "";
    public bool IsActive { get; set; } = true; // false = resigned (kept for history)

    // ---------- rules about ME ----------

    // BUSINESS RULE: lives here, not in an attribute. [Range(1, 100)] on the DTO only checks
    // the SHAPE of the input ("is it a sane percent?"). "Max 50%" is a company policy: it can
    // change, depend on role or data, and must hold for every caller (services, use cases, tests).
    public const int MaxRaisePercent = 50;

    // Can HR change my job (department or salary)? Today: only if I still work here.
    // Tomorrow it may also mean "not on probation" — callers won't change, only this line.
    public bool CanChangeJob => IsActive;

    public bool IsIn(Department department) => DepartmentId == department.Id;

    public decimal SalaryAfterRaise(int percent) => Math.Round(Salary * (1 + percent / 100m), 2);

    // ---------- the ONE way to change my job ----------
    // Call it only after every check passed (the caller decides if the move is allowed).
    public void MoveTo(Department department, decimal newSalary)
    {
        DepartmentId = department.Id;
        Salary = newSalary;
    }
}
