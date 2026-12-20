using System.ComponentModel.DataAnnotations;
using LaraSharp.Validation;

namespace LaraSharp.Web.Requests;

public sealed class PostRequest : FormRequest
{
    [Required]
    [StringLength(120, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;
}
