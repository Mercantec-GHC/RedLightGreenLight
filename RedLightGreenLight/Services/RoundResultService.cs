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
                    IsWinner = player.State == PlayerState.Won
                };
            }).ToList();

            await _roundResultRepository.BulkInsertRoundResultAsync(roundResults);
        }

        public virtual async Task<List<PlayerStats>> GetPlayerStatsAsync()
        {
            var roundResults = await _roundResultRepository.GetRoundResultsAsync();

            var rounds = roundResults.GroupBy(r => r.RoundNumber).ToList();

            return roundResults
                .GroupBy(r => r.PlayerId)
                .Select(results =>
                {
                    var opponents = rounds
                        .Where(round => round.Any(r => r.PlayerId == results.Key))
                        .SelectMany(round => round.Where(r => r.PlayerId != results.Key))
                        .ToList();

                    // Opponents who did better: they won, or survived longer in the same round
                    var beatenBy = opponents.Where(opponent =>
                    {
                        var result = results.First(r => r.RoundNumber == opponent.RoundNumber);

                        return opponent.IsWinner || (!result.IsWinner && opponent.TimeAlive > result.TimeAlive);
                    });

                    return new PlayerStats
                    {
                        PlayerId = results.Key,
                        Name = results.First().Player?.Name ?? results.Key.ToString(),
                        GamesPlayed = results.Count(),
                        Wins = results.Count(r => r.IsWinner),
                        LongestTimeAlive = results.Max(r => r.TimeAlive),
                        AverageTimeAlive = (int)results.Average(r => r.TimeAlive),
                        MostMet = GetMostCommonName(opponents),
                        Rival = GetMostCommonName(beatenBy)
                    };
                })
                .OrderByDescending(stats => stats.Wins)
                .ThenByDescending(stats => stats.LongestTimeAlive)
                .ToList();
        }

        private static string? GetMostCommonName(IEnumerable<RoundResult> results)
        {
            return results
                .GroupBy(r => r.PlayerId)
                .OrderByDescending(group => group.Count())
                .Select(group => group.First().Player?.Name ?? group.Key.ToString())
                .FirstOrDefault();
        }
    }
}