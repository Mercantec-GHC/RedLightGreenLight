using Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using RedLightGreenLight;
using RedLightGreenLight.Services.Repositories;

namespace Tests
{
    public class PlayerRepositoryTests
    {
        private PlayerRepository _repository = null!;

        // Every test gets its own empty in-memory database instead of PostgreSQL
        [SetUp]
        public void SetUp()
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseInMemoryDatabase(Guid.NewGuid().ToString())
                .Options;

            _repository = new PlayerRepository(new PooledDbContextFactory<AppDbContext>(options));
        }

        [Test]
        public async Task GetPlayerById_UnknownPlayer_ReturnsNull()
        {
            // Act
            var player = await _repository.GetPlayerByIdAsync("device-1");

            // Assert
            Assert.That(player, Is.Null);
        }

        [Test]
        public async Task InsertPlayer_PlayerCanBeFoundAfterwards()
        {
            // Arrange
            var player = new Player("device-1", "Sneaky Potato");

            // Act
            await _repository.InsertPlayerAsync(player);

            // Assert
            var saved = await _repository.GetPlayerByIdAsync("device-1");
            Assert.That(saved, Is.Not.Null);
            Assert.That(saved!.Name, Is.EqualTo("Sneaky Potato"));
        }

        [Test]
        public async Task GetPlayerById_OnlyReturnsThatPlayer()
        {
            // Arrange
            await _repository.InsertPlayerAsync(new Player("device-1", "Sneaky Potato"));
            await _repository.InsertPlayerAsync(new Player("device-2", "Wobbly Penguin"));

            // Act
            var player = await _repository.GetPlayerByIdAsync("device-2");

            // Assert
            Assert.That(player!.Name, Is.EqualTo("Wobbly Penguin"));
        }

        [Test]
        public async Task UpdatePlayer_ChangesTheSavedName()
        {
            // Arrange
            await _repository.InsertPlayerAsync(new Player("device-1", "Sneaky Potato"));
            var player = await _repository.GetPlayerByIdAsync("device-1");
            player!.Name = "Brave Banana";

            // Act
            await _repository.UpdatePlayerAsync(player);

            // Assert
            var saved = await _repository.GetPlayerByIdAsync("device-1");
            Assert.That(saved!.Name, Is.EqualTo("Brave Banana"));
        }
    }
}
