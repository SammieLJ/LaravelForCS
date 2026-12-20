using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace ProjectName.Validation;

/// <summary>Applies <see cref="FormRequest"/> rules to endpoints.</summary>
public static class FormRequestExtensions
{
    /// <summary>
    /// Authorizes and validates every <see cref="FormRequest"/> argument before the handler runs.
    /// Responds with 403 when not authorized and 422 when invalid. Nested objects, collection items and
    /// dictionary values are validated too; see <see cref="FormRequestOptions"/> for the limits.
    /// </summary>
    public static TBuilder WithFormRequests<TBuilder>(this TBuilder builder)
        where TBuilder : IEndpointConventionBuilder
    {
        ArgumentNullException.ThrowIfNull(builder);
        return builder.AddEndpointFilter(new FormRequestFilter());
    }

    private sealed class FormRequestFilter : IEndpointFilter
    {
        public async ValueTask<object?> InvokeAsync(
            EndpointFilterInvocationContext context,
            EndpointFilterDelegate next)
        {
            var http = context.HttpContext;

            foreach (var request in context.Arguments.OfType<FormRequest>())
            {
                if (!await request.AuthorizeAsync(http))
                {
                    return Results.Problem(statusCode: StatusCodes.Status403Forbidden);
                }

                var errors = Validate(request, http.RequestServices);
                if (errors.Count > 0)
                {
                    return Results.ValidationProblem(errors, statusCode: StatusCodes.Status422UnprocessableEntity);
                }
            }

            return await next(context);
        }

        private static Dictionary<string, string[]> Validate(FormRequest request, IServiceProvider services)
        {
            var options = services.GetService<IOptions<FormRequestOptions>>()?.Value ?? new FormRequestOptions();
            return new RequestValidator(services, options).Validate(request);
        }
    }
}
