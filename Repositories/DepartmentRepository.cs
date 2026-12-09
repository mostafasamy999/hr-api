using HrApi.Models;
using HrApi.Services;

namespace HrApi.Repositories;

// REPOSITORY for departments: load/save entities only, no rules, no locking
// (see IEmployeeRepository for the full explanation).
public interface IDepartmentRepository
{
    Department? GetById(int id);
}

public class InMemoryDepartmentRepository(HrDataStore store) : IDepartmentRepository
{
    public Department? GetById(int id) => store.Departments.FindById(id);
}
