using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace LaraSharp.Authentication;

/// <summary>Registers JWT bearer authentication.</summary>
public static class AuthenticationExtensions
{
    /// <summary>
    /// Validates JWT bearer tokens using the <c>Authentication:Jwt</c> section (see <see cref="JwtAuthenticationOptions"/>).
    /// Invalid settings stop the application at start-up. Tokens must be signed, unexpired, and carry the configured
    /// audience (and issuer). The framework does not store users, handle passwords or issue tokens.
    /// </summary>
    public static IServiceCollection AddLaraSharpAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddOptions<JwtAuthenticationOptions>()
            .Bind(configuration.GetSection(JwtAuthenticationOptions.SectionName))
            .ValidateOnStart();
        services.TryAddEnumerable(
            ServiceDescriptor.Singleton<IValidateOptions<JwtAuthenticationOptions>, JwtAuthenticationOptionsValidator>());

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
        services.TryAddEnumerable(
            ServiceDescriptor.Singleton<IConfigureOptions<JwtBearerOptions>, ConfigureJwtBearer>());
        services.AddAuthorization();
        // AddAuthorization registers the default handler with TryAdd, so replace it.
        services.Replace(
            ServiceDescriptor.Singleton<IAuthorizationMiddlewareResultHandler, ProblemDetailsAuthorizationResultHandler>());

        return services;
    }

    private sealed class ConfigureJwtBearer(IOptions<JwtAuthenticationOptions> settings, IHostEnvironment environment)
        : IConfigureNamedOptions<JwtBearerOptions>
    {
        public void Configure(JwtBearerOptions options) => Configure(JwtBearerDefaults.AuthenticationScheme, options);

        public void Configure(string? name, JwtBearerOptions options)
        {
            if (name != JwtBearerDefaults.AuthenticationScheme)
            {
                return;
            }

            // Reading Value validates the settings, so a bad configuration never reaches token validation.
            var jwt = settings.Value;

            options.MapInboundClaims = false;
            options.SaveToken = false;
            // The reason a token was refused is logged; it is sent to the caller only in Development.
            options.IncludeErrorDetails = environment.IsDevelopment();
            options.RequireHttpsMetadata = jwt.RequireHttpsMetadata;
            options.Audience = jwt.Audience;

            var validation = options.TokenValidationParameters;
            validation.ValidateAudience = true;
            validation.ValidAudience = jwt.Audience;
            validation.ValidateLifetime = true;
            validation.RequireExpirationTime = true;
            validation.RequireSignedTokens = true;
            validation.ClockSkew = TimeSpan.FromMinutes(1);
            validation.ValidateIssuer = true;
            validation.NameClaimType = JwtRegisteredClaimNames.Name;

            if (!string.IsNullOrWhiteSpace(jwt.Issuer))
            {
                validation.ValidIssuer = jwt.Issuer;
            }

            if (!string.IsNullOrWhiteSpace(jwt.Authority))
            {
                options.Authority = jwt.Authority;
                return;
            }

            validation.ValidateIssuerSigningKey = true;
            validation.IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.SigningKey!));
            validation.ValidAlgorithms =
                [SecurityAlgorithms.HmacSha256, SecurityAlgorithms.HmacSha384, SecurityAlgorithms.HmacSha512];
        }
    }
}
