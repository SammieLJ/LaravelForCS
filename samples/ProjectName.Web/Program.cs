using ProjectName.Hosting;

var app = ProjectNameApplication.Create(args);

app.MapGet("/", () => Results.Text("Hello from ProjectName!"));

app.Run();

public partial class Program
{
}
