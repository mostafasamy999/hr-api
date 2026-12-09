using System.Diagnostics.CodeAnalysis;

namespace HrApi.Common.Results;

// ============================================================
// RESULT<T> = "either a T (success) or an Error". Like Either<Failure, T> in Flutter.
//   - The method signature tells the truth: Task<Result<EmployeeResponse>> says "this can fail".
//   - No exceptions for normal business cases (not found, full, rule broken).
//   - ONE type for every service / use case -> no enum per API.
//
// Implicit conversions keep the code short:
//   return employee.ToResponse();            // -> success
//   return DepartmentErrors.Full(d, count);  // -> failure
// ============================================================
public sealed class Result<T>
{
    private Result(T value) => Value = value;
    private Result(Error error) => Error = error;

    public T? Value { get; }
    public Error? Error { get; }

    // After `if (result.IsSuccess)` the compiler knows Value is not null; in the else branch, Error is not null.
    [MemberNotNullWhen(true, nameof(Value))]
    [MemberNotNullWhen(false, nameof(Error))]
    public bool IsSuccess => Error is null;

    public static implicit operator Result<T>(T value) => new(value);
    public static implicit operator Result<T>(Error error) => new(error);
}

// "It worked, nothing to return" (like void). Used as Result<Success>, e.g. for DELETE.
public readonly record struct Success;
