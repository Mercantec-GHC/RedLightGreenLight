using Domain;
using RedLightGreenLight.Services.Repositories;

namespace RedLightGreenLight.Services
{
    public class RoundResultService
    {
        private readonly RoundResultRepository _roundResultRepository;

        public RoundResultService(RoundResultRepository roundResultRepository)
        {
            _roundResultRepository = roundResultRepository;
        }

        public async Task<List<RoundResult>> GetRoundResultsAsync()
        {
            return await _roundResultRepository.GetRoundResultsAsync();
        }

        public async Task<List<RoundResult>> GetRoundResultsByRoundNumberAsync(int roundNumber)
        {
            return await _roundResultRepository.GetRoundResultsByRoundNumberAsync(roundNumber);
        }

        public virtual async Task<int> GetLatestRoundNumberAsync()
        {
            return await _roundResultRepository.GetLatestRoundNumberAsync();
        }

        public virtual async Task BulkInsertRoundResultAsync(List<PlayerDto> players, int roundNumber, DateTimeOffset startedAtUtc, DateTimeOffset endedAtUtc)
        {
            var roundResults = players.Select(player =>
            {
                var playerEliminatedAt = player.EliminatedAtUtc ?? endedAtUtc;

                return new RoundResult
                {
                    RoundNumber = roundNumber,
                    PlayerId = player.Id,
                    TimeAlive = (int)(playerEliminatedAt - startedAtUtc).TotalSeconds,
                };
            }).ToList();

            await _roundResultRepository.BulkInsertRoundResultAsync(roundResults);
        }
    }
}