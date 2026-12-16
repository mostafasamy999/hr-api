using HrApi.Data;
using HrApi.Models;

namespace HrApi.Repositories;

// REPOSITORY for departments: load/save entities only, no rules, no locking
// (see IEmployeeRepository for the full explanation).
public interface IDepartmentRepository
{
    Department? GetById(int id);
}

// EF Core version (see EfEmployeeRepository for why it is tracked and sync).
public class EfDepartmentRepository(AppDbContext db) : IDepartmentRepository
{
    public Department? GetById(int id) => db.Departments.FirstOrDefault(d => d.Id == id);
}
