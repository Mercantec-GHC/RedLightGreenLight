using Microsoft.EntityFrameworkCore;
using Domain;

namespace RedLightGreenLight.Services.Repositories
{
    public class StatsRepository
    {
        private readonly AppDbContext _context;

        public StatsRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<RoundStat>> GetAllRoundStatsAsync()
        {
            return await _context.RoundStats.ToListAsync();
        }

        public async Task AddRoundStatAsync(RoundStat roundStat)
        {
            _context.RoundStats.Add(roundStat);
            await _context.SaveChangesAsync();
        }

        public async Task<RoundStat?> GetRoundStatByIdAsync(int id)
        {
            return await _context.RoundStats.FindAsync(id);
        }

        public async Task UpdateRoundStatAsync(RoundStat roundStat)
        {
            _context.RoundStats.Update(roundStat);
            await _context.SaveChangesAsync();
        }

        public async Task DeleteRoundStatAsync(int id)
        {
            var roundStat = await _context.RoundStats.FindAsync(id);
            if (roundStat != null)
            {
                _context.RoundStats.Remove(roundStat);
                await _context.SaveChangesAsync();
            }
        }
    }
}
