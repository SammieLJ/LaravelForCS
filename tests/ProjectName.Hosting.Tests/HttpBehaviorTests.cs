using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using ProjectName.Http;
using ProjectName.Routing;
using ProjectName.Validation;
using Xunit;

namespace ProjectName.Hosting.Tests;

public sealed class HttpBehaviorTests
{
    [Fact]
    public async Task Create_RunsConfigurationBeforeBuild()
    {
        await using var app = ProjectNameApplication.Create([], builder => builder.Services.AddSingleton<Marker>());

        Assert.NotNull(app.Services.GetService<Marker>());
    }

    [Theory]
    [InlineData("/teapot", HttpStatusCode.Conflict, "Already exists.")]
    [InlineData("/crash", HttpStatusCode.InternalServerError, "An unexpected error occurred.")]
    [InlineData("/missing", HttpStatusCode.NotFound, "Not Found")]
    public async Task Errors_AreReturnedAsProblemDetails(string path, HttpStatusCode status, string title)
    {
        await using var app = await StartAsync();
        using var client = app.GetTestClient();

        using var response = await client.GetAsync(path);
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Contains(title, body);
        Assert.DoesNotContain("secret detail", body);
    }

    [Fact]
    public async Task MalformedBody_ReturnsBadRequest()
    {
        await using var app = await StartAsync();
        using var client = app.GetTestClient();
        using var content = new StringContent("{", Encoding.UTF8, "application/json");

        using var response = await client.PostAsync("/bookings", content);
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        // The parser's message names types and paths, so it must not reach the client. The title depends on whether
        // ASP.NET Core or the framework's handler answers, so only the shape is checked.
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.DoesNotContain("Json", body, StringComparison.Ordinal);
        Assert.DoesNotContain("Path:", body, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(2, 1, true, HttpStatusCode.UnprocessableEntity)]
    [InlineData(1, 2, false, HttpStatusCode.Forbidden)]
    [InlineData(1, 2, true, HttpStatusCode.OK)]
    public async Task FormRequest_IsAuthorizedAndValidated(int from, int to, bool allowed, HttpStatusCode expected)
    {
        await using var app = await StartAsync();
        using var client = app.GetTestClient();

        using var response = await client.PostAsJsonAsync("/bookings", new { from, to, allowed });

        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task FormRequest_ValidatesNestedItemsAndReportsPaths()
    {
        await using var app = await StartAsync();
        using var client = app.GetTestClient();

        using var response = await client.PostAsJsonAsync(
            "/baskets",
            new { items = new object[] { new { name = "ok" }, new { name = "" } } });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("items[1].name", body, StringComparison.Ordinal);
        Assert.DoesNotContain("items[0]", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task FormRequest_AcceptsValidNestedItems()
    {
        await using var app = await StartAsync();
        using var client = app.GetTestClient();

        using var response = await client.PostAsJsonAsync("/baskets", new { items = new[] { new { name = "ok" } } });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task FormRequest_RejectsOversizedCollections()
    {
        await using var app = await StartAsync();
        using var client = app.GetTestClient();

        var items = Enumerable.Range(0, 1001).Select(_ => new { name = "x" });
        using var response = await client.PostAsJsonAsync("/baskets", new { items });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Fact]
    public async Task Middleware_RunsInRegistrationOrder()
    {
        await using var app = await StartAsync();
        using var client = app.GetTestClient();

        Assert.Equal("first,second", await client.GetStringAsync("/order"));
    }

    [Fact]
    public async Task ListRoutes_IncludesGroupedResourceNames()
    {
        await using var app = ProjectNameApplication.Create(
            [],
            builder => builder.Services.AddScoped<Web.Controllers.PostController>());
        app.MapGroup("/api").MapResource<Web.Controllers.PostController, Web.Requests.PostRequest>("/posts");

        var names = app.ListRoutes().Select(route => route.Name).ToArray();

        Assert.Equal(5, names.Length);
        Assert.Contains("posts.show", names);
    }

    private static async Task<WebApplication> StartAsync()
    {
        var app = ProjectNameApplication.Create([], builder =>
        {
            builder.WebHost.UseTestServer();
            builder.Services.AddProjectNameHttp();
        });

        app.UseProjectNameHttp();
        app.Use((context, next) =>
        {
            context.Items["order"] = "first";
            return next(context);
        });
        app.Use((context, next) =>
        {
            context.Items["order"] += ",second";
            return next(context);
        });

        app.MapGet("/order", (HttpContext context) => Results.Text((string)context.Items["order"]!));
        app.MapGet("/teapot", IResult () => throw new HttpException(409, "Already exists."));
        app.MapGet("/crash", IResult () => throw new InvalidOperationException("secret detail"));
        app.MapPost("/bookings", (Booking booking) => Results.Ok()).WithFormRequests();
        app.MapPost("/baskets", (Basket basket) => Results.Ok()).WithFormRequests();

        await app.StartAsync();
        return app;
    }

    private sealed class Marker
    {
    }

    public sealed class Basket : FormRequest
    {
        public List<BasketItem> Items { get; set; } = [];
    }

    public sealed class BasketItem
    {
        [Required]
        public string? Name { get; set; }
    }

    public sealed class Booking : FormRequest
    {
        public int From { get; set; }

        public int To { get; set; }

        public bool Allowed { get; set; }

        public override ValueTask<bool> AuthorizeAsync(HttpContext context) => ValueTask.FromResult(Allowed);

        public override IEnumerable<ValidationResult> Rules(ValidationContext context)
        {
            if (To <= From)
            {
                yield return new ValidationResult("To must be after From.", [nameof(To)]);
            }
        }
    }
}
