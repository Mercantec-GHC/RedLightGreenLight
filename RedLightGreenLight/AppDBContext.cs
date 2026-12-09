using Microsoft.EntityFrameworkCore;
using Domain;

namespace RedLightGreenLight
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<Player> Players => Set<Player>();
        public DbSet<RoundResult> RoundResults => Set<RoundResult>();
    }
}

// dotnet ef migrations add InitialCreate
// dotnet ef database update