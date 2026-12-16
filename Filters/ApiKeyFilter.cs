using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace HrApi.Filters;   // namespace = folder name, NOT the class name

// AUTHORIZATION FILTER: runs first in the MVC filter pipeline (before model binding and the action).
// Short-circuit = set context.Result. No next(): if Result stays null, MVC continues.
public class ApiKeyFilter(IConfiguration config, ILogger<ApiKeyFilter> logger) : IAuthorizationFilter
{
    public const string HeaderName = "X-Api-Key";   // the header the client must send

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var expectedKey = config["ApiKey"];
        var request = context.HttpContext.Request;

        var isValid = !string.IsNullOrEmpty(expectedKey)                               // misconfigured -> reject (fail closed)
                      && request.Headers.TryGetValue(HeaderName, out var providedKey)  // bool: found?
                      && providedKey.ToString() == expectedKey;                        // compare the VALUE, not the bool

        if (!isValid)
        {
            logger.LogWarning("Rejected {Method} {Path}: missing or wrong {Header}",
                request.Method, request.Path, HeaderName);
            context.Result = new UnauthorizedResult();   // 401 -> UseStatusCodePages adds a ProblemDetails body
        }
    }
}
