namespace HrApi.Services;

// PURE functions (FP): the result depends only on the inputs, and they change nothing.
// No lock, no DI, no state -> trivial to unit test, and any IDepartmentService can reuse them.
// (The list helpers that lived here — FindById, IsNameTaken, CountInDepartment — worked on C# lists.
//  With Postgres those questions are SQL queries now: see EfDepartmentService.)
public static class DepartmentQueryExtensions
{
    // " backend " and "Backend" are the same name.
    public static string NormalizeName(this string name) => name.Trim();
}
