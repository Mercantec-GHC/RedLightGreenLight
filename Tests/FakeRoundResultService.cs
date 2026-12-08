using Domain;
using RedLightGreenLight.Services;

namespace Tests
{
    // A RoundResultService that doesn't need a database. It only remembers what was saved.
    public class FakeRoundResultService : RoundResultService
    {
        public List<PlayerDto> SavedPlayers { get; } = new();

        public int SavedRoundNumber { get; private set; }

        // The round number the "database" pretends to have saved last
        public int LatestRoundNumber { get; set; }

        public FakeRoundResultService() : base(null!)
        {
        }

        public override Task<int> GetLatestRoundNumberAsync()
        {
            return Task.FromResult(LatestRoundNumber);
        }

        public override Task BulkInsertRoundResultAsync(List<PlayerDto> players, int roundNumber, DateTimeOffset startedAtUtc, DateTimeOffset endedAtUtc)
        {
            SavedPlayers.AddRange(players);
            SavedRoundNumber = roundNumber;

            return Task.CompletedTask;
        }
    }
}
