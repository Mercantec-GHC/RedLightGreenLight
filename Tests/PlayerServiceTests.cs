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
        private PlayerService _service = null!;

        // Every test gets its own empty in-memory database instead of PostgreSQL
        [SetUp]
        public void SetUp()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            _repository = new PlayerRepository(new PooledDbContextFactory<AppDbContext>(options));

            _service = new PlayerService(_repository);
        }

        [Test]
        public async Task PreparePlayer_NewArduino_IsSavedInTheDatabase()
        {
            // Act
            var player = await _service.PreparePlayerAsync("device-1", new List<string>(), false);

            // Assert
            var saved = await _repository.GetPlayerByIdAsync("device-1");
            Assert.That(saved, Is.Not.Null);
            Assert.That(saved!.Name, Is.EqualTo(player.Name));
        }

        [Test]
        public async Task PreparePlayer_ArduinoHasPlayedBefore_KeepsItsOldName()
        {
            // Arrange
            await _repository.InsertPlayerAsync(new Player("device-1", "Sneaky Potato"));

            // Act
            var player = await _service.PreparePlayerAsync("device-1", new List<string>(), false);

            // Assert
            Assert.That(player.Name, Is.EqualTo("Sneaky Potato"));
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
            Assert.That(player.Id, Is.EqualTo("device-1"));
            Assert.That(player.Rssi, Is.EqualTo(GameManager.FarRssi));
        }

        [Test]
        public async Task UpdatePlayer_NewName_IsSavedInTheDatabase()
        {
            // Arrange
            await _repository.InsertPlayerAsync(new Player("device-1", "Sneaky Potato"));

            // Act
            await _service.UpdatePlayerAsync(new Player("device-1", "Speedy Snail"));

            // Assert
            var saved = await _repository.GetPlayerByIdAsync("device-1");
            Assert.That(saved!.Name, Is.EqualTo("Speedy Snail"));
        }

        [Test]
        public async Task UpdatePlayer_ArduinoJoinsAgain_GetsTheNewName()
        {
            // Arrange
            await _service.PreparePlayerAsync("device-1", new List<string>(), false);
            await _service.UpdatePlayerAsync(new Player("device-1", "Speedy Snail"));

            // Act
            var player = await _service.PreparePlayerAsync("device-1", new List<string>(), false);

            // Assert
            Assert.That(player.Name, Is.EqualTo("Speedy Snail"));
        }
    }
}
