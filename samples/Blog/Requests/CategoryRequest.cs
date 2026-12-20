using System.ComponentModel.DataAnnotations;
using LaraSharp.Validation;

namespace Blog.Requests;

public sealed class CategoryRequest : FormRequest
{
    [Required]
    [StringLength(120, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;
}
