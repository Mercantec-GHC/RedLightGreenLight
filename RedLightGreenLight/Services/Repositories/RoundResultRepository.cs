using Microsoft.EntityFrameworkCore;
using Domain;

namespace RedLightGreenLight.Services.Repositories
{
    public class RoundResultRepository : BaseRepository
    {
        public RoundResultRepository(IDbContextFactory<AppDbContext> contextFactory) : base(contextFactory)
        {
        }

        public Task<List<RoundResult>> GetRoundResultsAsync()
        {
            return UseContextAsync(context => context.RoundResults
                .Include(r => r.Player)
                .ToListAsync());
        }

        public Task<List<RoundResult>> GetRoundResultsByRoundNumberAsync(int roundNumber)
        {
            return UseContextAsync(context => context.RoundResults
                .Where(r => r.RoundNumber == roundNumber)
                .ToListAsync());
        }

        public Task<int> GetLatestRoundNumberAsync()
        {
            return UseContextAsync(context => context.RoundResults
                .OrderByDescending(r => r.RoundNumber)
                .Select(r => r.RoundNumber)
                .FirstOrDefaultAsync());
        }

        public Task BulkInsertRoundResultAsync(List<RoundResult> roundResults)
        {
            return UseContextAsync(async context =>
            {
                context.RoundResults.AddRange(roundResults);

                await context.SaveChangesAsync();
            });
        }

        public Task UpdateRoundResultAsync(RoundResult roundResult)
        {
            return UseContextAsync(async context =>
            {
                context.RoundResults.Update(roundResult);

                await context.SaveChangesAsync();
            });
        }

        public Task DeleteRoundResultByIdAsync(int id)
        {
            return UseContextAsync(async context =>
            {
                var roundStat = await context.RoundResults.FindAsync(id);

                if (roundStat is null)
                {
                    return;
                }

                context.RoundResults.Remove(roundStat);

                await context.SaveChangesAsync();
            });
        }
    }
}