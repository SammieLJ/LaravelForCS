using Microsoft.EntityFrameworkCore;
using LaraSharp.Data;

namespace LaraSharp.Web.Data;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : ConventionDbContext(options);
