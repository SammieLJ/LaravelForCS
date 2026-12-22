using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Http;

namespace LaraSharp.Authentication;

/// <summary>Answers 401 and 403 from authorization with problem details instead of an empty body.</summary>
internal sealed class ProblemDetailsAuthorizationResultHandler : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler _default = new();

    public async Task HandleAsync(
        RequestDelegate next,
        HttpContext context,
        AuthorizationPolicy policy,
        PolicyAuthorizationResult authorizeResult)
    {
        await _default.HandleAsync(next, context, policy, authorizeResult);

        var response = context.Response;
        if ((authorizeResult.Challenged || authorizeResult.Forbidden)
            && !response.HasStarted
            && response.ContentLength is null
            && response.ContentType is null
            && response.StatusCode is StatusCodes.Status401Unauthorized or StatusCodes.Status403Forbidden)
        {
            await Results.Problem(statusCode: response.StatusCode).ExecuteAsync(context);
        }
    }
}
