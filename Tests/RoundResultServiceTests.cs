using Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using RedLightGreenLight;
using RedLightGreenLight.Services;
using RedLightGreenLight.Services.Repositories;

namespace Tests
{
    public class RoundResultServiceTests
    {
        private RoundResultService _service = null!;

        private readonly DateTimeOffset _startedAt = new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);

        [SetUp]
        public void SetUp()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            var repository = new RoundResultRepository(new PooledDbContextFactory<AppDbContext>(options));

            _service = new RoundResultService(repository);
        }

        [Test]
        public async Task BulkInsertRoundResult_SavesOneResultPerPlayer()
        {
            // Arrange
            var players = new List<PlayerDto>
            {
                new PlayerDto("device-1", "Sneaky Potato", PlayerState.Won),
                new PlayerDto("device-2", "Wobbly Penguin", PlayerState.Lost)
            };

            // Act
            await _service.BulkInsertRoundResultAsync(players, 1, _startedAt, _startedAt.AddSeconds(30));

            // Assert
            var results = await _service.GetRoundResultsAsync();
            Assert.That(results.Count, Is.EqualTo(2));
            Assert.That(results.Select(r => r.PlayerId), Is.EquivalentTo(new[] { "device-1", "device-2" }));
        }

        [Test]
        public async Task BulkInsertRoundResult_SavesTheRoundNumber()
        {
            // Arrange
            var players = new List<PlayerDto> { new PlayerDto("device-1", "Sneaky Potato", PlayerState.Won) };

            // Act
            await _service.BulkInsertRoundResultAsync(players, 7, _startedAt, _startedAt.AddSeconds(30));

            // Assert
            var results = await _service.GetRoundResultsByRoundNumberAsync(7);
            Assert.That(results.Count, Is.EqualTo(1));
        }

        [Test]
        public async Task BulkInsertRoundResult_PlayerNotEliminated_TimeAliveIsTheWholeRound()
        {
            // Arrange
            var players = new List<PlayerDto> { new PlayerDto("device-1", "Sneaky Potato", PlayerState.Won) };

            // Act
            await _service.BulkInsertRoundResultAsync(players, 1, _startedAt, _startedAt.AddSeconds(30));

            // Assert
            var results = await _service.GetRoundResultsAsync();
            Assert.That(results[0].TimeAlive, Is.EqualTo(30));
        }

        [Test]
        public async Task BulkInsertRoundResult_EliminatedPlayer_TimeAliveIsUntilEliminated()
        {
            // Arrange
            var player = new PlayerDto("device-1", "Sneaky Potato", PlayerState.Lost)
            {
                EliminatedAtUtc = _startedAt.AddSeconds(12)
            };

            // Act
            await _service.BulkInsertRoundResultAsync(new List<PlayerDto> { player }, 1, _startedAt, _startedAt.AddSeconds(30));

            // Assert
            var results = await _service.GetRoundResultsAsync();
            Assert.That(results[0].TimeAlive, Is.EqualTo(12));
        }

        [Test]
        public async Task GetLatestRoundNumber_AfterTwoRounds_ReturnsTwo()
        {
            // Arrange
            var players = new List<PlayerDto> { new PlayerDto("device-1", "Sneaky Potato", PlayerState.Won) };
            await _service.BulkInsertRoundResultAsync(players, 1, _startedAt, _startedAt.AddSeconds(30));
            await _service.BulkInsertRoundResultAsync(players, 2, _startedAt, _startedAt.AddSeconds(30));

            // Act
            int latest = await _service.GetLatestRoundNumberAsync();

            // Assert
            Assert.That(latest, Is.EqualTo(2));
        }
    }
}
