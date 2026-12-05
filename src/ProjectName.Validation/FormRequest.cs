using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace ProjectName.Validation;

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

    /// <summary>Additional rules. They run only after all attribute rules pass.</summary>
    public virtual IEnumerable<ValidationResult> Rules(ValidationContext context) => [];
}
