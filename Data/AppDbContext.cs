using HrApi.Models;
using Microsoft.EntityFrameworkCore;

namespace HrApi.Data;

// ============================================================
// DbContext = EF Core's door to the REAL database (Postgres "hrdb").
//   The data lives in Postgres (database "hrdb"), not in RAM: it survives an app restart.
//
//   - One DbSet<T> per table. Query it with LINQ; EF turns the LINQ into SQL.
//   - Names: with UseSnakeCaseNamingConvention() (Program.cs), EF converts
//       Employees -> employees, DepartmentId -> department_id, HiredOn -> hired_on ...
//     so it matches the tables we created by hand in DBeaver.
//   - Properties WITHOUT a setter (CanChangeJob, SalaryBand) are logic, not columns:
//     EF ignores them automatically.
//   - Lifetime: SCOPED (one per HTTP request). It is NOT thread-safe and it remembers
//     ("tracks") every entity it loaded, so it must never be a singleton.
//
// Android comparison: this is Room's @Database class, and each DbSet is like a DAO.
// ============================================================
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<Department> Departments => Set<Department>();
}
