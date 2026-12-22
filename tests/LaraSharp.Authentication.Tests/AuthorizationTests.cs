using System.ComponentModel.DataAnnotations;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using LaraSharp.Routing;
using LaraSharp.Validation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace LaraSharp.Authentication.Tests;

public sealed class AuthorizationTests
{
    private sealed class Item
    {
        [Required]
        public string? Name { get; set; }
    }

    private sealed class ItemController : IResourceController<Item>
    {
        public Task<IResult> Index(CancellationToken cancellationToken) => Task.FromResult(Results.Ok());

        public Task<IResult> Show(int id, CancellationToken cancellationToken) => Task.FromResult(Results.Ok());

        public Task<IResult> Store(Item input, CancellationToken cancellationToken) => Task.FromResult(Results.Ok());

        public Task<IResult> Update(int id, Item input, CancellationToken cancellationToken) => Task.FromResult(Results.Ok());

        public Task<IResult> Destroy(int id, CancellationToken cancellationToken) => Task.FromResult(Results.Ok());
    }

    private sealed class OwnerRequirement : IAuthorizationRequirement
    {
    }

    private sealed class OwnedNote : FormRequest
    {
        public string? Owner { get; set; }

        public override ValueTask<bool> AuthorizeAsync(HttpContext context) => CheckPolicyAsync(context, "owner", this);
    }

    private sealed class OwnerHandler : AuthorizationHandler<OwnerRequirement, OwnedNote>
    {
        protected override Task HandleRequirementAsync(
            AuthorizationHandlerContext context,
            OwnerRequirement requirement,
            OwnedNote resource)
        {
            if (context.User.Identity?.Name == resource.Owner)
            {
                context.Succeed(requirement);
            }

            return Task.CompletedTask;
        }
    }

    private static async Task<WebApplication> StartAsync(bool denyAnonymousByDefault = false, string resourceName = "items")
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Authentication:Jwt:SigningKey"] = TestTokens.Key,
            ["Authentication:Jwt:Issuer"] = TestTokens.Issuer,
            ["Authentication:Jwt:Audience"] = TestTokens.Audience,
        });
        builder.Services.AddLaraSharpAuthentication(builder.Configuration);
        builder.Services.AddScoped<ItemController>();
        builder.Services.AddSingleton<IAuthorizationHandler, OwnerHandler>();
        builder.Services.AddAuthorization(options =>
        {
            options.AddResourcePolicies("items", policy => policy.RequireClaim("scope", "items"));
            options.AddPolicy("items.destroy", policy => policy.RequireClaim("scope", "admin"));
            options.AddPolicy("owner", policy => policy.AddRequirements(new OwnerRequirement()));
            if (denyAnonymousByDefault)
            {
                options.RequireAuthenticatedUserByDefault();
            }
        });

        var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();

        app.MapResource<ItemController, Item>("/items", resourceName).AuthorizeResource("items");
        app.MapGet("/plain", () => "plain");
        app.MapGet("/open", () => "open").AllowAnonymous();
        app.MapPost("/notes", (OwnedNote note) => Results.Ok()).WithFormRequests();

        await app.StartAsync();
        return app;
    }

    private static HttpClient ClientFor(WebApplication app, string? scope)
    {
        var client = app.GetTestClient();
        if (scope is not null)
        {
            var token = TestTokens.Create(claims: new Dictionary<string, object> { ["scope"] = scope });
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return client;
    }

    private static Task<HttpResponseMessage> CallAsync(HttpClient client, string action) => action switch
    {
        "index" => client.GetAsync("/items"),
        "show" => client.GetAsync("/items/1"),
        "store" => client.PostAsJsonAsync("/items", new { name = "x" }),
        "update" => client.PutAsJsonAsync("/items/1", new { name = "x" }),
        "destroy" => client.DeleteAsync("/items/1"),
        _ => throw new ArgumentOutOfRangeException(nameof(action)),
    };

    public static TheoryData<string> AllActions() => new(ResourceAuthorization.Actions);

    [Theory]
    [MemberData(nameof(AllActions))]
    public async Task Anonymous_callers_get_401_problem_details(string action)
    {
        await using var app = await StartAsync();
        using var client = ClientFor(app, scope: null);

        using var response = await CallAsync(client, action);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        await AssertProblemAsync(response, 401);
    }

    [Theory]
    [MemberData(nameof(AllActions))]
    public async Task Authenticated_callers_without_the_policy_get_403_problem_details(string action)
    {
        await using var app = await StartAsync();
        using var client = ClientFor(app, scope: "other");

        using var response = await CallAsync(client, action);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        await AssertProblemAsync(response, 403);
    }

    [Theory]
    [InlineData("index")]
    [InlineData("show")]
    [InlineData("store")]
    [InlineData("update")]
    public async Task Callers_with_the_policy_are_allowed(string action)
    {
        await using var app = await StartAsync();
        using var client = ClientFor(app, scope: "items");

        using var response = await CallAsync(client, action);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task One_action_can_be_granted_separately()
    {
        await using var app = await StartAsync();

        using (var client = ClientFor(app, scope: "items"))
        {
            using var response = await CallAsync(client, "destroy");
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        using (var client = ClientFor(app, scope: "admin"))
        {
            using var response = await CallAsync(client, "destroy");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }
    }

    [Fact]
    public async Task A_resource_name_that_does_not_match_the_routes_fails_instead_of_leaving_them_open()
    {
        await Assert.ThrowsAnyAsync<InvalidOperationException>(async () =>
        {
            await using var app = await StartAsync(resourceName: "things");
            using var client = ClientFor(app, scope: null);
            await client.GetAsync("/items");
        });
    }

    [Fact]
    public async Task Routes_without_metadata_are_open_unless_anonymous_access_is_denied_by_default()
    {
        await using (var app = await StartAsync())
        {
            using var client = ClientFor(app, scope: null);
            Assert.Equal("plain", await client.GetStringAsync("/plain"));
        }

        await using (var app = await StartAsync(denyAnonymousByDefault: true))
        {
            using var client = ClientFor(app, scope: null);

            using var denied = await client.GetAsync("/plain");
            Assert.Equal(HttpStatusCode.Unauthorized, denied.StatusCode);
            await AssertProblemAsync(denied, 401);

            Assert.Equal("open", await client.GetStringAsync("/open"));

            using var signedIn = ClientFor(app, scope: "other");
            Assert.Equal("plain", await signedIn.GetStringAsync("/plain"));
        }
    }

    [Fact]
    public async Task FormRequest_helper_supports_resource_based_checks()
    {
        await using var app = await StartAsync();

        using var anonymous = ClientFor(app, scope: null);
        using var unauthenticated = await anonymous.PostAsJsonAsync("/notes", new { owner = "alice" });
        Assert.Equal(HttpStatusCode.Unauthorized, unauthenticated.StatusCode);
        await AssertProblemAsync(unauthenticated, 401);

        using var alice = ClientFor(app, scope: "other");
        using var own = await alice.PostAsJsonAsync("/notes", new { owner = "alice" });
        Assert.Equal(HttpStatusCode.OK, own.StatusCode);

        using var foreign = await alice.PostAsJsonAsync("/notes", new { owner = "bob" });
        Assert.Equal(HttpStatusCode.Forbidden, foreign.StatusCode);
        await AssertProblemAsync(foreign, 403);
    }

    [Fact]
    public void Policy_names_follow_resource_and_action()
    {
        Assert.Equal("posts.update", ResourceAuthorization.PolicyName("posts", "update"));
        Assert.Equal(["index", "show", "store", "update", "destroy"], ResourceAuthorization.Actions);
    }

    private static async Task AssertProblemAsync(HttpResponseMessage response, int status)
    {
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(status, json.RootElement.GetProperty("status").GetInt32());
        if (status == 401)
        {
            Assert.Contains("Bearer", response.Headers.WwwAuthenticate.ToString(), StringComparison.Ordinal);
        }
    }
}
