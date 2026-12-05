using ProjectName.Hosting;
using ProjectName.Http;
using ProjectName.Routing;
using ProjectName.Web.Controllers;
using ProjectName.Web.Models;
using ProjectName.Web.Requests;

var builder = ProjectNameApplication.CreateBuilder(args);
builder.Services.AddProjectNameHttp();
builder.Services.AddSingleton<PostStore>();
builder.Services.AddScoped<PostController>();

var app = builder.Build();
app.UseProjectNameHttp();

app.MapGet("/", () => Results.Text("Hello from ProjectName!"));
app.MapResource<PostController, PostRequest>("/posts");

app.Run();

public partial class Program
{
}
