using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace ProjectName.Validation.Tests;

public class RequestValidatorTests
{
    private static Dictionary<string, string[]> Validate(FormRequest request, FormRequestOptions? options = null) =>
        new RequestValidator(new ServiceCollection().BuildServiceProvider(), options ?? new FormRequestOptions())
            .Validate(request);

    private sealed class Order : FormRequest
    {
        [Required]
        public string? Reference { get; set; }

        public Address? Shipping { get; set; }

        public List<Line> Lines { get; set; } = [];

        public Dictionary<string, Line> Extras { get; set; } = [];

        public bool RulesRan { get; private set; }

        public override IEnumerable<ValidationResult> Rules(ValidationContext context)
        {
            RulesRan = true;
            return [];
        }
    }

    private sealed class Address
    {
        [Required]
        public string? City { get; set; }
    }

    private sealed class Line : IValidatableObject
    {
        [Required]
        public string? Name { get; set; }

        [Range(1, 10)]
        public int Quantity { get; set; } = 1;

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (Name == "forbidden")
            {
                yield return new ValidationResult("Not allowed.", [nameof(Name)]);
            }
        }
    }

    private sealed class Node
    {
        [Required]
        public string? Name { get; set; }

        public Node? Next { get; set; }
    }

    private sealed class Tree : FormRequest
    {
        public Node? Root { get; set; }
    }

    [Fact]
    public void Valid_request_has_no_errors()
    {
        var order = new Order { Reference = "A1", Shipping = new Address { City = "Ljubljana" }, Lines = [new Line { Name = "x" }] };

        Assert.Empty(Validate(order));
        Assert.True(order.RulesRan);
    }

    [Fact]
    public void Top_level_errors_use_camel_case_keys()
    {
        Assert.Contains("reference", Validate(new Order()).Keys);
    }

    [Fact]
    public void Nested_object_errors_use_a_path()
    {
        var errors = Validate(new Order { Reference = "A1", Shipping = new Address() });

        Assert.Equal(["shipping.city"], errors.Keys);
    }

    [Fact]
    public void Collection_items_are_validated_by_index()
    {
        var order = new Order { Reference = "A1", Lines = [new Line { Name = "ok" }, new Line { Quantity = 99 }] };

        var errors = Validate(order);

        Assert.Equal(["lines[1].name", "lines[1].quantity"], errors.Keys.Order().ToArray());
    }

    [Fact]
    public void Dictionary_values_are_validated_by_key()
    {
        var order = new Order { Reference = "A1", Extras = { ["gift"] = new Line() } };

        Assert.Equal(["extras[gift].name"], Validate(order).Keys);
    }

    [Fact]
    public void IValidatableObject_runs_on_nested_items()
    {
        var order = new Order { Reference = "A1", Lines = [new Line { Name = "forbidden" }] };

        var errors = Validate(order);

        Assert.Equal("Not allowed.", Assert.Single(errors["lines[0].name"]));
    }

    [Fact]
    public void Rules_do_not_run_while_nested_errors_exist()
    {
        var order = new Order { Reference = "A1", Shipping = new Address() };

        Validate(order);

        Assert.False(order.RulesRan);
    }

    [Fact]
    public void Cycles_terminate_and_report_each_error_once()
    {
        var node = new Node();
        node.Next = node;

        var errors = Validate(new Tree { Root = node });

        Assert.Equal(["root.name"], errors.Keys);
        Assert.Single(errors["root.name"]);
    }

    [Fact]
    public void Nesting_beyond_the_depth_limit_is_rejected_without_echoing_values()
    {
        Node? chain = null;
        for (var i = 0; i < 20; i++)
        {
            chain = new Node { Name = "secret-value", Next = chain };
        }

        var errors = Validate(new Tree { Root = chain }, new FormRequestOptions { MaxDepth = 3 });

        var message = Assert.Single(errors.Values.SelectMany(m => m));
        Assert.Contains("3 levels", message);
        Assert.DoesNotContain("secret-value", message);
    }

    [Fact]
    public void Collections_over_the_limit_are_rejected_and_not_walked()
    {
        var order = new Order { Reference = "A1", Lines = Enumerable.Range(0, 11).Select(_ => new Line()).ToList() };

        var errors = Validate(order, new FormRequestOptions { MaxCollectionItems = 10 });

        Assert.Equal(["lines"], errors.Keys);
    }

    [Fact]
    public void Too_many_objects_stops_validation()
    {
        var order = new Order { Reference = "A1", Lines = Enumerable.Range(0, 50).Select(_ => new Line { Name = "x" }).ToList() };

        var errors = Validate(order, new FormRequestOptions { MaxObjects = 10 });

        Assert.Contains("", errors.Keys);
    }

    [Fact]
    public void Framework_types_and_leaf_values_are_not_entered()
    {
        var order = new Order { Reference = "A1", Lines = [new Line { Name = "x" }] };

        Assert.Empty(Validate(order));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Options_reject_non_positive_limits(int value)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new FormRequestOptions { MaxDepth = value });
        Assert.Throws<ArgumentOutOfRangeException>(() => new FormRequestOptions { MaxCollectionItems = value });
        Assert.Throws<ArgumentOutOfRangeException>(() => new FormRequestOptions { MaxObjects = value });
    }
}
