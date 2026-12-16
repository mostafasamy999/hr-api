using System.Linq.Expressions;
using HrApi.Application.Common.Extensions;
using HrApi.Dtos;
using HrApi.Models;

namespace HrApi.Services;

// Each step of the "list employees" pipeline is one small, named method.
// They work on IQueryable, so with EF Core each step becomes part of ONE SQL query.
public static class EmployeeQueryExtensions
{
    public static IQueryable<Employee> ApplyFilters(this IQueryable<Employee> rows, EmployeeQuery q)
    {
        Expression<Func<Employee, bool>> departmentCondition = e =>
            q.DepartmentId == null ||
            e.DepartmentId == q.DepartmentId;

        // Case-insensitive by lower-casing BOTH sides: EF translates ToLower() to SQL lower().
        // Contains(..., StringComparison.OrdinalIgnoreCase) works only in C#; EF can't translate it to SQL.
        var search = string.IsNullOrWhiteSpace(q.Search) ? null : q.Search.ToLower();
        Expression<Func<Employee, bool>> searchCondition = e =>
            search == null ||
            e.Name.ToLower().Contains(search);

        Expression<Func<Employee, bool>> salaryCondition = e =>
            q.MinSalary == null ||
            q.MinSalary <= 0 ||
            e.Salary >= q.MinSalary;

        return rows
            .Where(departmentCondition)
            .Where(searchCondition)
            .Where(salaryCondition);
    }

    public static IQueryable<Employee> ApplySort(this IQueryable<Employee> rows, EmployeeQuery q)
    {
        // Ascending unless the caller asks for "desc".
        var isAsc = !string.Equals(q.sortType, "desc", StringComparison.OrdinalIgnoreCase);

        return q.sortedBy?.ToLowerInvariant() switch
        {
            "salary" => rows.SortBy(isAsc, e => e.Salary),
            "department" => rows.SortBy(isAsc, e => e.DepartmentId),
            "name" => rows.SortBy(isAsc, e => e.Name),
            _ => rows.OrderBy(e => e.Id) // stable default so pages never shuffle
        };
    }

    public static IQueryable<Employee> ApplyPaging(this IQueryable<Employee> rows, int page, int pageSize) =>
        rows.Skip((page - 1) * pageSize).Take(pageSize);
}
