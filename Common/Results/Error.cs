namespace HrApi.Common.Results;

// ============================================================
// ERROR = what went wrong, in a way EVERY layer understands.
//   Type    -> the KIND of failure. A small FIXED list; the controller turns it into an HTTP code.
//   Code    -> stable id like "Department.Full". The Flutter app can check it (text may change, code doesn't).
//   Message -> human text for logs / the user.
//   Field   -> only for Validation: which request field is wrong (shows under "errors" in the 400 body).
//
// You never add a new ErrorType per API. You add a new ERROR (one line) in EmployeeErrors / DepartmentErrors.
// ============================================================
public enum ErrorType
{
    Validation,    // -> 400  the request points to something invalid (e.g. a departmentId that doesn't exist)
    NotFound,      // -> 404  the URL points to nothing
    Conflict,      // -> 409  valid request, but it clashes with the CURRENT data (full, name taken…)
    BusinessRule,  // -> 422  valid request, but a company rule says no (raise > 50%…)
}

public sealed record Error(string Code, string Message, ErrorType Type, string? Field = null)
{
    public static Error Validation(string code, string message, string field) =>
        new(code, message, ErrorType.Validation, field);

    public static Error NotFound(string code, string message) => new(code, message, ErrorType.NotFound);

    public static Error Conflict(string code, string message) => new(code, message, ErrorType.Conflict);

    public static Error BusinessRule(string code, string message) => new(code, message, ErrorType.BusinessRule);
}
