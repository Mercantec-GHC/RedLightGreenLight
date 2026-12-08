using Domain;
using Microsoft.Extensions.Logging.Abstractions;
using RedLightGreenLight.Services;

namespace Tests
{
    public class GameHandlerTests
    {
        private FakeWebSocketService _webSocketService = null!;
        private GameManager _gameManager = null!;
        private GameHandler _gameHandler = null!;

        [SetUp]
        public void SetUp()
        {
            _webSocketService = new FakeWebSocketService();

            _gameManager = new GameManager(_webSocketService, NullLogger<GameManager>.Instance, Mocks.CreatePlayerService().Object, Mocks.CreateRoundResultService().Object);

            _gameHandler = new GameHandler(_gameManager, NullLogger<GameHandler>.Instance);
        }

        [TearDown]
        public async Task TearDown()
        {
            await _gameHandler.StopAsync(CancellationToken.None);

            _gameHandler.Dispose();

            await _webSocketService.DisposeAsync();
        }

        [Test]
        public async Task GameStarts_LightTurnsGreen()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");
            await _gameManager.MarkPlayerAsReadyAsync("device-1");

            // Act
            await _gameHandler.StartAsync(CancellationToken.None);
            await Task.Delay(300);

            // Assert
            Assert.That(_gameManager.State, Is.EqualTo(GameState.GreenLight));
            Assert.That(_webSocketService.SentEvents, Does.Contain(GameEvent.GreenLight));
        }

        [Test]
        public async Task NoGameIsRunning_LightDoesNotChange()
        {
            // Act
            await _gameHandler.StartAsync(CancellationToken.None);
            await Task.Delay(300);

            // Assert
            Assert.That(_gameManager.State, Is.EqualTo(GameState.Waiting));
            Assert.That(_webSocketService.SentEvents, Is.Empty);
        }
    }
}
