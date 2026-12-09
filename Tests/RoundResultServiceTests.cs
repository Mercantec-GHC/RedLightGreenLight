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
        private PlayerRepository _playerRepository = null!;

        private readonly DateTimeOffset _startedAt = new DateTimeOffset(2026, 12, 8, 10, 0, 0, TimeSpan.Zero);

        [SetUp]
        public async Task SetUp()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            var factory = new PooledDbContextFactory<AppDbContext>(options);

            _service = new RoundResultService(new RoundResultRepository(factory));

            _playerRepository = new PlayerRepository(factory);
            await _playerRepository.InsertPlayerAsync(new Player("device-1", "Player device-1"));
            await _playerRepository.InsertPlayerAsync(new Player("device-2", "Player device-2"));
        }

        // Saves a round where every player is named "Player <id>". Null eliminated means they survived the whole 30 seconds.
        private async Task SaveRoundAsync(int roundNumber, params (string Id, PlayerState State, int? EliminatedAfter)[] players)
        {
            var playerDtos = new List<PlayerDto>();

            foreach (var player in players)
            {
                if (await _playerRepository.GetPlayerByIdAsync(player.Id) is null)
                {
                    await _playerRepository.InsertPlayerAsync(new Player(player.Id, $"Player {player.Id}"));
                }

                playerDtos.Add(new PlayerDto(player.Id, $"Player {player.Id}", player.State)
                {
                    EliminatedAtUtc = player.EliminatedAfter is int seconds ? _startedAt.AddSeconds(seconds) : null
                });
            }

            await _service.BulkInsertRoundResultAsync(playerDtos, roundNumber, _startedAt, _startedAt.AddSeconds(30));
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
        public async Task BulkInsertRoundResult_PlayerWon_IsWinner()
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
            Assert.That(results.First(r => r.PlayerId == "device-1").IsWinner, Is.True);
            Assert.That(results.First(r => r.PlayerId == "device-2").IsWinner, Is.False);
        }

        [Test]
        public async Task GetPlayerStats_MostWinsFirst()
        {
            // Arrange
            await SaveRoundAsync(1, ("device-1", PlayerState.Won, null), ("device-2", PlayerState.Lost, 5));
            await SaveRoundAsync(2, ("device-1", PlayerState.Lost, 5), ("device-2", PlayerState.Won, null));
            await SaveRoundAsync(3, ("device-1", PlayerState.Lost, 5), ("device-2", PlayerState.Won, null));

            // Act
            var stats = await _service.GetPlayerStatsAsync();

            // Assert
            Assert.That(stats[0].Name, Is.EqualTo("Player device-2"));
            Assert.That(stats[0].Wins, Is.EqualTo(2));
            Assert.That(stats[0].GamesPlayed, Is.EqualTo(3));
            Assert.That(stats[0].WinRate, Is.EqualTo(66));
        }

        [Test]
        public async Task GetPlayerStats_CalculatesTimeAlive()
        {
            // Arrange
            await SaveRoundAsync(1, ("device-1", PlayerState.Lost, 10));
            await SaveRoundAsync(2, ("device-1", PlayerState.Lost, 20));

            // Act
            var stats = await _service.GetPlayerStatsAsync();

            // Assert
            Assert.That(stats[0].LongestTimeAlive, Is.EqualTo(20));
            Assert.That(stats[0].AverageTimeAlive, Is.EqualTo(15));
        }

        [Test]
        public async Task GetPlayerStats_FindsMostMetAndRival()
        {
            // Arrange
            await SaveRoundAsync(1, ("device-1", PlayerState.Lost, 5), ("device-2", PlayerState.Won, null), ("device-3", PlayerState.Lost, 2));
            await SaveRoundAsync(2, ("device-1", PlayerState.Lost, 5), ("device-3", PlayerState.Lost, 2));
            await SaveRoundAsync(3, ("device-1", PlayerState.Lost, 5), ("device-3", PlayerState.Lost, 2));

            // Act
            var stats = await _service.GetPlayerStatsAsync();

            // Assert
            var player = stats.First(s => s.PlayerId == "device-1");
            Assert.That(player.MostMet, Is.EqualTo("Player device-3"));
            Assert.That(player.Rival, Is.EqualTo("Player device-2"));
        }

        [Test]
        public async Task GetPlayerStats_NeverBeaten_NoRival()
        {
            // Arrange
            await SaveRoundAsync(1, ("device-1", PlayerState.Won, null), ("device-2", PlayerState.Lost, 5));

            // Act
            var stats = await _service.GetPlayerStatsAsync();

            // Assert
            Assert.That(stats.First(s => s.PlayerId == "device-1").Rival, Is.Null);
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
