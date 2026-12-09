using Domain;
using Microsoft.EntityFrameworkCore;

namespace RedLightGreenLight.Services.Repositories
{
    public class PlayerRepository : BaseRepository
    {
        public PlayerRepository(IDbContextFactory<AppDbContext> contextFactory) : base(contextFactory)
        {
        }

        public Task<Player?> GetPlayerByIdAsync(int id)
        {
            return UseContextAsync(context => context.Players.FirstOrDefaultAsync(player => player.Id == id));
        }

        public Task<Player?> GetPlayerByDeviceIdAsync(string deviceId)
        {
            return UseContextAsync(context => context.Players.FirstOrDefaultAsync(player => player.DeviceId == deviceId));
        }

        public Task<List<Player>> GetPlayersAsync()
        {
            return UseContextAsync(context => context.Players
                .OrderBy(player => player.LastPlayedAt != null)
                .ThenByDescending(player => player.LastPlayedAt)
                .ToListAsync());
        }

        public Task<List<Player>> GetUnplayedPlayersWithoutDeviceAsync()
        {
            return UseContextAsync(context => context.Players
                .Where(player => player.DeviceId == null && !context.RoundResults.Any(result => result.PlayerId == player.Id))
                .ToListAsync());
        }

        public Task<bool> HasPlayedAsync(int id)
        {
            return UseContextAsync(context => context.RoundResults.AnyAsync(result => result.PlayerId == id));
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

        public Task DeletePlayerAsync(Player player)
        {
            return UseContextAsync(async context =>
            {
                context.Players.Remove(player);

                await context.SaveChangesAsync();
            });
        }
    }
}
