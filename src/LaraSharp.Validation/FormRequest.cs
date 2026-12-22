using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace LaraSharp.Validation;

/// <summary>
/// Base class for request bodies that carry their own authorization and validation rules.
/// Declare simple rules with data annotation attributes and cross-field rules in <see cref="Rules"/>.
/// </summary>
public abstract class FormRequest
{
    /// <summary>
    /// Decides whether the current caller may send this request. The default allows every caller,
    /// so protect endpoints with authentication and policies, or override this method.
    /// </summary>
    public virtual ValueTask<bool> AuthorizeAsync(HttpContext context) => ValueTask.FromResult(true);

    /// <summary>
    /// Checks a named authorization policy for the current user, optionally against a resource
    /// (resource-based authorization, for example "only the owner may update"). Call it from <see cref="AuthorizeAsync"/>.
    /// </summary>
    /// <param name="context">The current request.</param>
    /// <param name="policy">The policy name.</param>
    /// <param name="resource">The object the policy's handlers evaluate, if any.</param>
    protected static async ValueTask<bool> CheckPolicyAsync(HttpContext context, string policy, object? resource = null)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentException.ThrowIfNullOrWhiteSpace(policy);

        var service = context.RequestServices.GetRequiredService<IAuthorizationService>();
        var result = await service.AuthorizeAsync(context.User, resource, policy);
        return result.Succeeded;
    }

    /// <summary>Additional rules. They run only after all attribute rules pass.</summary>
    public virtual IEnumerable<ValidationResult> Rules(ValidationContext context) => [];
}
