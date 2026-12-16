using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace HrApi.ApiKeyFilterN;

// AUTHORIZATION FILTER: runs FIRST in the MVC filter pipeline,
// before model binding, validation, action filters and the action itself.
// Short-circuit = set context.Result. There is no next(): if Result stays null, MVC continues.
public class ApiKeyFilter(IConfiguration config, ILogger<ApiKeyFilter> logger) : IAuthorizationFilter
{
    private const string HeaderName = "Secrit-Api-Key";

    public void OnAuthorization(AuthorizationFilterContext context)
    {
        var expectedKey = config["ApiKey"];
        var request = context.HttpContext.Request;

        var isValid = !string.IsNullOrEmpty(expectedKey)                       // misconfigured -> reject (fail closed)
                      && request.Headers.TryGetValue(HeaderName, out var providedKey)   // bool: found?
                      && providedKey.ToString() == expectedKey;                // compare the VALUE, not the bool

        if (!isValid)
        {
            logger.LogWarning("Rejected {Method} {Path}: missing or wrong {Header}",
                request.Method, request.Path, HeaderName);

            context.Result = new UnauthorizedResult();   // 401, the action never runs
            return;
        }

    }
}
