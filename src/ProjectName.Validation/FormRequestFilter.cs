using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;

namespace ProjectName.Validation;

/// <summary>Applies <see cref="FormRequest"/> rules to endpoints.</summary>
public static class FormRequestExtensions
{
    /// <summary>
    /// Authorizes and validates every <see cref="FormRequest"/> argument before the handler runs.
    /// Responds with 403 when not authorized and 422 when invalid. Nested objects are not validated.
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
            var context = new ValidationContext(request, services, items: null);
            var results = new List<ValidationResult>();

            if (Validator.TryValidateObject(request, context, results, validateAllProperties: true))
            {
                results.AddRange(request.Rules(context).Where(result => result != ValidationResult.Success));
            }

            return results
                .SelectMany(
                    result => result.MemberNames.DefaultIfEmpty(string.Empty),
                    (result, member) => (
                        Member: JsonNamingPolicy.CamelCase.ConvertName(member),
                        Message: result.ErrorMessage ?? "The value is invalid."))
                .GroupBy(error => error.Member, error => error.Message)
                .ToDictionary(group => group.Key, group => group.ToArray());
        }
    }
}
