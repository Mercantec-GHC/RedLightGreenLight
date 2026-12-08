using Domain;
using Microsoft.EntityFrameworkCore;

namespace RedLightGreenLight.Services.Repositories
{
    public class PlayerRepository : BaseRepository
    {
        public PlayerRepository(IDbContextFactory<AppDbContext> contextFactory) : base(contextFactory)
        {
        }

        public Task<Player?> GetPlayerByIdAsync(string id)
        {
            return UseContextAsync(context => context.Players.FirstOrDefaultAsync(player => player.Id == id));
        }

        public Task InsertPlayerAsync(Player player)
        {
            return UseContextAsync(async context =>
            {
                context.Players.Add(player);

                await context.SaveChangesAsync();
            });
        }

        public Task UpdatePlayerAsync(Player player)
        {
            return UseContextAsync(async context =>
            {
                context.Players.Update(player);

                await context.SaveChangesAsync();
            });
        }
    }
}
