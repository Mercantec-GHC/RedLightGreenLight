using Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using RedLightGreenLight;
using RedLightGreenLight.Services;
using RedLightGreenLight.Services.Repositories;

namespace Tests
{
    public class PlayerServiceTests
    {
        private PlayerRepository _repository = null!;
        private RoundResultRepository _roundResultRepository = null!;
        private PlayerService _service = null!;

        // Every test gets its own empty in-memory database instead of PostgreSQL
        [SetUp]
        public void SetUp()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            var contextFactory = new PooledDbContextFactory<AppDbContext>(options);

            _repository = new PlayerRepository(contextFactory);
            _roundResultRepository = new RoundResultRepository(contextFactory);

            _service = new PlayerService(_repository);
        }

        private async Task PlayARoundAsync(Player player)
        {
            await _roundResultRepository.BulkInsertRoundResultAsync(new List<RoundResult>
            {
                new RoundResult { RoundNumber = 1, PlayerId = player.Id, TimeAlive = 10 }
            });
        }

        [Test]
        public async Task PreparePlayer_NewArduino_IsSavedInTheDatabase()
        {
            // Act
            var player = await _service.PreparePlayerAsync("device-1", new List<string>(), false);

            // Assert
            var saved = await _repository.GetPlayerByDeviceIdAsync("device-1");
            Assert.That(saved, Is.Not.Null);
            Assert.That(saved!.Name, Is.EqualTo(player.Name));
            Assert.That(saved.Id, Is.EqualTo(player.Id));
        }

        [Test]
        public async Task PreparePlayer_NewArduino_DoesNotGetANameThatIsSaved()
        {
            // Arrange
            await _repository.InsertPlayerAsync(new Player("Sneaky Potato", "device-2", null));

            // Act
            var player = await _service.PreparePlayerAsync("device-1", new List<string>(), false);

            // Assert
            Assert.That(player.Name, Is.Not.EqualTo("Sneaky Potato"));
        }

        [Test]
        public async Task PreparePlayer_PlayerIsUsed_LastPlayedIsUpdated()
        {
            // Arrange
            var lastWeek = DateTimeOffset.UtcNow.AddDays(-7);
            var sneakyPotato = new Player("Sneaky Potato", "device-1", lastWeek);
            await _repository.InsertPlayerAsync(sneakyPotato);

            // Act
            await _service.PreparePlayerAsync("device-1", new List<string>(), false);

            // Assert
            var saved = await _repository.GetPlayerByIdAsync(sneakyPotato.Id);
            Assert.That(saved!.LastPlayedAt, Is.GreaterThan(lastWeek));
        }

        [Test]
        public async Task PreparePlayer_ArduinoHasPlayedBefore_KeepsItsOldName()
        {
            // Arrange
            var sneakyPotato = new Player("Sneaky Potato", "device-1", null);
            await _repository.InsertPlayerAsync(sneakyPotato);

            // Act
            var player = await _service.PreparePlayerAsync("device-1", new List<string>(), false);

            // Assert
            Assert.That(player.Name, Is.EqualTo("Sneaky Potato"));
            Assert.That(player.Id, Is.EqualTo(sneakyPotato.Id));
        }

        [Test]
        public async Task PreparePlayer_SameArduinoTwice_GetsTheSameName()
        {
            // Act
            var first = await _service.PreparePlayerAsync("device-1", new List<string>(), false);
            var second = await _service.PreparePlayerAsync("device-1", new List<string>(), false);

            // Assert
            Assert.That(second.Name, Is.EqualTo(first.Name));
        }

        [Test]
        public async Task PreparePlayer_NewArduino_DoesNotGetANameThatIsInUse()
        {
            // Arrange
            var namesInUse = new List<string> { "Sneaky Potato", "Wobbly Penguin" };

            // Act
            var player = await _service.PreparePlayerAsync("device-1", namesInUse, false);

            // Assert
            Assert.That(namesInUse, Does.Not.Contain(player.Name));
        }

        [Test]
        public async Task PreparePlayer_GameNotStarted_PlayerIsWaiting()
        {
            // Act
            var player = await _service.PreparePlayerAsync("device-1", new List<string>(), false);

            // Assert
            Assert.That(player.State, Is.EqualTo(PlayerState.Waiting));
        }

        [Test]
        public async Task PreparePlayer_GameStarted_PlayerIsSpectating()
        {
            // Act
            var player = await _service.PreparePlayerAsync("device-1", new List<string>(), true);

            // Assert
            Assert.That(player.State, Is.EqualTo(PlayerState.Spectating));
        }

        [Test]
        public async Task PreparePlayer_PlayerStartsFarAwayFromTheGoal()
        {
            // Act
            var player = await _service.PreparePlayerAsync("device-1", new List<string>(), false);

            // Assert
            Assert.That(player.DeviceId, Is.EqualTo("device-1"));
            Assert.That(player.Rssi, Is.EqualTo(GameManager.FarRssi));
        }

        [Test]
        public async Task UpdatePlayer_NewName_IsSavedInTheDatabase()
        {
            // Arrange
            var player = new Player("Sneaky Potato");
            await _repository.InsertPlayerAsync(player);

            // Act
            await _service.UpdatePlayerAsync(new Player(player.Id, "Speedy Snail"));

            // Assert
            var saved = await _repository.GetPlayerByIdAsync(player.Id);
            Assert.That(saved!.Name, Is.EqualTo("Speedy Snail"));
        }

        [Test]
        public async Task UpdatePlayer_ArduinoJoinsAgain_GetsTheNewName()
        {
            // Arrange
            var first = await _service.PreparePlayerAsync("device-1", new List<string>(), false);
            var saved = await _repository.GetPlayerByIdAsync(first.Id);
            saved!.Name = "Speedy Snail";
            await _service.UpdatePlayerAsync(saved);

            // Act
            var player = await _service.PreparePlayerAsync("device-1", new List<string>(), false);

            // Assert
            Assert.That(player.Name, Is.EqualTo("Speedy Snail"));
        }

        [Test]
        public async Task GetPlayers_LastPlayedPlayerIsFirst()
        {
            // Arrange
            await _repository.InsertPlayerAsync(new Player("Sneaky Potato", null, DateTimeOffset.UtcNow.AddDays(-2)));
            await _repository.InsertPlayerAsync(new Player("Wobbly Penguin", null, DateTimeOffset.UtcNow));

            // Act
            var players = await _service.GetPlayersAsync();

            // Assert
            Assert.That(players.Select(p => p.Name), Is.EqualTo(new[] { "Wobbly Penguin", "Sneaky Potato" }));
        }

        [Test]
        public async Task GetPlayers_NewPlayerThatHasNeverPlayedIsFirst()
        {
            // Arrange
            await _repository.InsertPlayerAsync(new Player("Sneaky Potato", null, DateTimeOffset.UtcNow));
            await _repository.InsertPlayerAsync(new Player("Wobbly Penguin"));

            // Act
            var players = await _service.GetPlayersAsync();

            // Assert
            Assert.That(players.Select(p => p.Name), Is.EqualTo(new[] { "Wobbly Penguin", "Sneaky Potato" }));
        }

        [Test]
        public async Task CreatePlayer_IsSavedWithoutADevice()
        {
            // Act
            var player = await _service.CreatePlayerAsync("  Speedy Snail  ");

            // Assert
            var saved = await _repository.GetPlayerByIdAsync(player!.Id);
            Assert.That(saved!.Name, Is.EqualTo("Speedy Snail"));
            Assert.That(saved.DeviceId, Is.Null);
            Assert.That(saved.LastPlayedAt, Is.Null);
        }

        [Test]
        public async Task CreatePlayer_NameIsInUse_ReturnsNull()
        {
            // Arrange
            await _repository.InsertPlayerAsync(new Player("Sneaky Potato"));

            // Act
            var player = await _service.CreatePlayerAsync("sneaky potato");

            // Assert
            Assert.That(player, Is.Null);
            Assert.That(await _service.GetPlayersAsync(), Has.Count.EqualTo(1));
        }

        [Test]
        public async Task CreatePlayer_EmptyName_ReturnsNull()
        {
            // Act
            var player = await _service.CreatePlayerAsync("   ");

            // Assert
            Assert.That(player, Is.Null);
        }

        [Test]
        public async Task PreparePlayer_NewArduino_ReusesAnUnplayedPlayerWithoutADevice()
        {
            // Arrange
            var sneakyPotato = new Player("Sneaky Potato");
            await _repository.InsertPlayerAsync(sneakyPotato);

            // Act
            var player = await _service.PreparePlayerAsync("device-1", new List<string>(), false);

            // Assert
            Assert.That(player.Id, Is.EqualTo(sneakyPotato.Id));
            Assert.That(await _service.GetPlayersAsync(), Has.Count.EqualTo(1));
            Assert.That((await _repository.GetPlayerByIdAsync(sneakyPotato.Id))!.DeviceId, Is.EqualTo("device-1"));
        }

        [Test]
        public async Task PreparePlayer_NewArduino_DoesNotReuseAPlayerThatHasPlayed()
        {
            // Arrange
            var sneakyPotato = new Player("Sneaky Potato");
            await _repository.InsertPlayerAsync(sneakyPotato);
            await PlayARoundAsync(sneakyPotato);

            // Act
            var player = await _service.PreparePlayerAsync("device-1", new List<string>(), false);

            // Assert
            Assert.That(player.Id, Is.Not.EqualTo(sneakyPotato.Id));
        }

        [Test]
        public async Task PreparePlayer_NewArduino_DoesNotReuseAPlayerThatIsInTheGame()
        {
            // Arrange
            var sneakyPotato = new Player("Sneaky Potato");
            await _repository.InsertPlayerAsync(sneakyPotato);

            // Act
            var player = await _service.PreparePlayerAsync("device-1", new List<string> { "Sneaky Potato" }, false);

            // Assert
            Assert.That(player.Id, Is.Not.EqualTo(sneakyPotato.Id));
        }

        [Test]
        public async Task SwapPlayer_DeviceGetsTheNewPlayerNextTime()
        {
            // Arrange
            var sneakyPotato = new Player("Sneaky Potato", "device-1", null);
            var wobblyPenguin = new Player("Wobbly Penguin");
            await _repository.InsertPlayerAsync(sneakyPotato);
            await _repository.InsertPlayerAsync(wobblyPenguin);
            await PlayARoundAsync(sneakyPotato);

            // Act
            await _service.SwapPlayerAsync("device-1", wobblyPenguin.Id);

            // Assert
            var player = await _service.PreparePlayerAsync("device-1", new List<string>(), false);
            Assert.That(player.Id, Is.EqualTo(wobblyPenguin.Id));
            Assert.That((await _repository.GetPlayerByIdAsync(sneakyPotato.Id))!.DeviceId, Is.Null);
        }

        [Test]
        public async Task SwapPlayer_OldPlayerHasNotPlayed_IsDeleted()
        {
            // Arrange
            var sneakyPotato = new Player("Sneaky Potato", "device-1", null);
            var wobblyPenguin = new Player("Wobbly Penguin");
            await _repository.InsertPlayerAsync(sneakyPotato);
            await _repository.InsertPlayerAsync(wobblyPenguin);

            // Act
            await _service.SwapPlayerAsync("device-1", wobblyPenguin.Id);

            // Assert
            Assert.That(await _repository.GetPlayerByIdAsync(sneakyPotato.Id), Is.Null);
        }

        [Test]
        public async Task SwapPlayer_NewPlayer_LastPlayedIsSet()
        {
            // Arrange
            var wobblyPenguin = new Player("Wobbly Penguin");
            await _repository.InsertPlayerAsync(wobblyPenguin);

            // Act
            var player = await _service.SwapPlayerAsync("device-1", wobblyPenguin.Id);

            // Assert
            Assert.That(player!.LastPlayedAt, Is.Not.Null);
        }

        [Test]
        public async Task SwapPlayer_UnknownPlayer_ReturnsNull()
        {
            // Act
            var player = await _service.SwapPlayerAsync("device-1", 99);

            // Assert
            Assert.That(player, Is.Null);
        }
    }
}
