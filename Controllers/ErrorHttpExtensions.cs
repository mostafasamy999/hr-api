using HrApi.Common.Results;
using Microsoft.AspNetCore.Mvc;

namespace HrApi.Controllers;

// ============================================================
// The ONLY place in the app that knows "ErrorType -> HTTP status code".
// Every controller action ends with:
//     return result.IsSuccess ? Ok(result.Value) : this.ToProblem(result.Error);
// Services / use cases never know about HTTP; controllers never decide status codes by hand.
// ============================================================
public static class ErrorHttpExtensions
{
    public static ActionResult ToProblem(this ControllerBase controller, Error error)
    {
        ActionResult result;
        if (error.Type == ErrorType.Validation)
        {
            // Same 400 shape as automatic validation: { "errors": { "DepartmentId": ["..."] } }
            controller.ModelState.AddModelError(error.Field ?? error.Code, error.Message);
            result = controller.ValidationProblem(controller.ModelState);
        }
        else
        {
            var (status, title) = error.Type switch
            {
                ErrorType.NotFound => (StatusCodes.Status404NotFound, "Not found"),
                ErrorType.Conflict => (StatusCodes.Status409Conflict, "Conflict with current data"),
                ErrorType.BusinessRule => (StatusCodes.Status422UnprocessableEntity, "Business rule broken"),
                // A NEW ErrorType that nobody mapped yet -> crash loudly (500) instead of sending a wrong code.
                _ => throw new InvalidOperationException($"Unmapped error type {error.Type}"),
            };
            result = controller.Problem(title: title, detail: error.Message, statusCode: status);
        }

        // Stable code the client can check: { ..., "code": "Department.Full" }
        if (result is ObjectResult { Value: ProblemDetails problem })
            problem.Extensions["code"] = error.Code;

        return result;
    }
}
