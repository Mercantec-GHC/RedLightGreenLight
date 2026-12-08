using Microsoft.EntityFrameworkCore;
using Domain;

namespace RedLightGreenLight
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options)
        {
        }

        public DbSet<RoundStat> RoundStats => Set<RoundStat>();
        public DbSet<Player> Players => Set<Player>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Player>()
                .HasIndex(p => p.DeviceId)
                .IsUnique();
        }
    }
}

// dotnet ef migrations add InitialCreate
// dotnet ef database update