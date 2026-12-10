using Microsoft.EntityFrameworkCore;
using ProjectName.Data;

namespace Blog.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : ConventionDbContext(options);
