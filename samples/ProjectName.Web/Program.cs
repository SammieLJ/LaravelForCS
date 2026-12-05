using Microsoft.EntityFrameworkCore;
using ProjectName.Data;
using ProjectName.Hosting;
using ProjectName.Http;
using ProjectName.Routing;
using ProjectName.Web.Controllers;
using ProjectName.Web.Data;
using ProjectName.Web.Requests;

var builder = ProjectNameApplication.CreateBuilder(args);
builder.Services.AddProjectNameHttp();
builder.Services.AddProjectNameData<AppDbContext>((options, connectionString) => options.UseSqlite(connectionString));
builder.Services.AddScoped<PostController>();

var app = builder.Build();
app.UseProjectNameHttp();

// For trying out the sample only. Use migrations for data you want to keep.
if (app.Configuration.GetValue<bool>("Database:EnsureCreated"))
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.EnsureCreatedAsync();
}

app.MapGet("/", () => Results.Text("Hello from ProjectName!"));
app.MapResource<PostController, PostRequest>("/posts");

await app.RunAsync();

public partial class Program
{
}
