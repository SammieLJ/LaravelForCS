using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace ProjectName.Http;

/// <summary>Registers the framework's error response policy.</summary>
public static class HttpConventions
{
    /// <summary>Adds problem details and the exception-to-response mapping.</summary>
    public static IServiceCollection AddProjectNameHttp(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddProblemDetails();
        services.AddExceptionHandler<ProblemExceptionHandler>();
        return services;
    }

    /// <summary>Adds error handling middleware. Call it before any other middleware.</summary>
    public static IApplicationBuilder UseProjectNameHttp(this IApplicationBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        app.UseExceptionHandler();
        app.UseStatusCodePages();
        return app;
    }

    private sealed class ProblemExceptionHandler(ILogger<ProblemExceptionHandler> logger) : IExceptionHandler
    {
        public async ValueTask<bool> TryHandleAsync(
            HttpContext httpContext,
            Exception exception,
            CancellationToken cancellationToken)
        {
            var (status, title) = exception switch
            {
                HttpException http => (http.StatusCode, http.Message),
                BadHttpRequestException bad => (bad.StatusCode, "The request could not be processed."),
                _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred."),
            };

            if (status >= StatusCodes.Status500InternalServerError)
            {
                logger.LogError(exception, "Request failed with status code {StatusCode}.", status);
            }

            await Results.Problem(statusCode: status, title: title).ExecuteAsync(httpContext);
            return true;
        }
    }
}
