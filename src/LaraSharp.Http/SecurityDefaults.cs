using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.HttpsPolicy;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace LaraSharp.Http;

/// <summary>Conservative HTTP security defaults. See <see cref="SecurityDefaultsOptions"/> for the switches.</summary>
public static class SecurityDefaults
{
    private const string CorsPolicyName = "LaraSharp";

    /// <summary>
    /// Registers the services behind <see cref="UseLaraSharpSecurityDefaults"/>: settings from the
    /// <c>SecurityDefaults</c> section (validated at start-up), HSTS and redirection, a rate limiter and, only when
    /// origins are listed, a CORS policy.
    /// </summary>
    public static IServiceCollection AddLaraSharpSecurityDefaults(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddOptions<SecurityDefaultsOptions>()
            .Bind(configuration.GetSection(SecurityDefaultsOptions.SectionName))
            .ValidateOnStart();
        services.TryAddEnumerable(
            ServiceDescriptor.Singleton<IValidateOptions<SecurityDefaultsOptions>, SecurityDefaultsValidator>());

        services.AddHsts(_ => { });
        services.AddHttpsRedirection(_ => { });
        services.AddRateLimiter(_ => { });
        services.AddCors();

        services.AddOptions<HstsOptions>().Configure<IOptions<SecurityDefaultsOptions>>((hsts, settings) =>
            hsts.MaxAge = TimeSpan.FromDays(settings.Value.Https.HstsMaxAgeDays));

        services.AddOptions<HttpsRedirectionOptions>().Configure<IOptions<SecurityDefaultsOptions>>((redirect, settings) =>
            redirect.HttpsPort = settings.Value.Https.Port);

        services.AddOptions<RateLimiterOptions>().Configure<IOptions<SecurityDefaultsOptions>>((limiter, settings) =>
        {
            var rate = settings.Value.RateLimit;
            limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            limiter.OnRejected = async (context, _) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    context.HttpContext.Response.Headers.RetryAfter =
                        ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
                }

                await Results.Problem(statusCode: StatusCodes.Status429TooManyRequests).ExecuteAsync(context.HttpContext);
            };

            // One counter per client address. Behind a reverse proxy, configure forwarded headers so the address is the client's.
            limiter.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                RateLimitPartition.GetFixedWindowLimiter(
                    context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = rate.PermitLimit,
                        Window = TimeSpan.FromSeconds(rate.WindowSeconds),
                        QueueLimit = 0,
                        AutoReplenishment = true,
                    }));
        });

        services.AddOptions<CorsOptions>().Configure<IOptions<SecurityDefaultsOptions>>((cors, settings) =>
        {
            var origins = settings.Value.Cors.AllowedOrigins;
            if (origins.Length > 0)
            {
                cors.AddPolicy(CorsPolicyName, policy => policy
                    .WithOrigins(origins)
                    .WithMethods("GET", "POST", "PUT", "PATCH", "DELETE")
                    .AllowAnyHeader());
            }
        });

        return services;
    }

    /// <summary>
    /// Applies the defaults: response headers, HTTPS redirection and HSTS (not in Development), CORS (only when origins
    /// are configured), the rate limiter and the request body size limit. Call it after
    /// <c>UseLaraSharpHttp()</c> and before authentication.
    /// </summary>
    public static IApplicationBuilder UseLaraSharpSecurityDefaults(this IApplicationBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var settings = app.ApplicationServices.GetRequiredService<IOptions<SecurityDefaultsOptions>>().Value;
        var environment = app.ApplicationServices.GetRequiredService<IHostEnvironment>();

        if (settings.Headers.Enabled)
        {
            app.Use(async (context, next) =>
            {
                // Added when the response starts, because the exception handler clears headers set before it ran.
                context.Response.OnStarting(
                    static state =>
                    {
                        var headers = ((HttpContext)state).Response.Headers;
                        headers.TryAdd("X-Content-Type-Options", "nosniff");
                        headers.TryAdd("X-Frame-Options", "DENY");
                        headers.TryAdd("Referrer-Policy", "no-referrer");
                        return Task.CompletedTask;
                    },
                    context);
                await next(context);
            });
        }

        if (settings.Https.Enabled && !environment.IsDevelopment())
        {
            app.UseHsts();
            app.UseHttpsRedirection();
        }

        // Before the limits, so that a browser on an allowed origin can read their 413 and 429 responses.
        if (settings.Cors.AllowedOrigins.Length > 0)
        {
            app.UseCors(CorsPolicyName);
        }

        // Before the size check, so that rejected requests count too.
        if (settings.RateLimit.Enabled)
        {
            app.UseRateLimiter();
        }

        if (settings.Body.Enabled)
        {
            var limit = settings.Body.MaxBytes;
            app.Use(async (context, next) =>
            {
                if (context.Request.ContentLength > limit)
                {
                    await Results.Problem(statusCode: StatusCodes.Status413PayloadTooLarge).ExecuteAsync(context);
                    return;
                }

                // Bodies without a length are cut off by the server while they are read.
                var feature = context.Features.Get<IHttpMaxRequestBodySizeFeature>();
                if (feature is { IsReadOnly: false })
                {
                    feature.MaxRequestBodySize = limit;
                }

                await next(context);
            });
        }

        return app;
    }
}
