using Microsoft.EntityFrameworkCore;
using LaraSharp.Data;

namespace Blog.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : ConventionDbContext(options);
