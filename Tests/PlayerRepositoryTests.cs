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
            var player = await _repository.GetPlayerByIdAsync(1);

            // Assert
            Assert.That(player, Is.Null);
        }

        [Test]
        public async Task InsertPlayer_PlayerCanBeFoundAfterwards()
        {
            // Arrange
            var player = new Player("Sneaky Potato");

            // Act
            await _repository.InsertPlayerAsync(player);

            // Assert
            var saved = await _repository.GetPlayerByIdAsync(player.Id);
            Assert.That(saved, Is.Not.Null);
            Assert.That(saved!.Name, Is.EqualTo("Sneaky Potato"));
        }

        [Test]
        public async Task GetPlayerById_OnlyReturnsThatPlayer()
        {
            // Arrange
            var wobblyPenguin = new Player("Wobbly Penguin");
            await _repository.InsertPlayerAsync(new Player("Sneaky Potato"));
            await _repository.InsertPlayerAsync(wobblyPenguin);

            // Act
            var player = await _repository.GetPlayerByIdAsync(wobblyPenguin.Id);

            // Assert
            Assert.That(player!.Name, Is.EqualTo("Wobbly Penguin"));
        }

        [Test]
        public async Task UpdatePlayer_ChangesTheSavedName()
        {
            // Arrange
            var inserted = new Player("Sneaky Potato");
            await _repository.InsertPlayerAsync(inserted);
            var player = await _repository.GetPlayerByIdAsync(inserted.Id);
            player!.Name = "Brave Banana";

            // Act
            await _repository.UpdatePlayerAsync(player);

            // Assert
            var saved = await _repository.GetPlayerByIdAsync(inserted.Id);
            Assert.That(saved!.Name, Is.EqualTo("Brave Banana"));
        }
    }
}
