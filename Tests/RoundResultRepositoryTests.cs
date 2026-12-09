using Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using RedLightGreenLight;
using RedLightGreenLight.Services.Repositories;

namespace Tests
{
    public class RoundResultRepositoryTests
    {
        private RoundResultRepository _repository = null!;

        // Every test gets its own empty in-memory database instead of PostgreSQL
        [SetUp]
        public async Task SetUp()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            var factory = new PooledDbContextFactory<AppDbContext>(options);

            _repository = new RoundResultRepository(factory);

            var playerRepository = new PlayerRepository(factory);
            await playerRepository.InsertPlayerAsync(new Player("device-1", "Sneaky Potato"));
            await playerRepository.InsertPlayerAsync(new Player("device-2", "Wobbly Penguin"));
        }

        private static RoundResult CreateResult(int roundNumber, string playerId, int timeAlive = 10)
        {
            return new RoundResult
            {
                RoundNumber = roundNumber,
                PlayerId = playerId,
                TimeAlive = timeAlive
            };
        }

        [Test]
        public async Task GetRoundResults_EmptyDatabase_ReturnsEmptyList()
        {
            // Act
            var results = await _repository.GetRoundResultsAsync();

            // Assert
            Assert.That(results, Is.Empty);
        }

        [Test]
        public async Task GetLatestRoundNumber_EmptyDatabase_ReturnsZero()
        {
            // Act
            int latest = await _repository.GetLatestRoundNumberAsync();

            // Assert
            Assert.That(latest, Is.EqualTo(0));
        }

        [Test]
        public async Task BulkInsertRoundResult_SavesAllResults()
        {
            // Arrange
            var results = new List<RoundResult>
            {
                CreateResult(1, "device-1"),
                CreateResult(1, "device-2")
            };

            // Act
            await _repository.BulkInsertRoundResultAsync(results);

            // Assert
            var saved = await _repository.GetRoundResultsAsync();
            Assert.That(saved.Count, Is.EqualTo(2));
        }

        [Test]
        public async Task GetLatestRoundNumber_ReturnsTheHighestRound()
        {
            // Arrange
            await _repository.BulkInsertRoundResultAsync(new List<RoundResult>
            {
                CreateResult(1, "device-1"),
                CreateResult(3, "device-1"),
                CreateResult(2, "device-1")
            });

            // Act
            int latest = await _repository.GetLatestRoundNumberAsync();

            // Assert
            Assert.That(latest, Is.EqualTo(3));
        }

        [Test]
        public async Task GetRoundResultsByRoundNumber_OnlyReturnsThatRound()
        {
            // Arrange
            await _repository.BulkInsertRoundResultAsync(new List<RoundResult>
            {
                CreateResult(1, "device-1"),
                CreateResult(2, "device-1"),
                CreateResult(2, "device-2")
            });

            // Act
            var results = await _repository.GetRoundResultsByRoundNumberAsync(2);

            // Assert
            Assert.That(results.Count, Is.EqualTo(2));
            Assert.That(results.All(r => r.RoundNumber == 2), Is.True);
        }

        [Test]
        public async Task UpdateRoundResult_ChangesTheSavedResult()
        {
            // Arrange
            await _repository.BulkInsertRoundResultAsync(new List<RoundResult> { CreateResult(1, "device-1", timeAlive: 10) });
            var result = (await _repository.GetRoundResultsAsync())[0];
            result.TimeAlive = 42;

            // Act
            await _repository.UpdateRoundResultAsync(result);

            // Assert
            var saved = await _repository.GetRoundResultsAsync();
            Assert.That(saved[0].TimeAlive, Is.EqualTo(42));
        }

        [Test]
        public async Task DeleteRoundResultById_RemovesTheResult()
        {
            // Arrange
            await _repository.BulkInsertRoundResultAsync(new List<RoundResult> { CreateResult(1, "device-1") });
            int id = (await _repository.GetRoundResultsAsync())[0].Id;

            // Act
            await _repository.DeleteRoundResultByIdAsync(id);

            // Assert
            var saved = await _repository.GetRoundResultsAsync();
            Assert.That(saved, Is.Empty);
        }

        [Test]
        public async Task DeleteRoundResultById_UnknownId_DoesNothing()
        {
            // Arrange
            await _repository.BulkInsertRoundResultAsync(new List<RoundResult> { CreateResult(1, "device-1") });

            // Act
            await _repository.DeleteRoundResultByIdAsync(999);

            // Assert
            var saved = await _repository.GetRoundResultsAsync();
            Assert.That(saved.Count, Is.EqualTo(1));
        }

        [Test]
        public async Task GetRoundResults_IncludesThePlayerName()
        {
            // Arrange
            await _repository.BulkInsertRoundResultAsync(new List<RoundResult> { CreateResult(1, "device-1") });

            // Act
            var saved = await _repository.GetRoundResultsAsync();

            // Assert
            Assert.That(saved[0].Player.Name, Is.EqualTo("Sneaky Potato"));
        }
    }
}
