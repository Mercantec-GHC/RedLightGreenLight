using Microsoft.EntityFrameworkCore;
using Domain;

namespace RedLightGreenLight.Services.Repositories
{
    public class RoundResultRepository
    {
        private readonly IDbContextFactory<AppDbContext> _contextFactory;

        public RoundResultRepository(IDbContextFactory<AppDbContext> contextFactory)
        {
            _contextFactory = contextFactory;
        }

        public async Task<List<RoundResult>> GetRoundResultsAsync()
        {
            await using var context = await _contextFactory.CreateDbContextAsync();

            return await context.RoundResults.ToListAsync();
        }

        public async Task<List<RoundResult>> GetRoundResultsByRoundNumberAsync(int roundNumber)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();

            return await context.RoundResults
                .Where(r => r.RoundNumber == roundNumber)
                .ToListAsync();
        }

        public async Task<int> GetLatestRoundNumberAsync()
        {
            await using var context = await _contextFactory.CreateDbContextAsync();

            return await context.RoundResults
                .OrderByDescending(r => r.RoundNumber)
                .Select(r => r.RoundNumber)
                .FirstOrDefaultAsync();
        }

        public async Task BulkInsertRoundResultAsync(List<RoundResult> roundResults)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();

            context.RoundResults.AddRange(roundResults);

            await context.SaveChangesAsync();
        }

        public async Task UpdateRoundResultAsync(RoundResult roundResult)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();

            context.RoundResults.Update(roundResult);
         
            await context.SaveChangesAsync();
        }

        public async Task DeleteRoundResultByIdAsync(int id)
        {
            await using var context = await _contextFactory.CreateDbContextAsync();

            var roundStat = await context.RoundResults.FindAsync(id);

            if (roundStat is null)
            {
                return;
            }

            context.RoundResults.Remove(roundStat);

            await context.SaveChangesAsync();
        }
    }
}
