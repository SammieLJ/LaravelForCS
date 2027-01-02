using LaraSharp.Queue.Prototypes;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var database = Path.Combine(AppContext.BaseDirectory, "queue.db");
builder.Services.AddDbContext<AppDbContext>(options => options.UseSqlite($"Data Source={database}"));
builder.Services.AddLaraSharpQueue<AppDbContext>(builder.Configuration);

var app = builder.Build();

using var scope = app.Services.CreateScope();
var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
context.Database.EnsureCreated();

// "--seed" stores one failed job and ends.
if (args.Contains("--seed"))
{
    context.Database.ExecuteSqlRaw(
        "INSERT INTO larasharp_jobs (Name, Payload, Attempts, CreatedAt, AvailableAt, FailedAt, ErrorType, ErrorMessage) " +
        "VALUES ('send-mail', '{{}}', 3, 0, 0, 0, 'System.TimeoutException', 'mail server is away')");
    return;
}

app.Run();

internal sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder) => modelBuilder.AddLaraSharpQueue();
}
