using Microsoft.EntityFrameworkCore;
using ProjectName.Data;

namespace ProjectName.Web.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : ConventionDbContext(options);
