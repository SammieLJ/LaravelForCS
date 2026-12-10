using System.ComponentModel.DataAnnotations;
using ProjectName.Validation;

namespace Blog.Requests;

public sealed class PostRequest : FormRequest
{
    [Required]
    [StringLength(120, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;
}
