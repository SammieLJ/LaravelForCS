using Microsoft.EntityFrameworkCore;
using LaraSharp.Authentication;
using LaraSharp.Cache.Prototypes;
using LaraSharp.Data;
using LaraSharp.Events;
using LaraSharp.Hosting;
using LaraSharp.Http;
using LaraSharp.Routing;
using Blog.Controllers;
using Blog.Data;
using Blog.Events;
using Blog.Requests;

var builder = LaraSharpApplication.CreateBuilder(args);
builder.Services.AddLaraSharpHttp();
builder.Services.AddLaraSharpSecurityDefaults(builder.Configuration);
builder.Services.AddLaraSharpAuthentication(builder.Configuration);
builder.Services.AddAuthorization(options =>
{
    // Every route needs a signed-in user unless it is marked with AllowAnonymous().
    options.RequireAuthenticatedUserByDefault();
    options.AddResourcePolicies("posts", policy => policy.RequireClaim("permission", "posts"));
    options.AddResourcePolicies("categories", policy => policy.RequireClaim("permission", "categories"));
});
builder.Services.AddLaraSharpCache(builder.Configuration);
builder.Services.AddListener<PostChanged, ForgetCachedPosts>();
builder.Services.AddLaraSharpData<AppDbContext>((options, connectionString) => options.UseSqlite(connectionString));
builder.Services.AddScoped<PostController>();
builder.Services.AddScoped<CategoryController>();

var app = builder.Build();
app.UseLaraSharpHttp();
app.UseLaraSharpSecurityDefaults();
app.UseAuthentication();
app.UseAuthorization();

// For trying things out only. Use migrations for data you want to keep: see docs/data.md in the framework.
if (app.Configuration.GetValue<bool>("Database:EnsureCreated"))
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreatedAsync();
}

app.MapGet("/", () => Results.Text("Hello from Blog!")).AllowAnonymous();
app.MapResource<PostController, PostRequest>("/posts").AuthorizeResource("posts");
app.MapResource<CategoryController, CategoryRequest>("/categories").AuthorizeResource("categories");

await app.RunAsync();

public partial class Program
{
}
