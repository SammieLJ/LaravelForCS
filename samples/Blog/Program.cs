using Microsoft.EntityFrameworkCore;
using LaraSharp.Data;
using LaraSharp.Hosting;
using LaraSharp.Http;
using LaraSharp.Routing;
using Blog.Controllers;
using Blog.Data;
using Blog.Requests;

var builder = LaraSharpApplication.CreateBuilder(args);
builder.Services.AddLaraSharpHttp();
builder.Services.AddLaraSharpData<AppDbContext>((options, connectionString) => options.UseSqlite(connectionString));
builder.Services.AddScoped<PostController>();
builder.Services.AddScoped<CategoryController>();

var app = builder.Build();
app.UseLaraSharpHttp();

// For trying things out only. Use migrations for data you want to keep: see docs/data.md in the framework.
if (app.Configuration.GetValue<bool>("Database:EnsureCreated"))
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreatedAsync();
}

app.MapGet("/", () => Results.Text("Hello from Blog!"));
app.MapResource<PostController, PostRequest>("/posts");
app.MapResource<CategoryController, CategoryRequest>("/categories");

await app.RunAsync();

public partial class Program
{
}
