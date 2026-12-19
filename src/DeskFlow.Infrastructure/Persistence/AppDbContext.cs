using Microsoft.EntityFrameworkCore;

namespace DeskFlow.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options);
