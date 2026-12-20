using Microsoft.EntityFrameworkCore;
using LaraSharp.Data;
using LaraSharp.Hosting;
using LaraSharp.Http;
using LaraSharp.Routing;
using LaraSharp.Web.Controllers;
using LaraSharp.Web.Data;
using LaraSharp.Web.Requests;

var builder = LaraSharpApplication.CreateBuilder(args);
builder.Services.AddLaraSharpHttp();
builder.Services.AddLaraSharpData<AppDbContext>((options, connectionString) => options.UseSqlite(connectionString));
builder.Services.AddScoped<PostController>();

var app = builder.Build();
app.UseLaraSharpHttp();

// For trying out the sample only. Use migrations for data you want to keep.
if (app.Configuration.GetValue<bool>("Database:EnsureCreated"))
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreatedAsync();
}

app.MapGet("/", () => Results.Text("Hello from LaraSharp!"));
app.MapResource<PostController, PostRequest>("/posts");

await app.RunAsync();

public partial class Program
{
}
