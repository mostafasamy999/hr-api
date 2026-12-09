namespace HrApi.Models;

// ENTITY: data + the rules that need ONLY this department's own fields.
// It can't see the employee list, so anything about "how many people work here"
// is passed IN by the caller (service / use case), which can see the data store.
public class Department
{
    public int Id { get; set; }
    public string Name { get; set; } = "";

    // Company rules for this department.
    // Defaults keep POST /api/departments working without sending them.
    public int MaxHeadcount { get; set; } = 10;
    public decimal MinSalary { get; set; } = 1_000m;
    public decimal MaxSalary { get; set; } = 1_000_000m;

    // ---------- rules about ME ----------

    public bool AcceptsSalary(decimal salary) => salary >= MinSalary && salary <= MaxSalary;

    public bool HasFreeSeat(int currentHeadcount) => currentHeadcount < MaxHeadcount;

    public string SalaryBand => $"{MinSalary:N0} - {MaxSalary:N0}";
}
