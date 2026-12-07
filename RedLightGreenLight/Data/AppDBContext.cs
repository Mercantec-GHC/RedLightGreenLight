using Microsoft.EntityFrameworkCore;
using Domain;

namespace RedLightGreenLight.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options)
        {
        }

        public DbSet<RoundStat> RoundStats => Set<RoundStat>();
    }
}

// dotnet ef migrations add InitialCreate
// dotnet ef database update