using Domain;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using RedLightGreenLight.Services;

namespace Tests
{
    public class MQTTListenerServiceTests
    {
        private FakeWebSocketService _webSocketService = null!;
        private GameManager _gameManager = null!;
        private MQTTListenerService _listener = null!;

        [SetUp]
        public void SetUp()
        {
            _webSocketService = new FakeWebSocketService();

            _gameManager = new GameManager(_webSocketService, NullLogger<GameManager>.Instance, Mocks.CreatePlayerService().Object, Mocks.CreateRoundResultService().Object);

            _listener = new MQTTListenerService(new ConfigurationBuilder().Build(), _gameManager, _webSocketService, NullLogger<MQTTListenerService>.Instance);
        }

        [TearDown]
        public async Task TearDown()
        {
            _listener.Dispose();

            await _webSocketService.DisposeAsync();
        }

        [Test]
        public async Task HandleMessage_DeviceIsOnline_PlayerJoins()
        {
            // Act
            await _listener.HandleMessage("rlgl-arduino/device-1/status", "online");

            // Assert
            Assert.That(_gameManager.Players.Count, Is.EqualTo(1));
            Assert.That(_gameManager.Players[0].DeviceId, Is.EqualTo("device-1"));
        }

        [Test]
        public async Task HandleMessage_DeviceIsOffline_PlayerLeaves()
        {
            // Arrange
            await _listener.HandleMessage("rlgl-arduino/device-1/status", "online");

            // Act
            await _listener.HandleMessage("rlgl-arduino/device-1/status", "offline");

            // Assert
            Assert.That(_gameManager.Players, Is.Empty);
        }

        [Test]
        public async Task HandleMessage_GameIsFull_WebAppIsNotTold()
        {
            // Arrange
            _gameManager.Settings.MaxPlayers = 1;
            await _listener.HandleMessage("rlgl-arduino/device-1/status", "online");
            var webAppEvents = new List<GameEvent>();
            _webSocketService.OnSignalR += e =>
            {
                webAppEvents.Add(e.Event);
                return Task.CompletedTask;
            };

            // Act
            await _listener.HandleMessage("rlgl-arduino/device-2/status", "online");

            // Assert
            Assert.That(webAppEvents, Does.Not.Contain(GameEvent.PlayerJoined));
        }

        [Test]
        public async Task HandleMessage_StatusWithSpaces_StillWorks()
        {
            // Act
            await _listener.HandleMessage("rlgl-arduino/device-1/status", "  online \n");

            // Assert
            Assert.That(_gameManager.Players.Count, Is.EqualTo(1));
        }

        [Test]
        public async Task HandleMessage_UnknownStatus_NothingHappens()
        {
            // Act
            await _listener.HandleMessage("rlgl-arduino/device-1/status", "sleeping");

            // Assert
            Assert.That(_gameManager.Players, Is.Empty);
        }

        [Test]
        public async Task HandleMessage_PlayerReadyEvent_PlayerIsReady()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");
            await _gameManager.AddPlayer("device-2");

            // Act
            await _listener.HandleMessage("rlgl-arduino/device-1/events", """{ "event": "PlayerReady" }""");

            // Assert
            var player = _gameManager.Players.First(p => p.DeviceId == "device-1");
            Assert.That(player.State, Is.EqualTo(PlayerState.Ready));
        }

        [Test]
        public async Task HandleMessage_PlayerWaitingEvent_PlayerIsWaiting()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");
            await _gameManager.AddPlayer("device-2");
            await _gameManager.MarkPlayerAsReadyAsync("device-1");

            // Act
            await _listener.HandleMessage("rlgl-arduino/device-1/events", """{ "event": "PlayerWaiting" }""");

            // Assert
            var player = _gameManager.Players.First(p => p.DeviceId == "device-1");
            Assert.That(player.State, Is.EqualTo(PlayerState.Waiting));
        }

        [Test]
        public async Task HandleMessage_PlayerMovedWithSignalStrength_PlayerMoves()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");
            await _gameManager.MarkPlayerAsReadyAsync("device-1");

            // Act
            await _listener.HandleMessage("rlgl-arduino/device-1/events", """{ "event": "PlayerMoved", "data": 60 }""");

            // Assert
            Assert.That(_gameManager.Players[0].Rssi, Is.EqualTo(60));
        }

        [Test]
        public async Task HandleMessage_PlayerEliminatedEvent_PlayerLoses()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");
            await _gameManager.AddPlayer("device-2");
            await _gameManager.MarkPlayerAsReadyAsync("device-1");
            await _gameManager.MarkPlayerAsReadyAsync("device-2");

            // Act
            await _listener.HandleMessage("rlgl-arduino/device-1/events", """{ "event": "PlayerEliminated" }""");

            // Assert
            var player = _gameManager.Players.First(p => p.DeviceId == "device-1");
            Assert.That(player.State, Is.EqualTo(PlayerState.Lost));
        }

        [Test]
        public async Task HandleMessage_InvalidJson_DoesNotCrash()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");

            // Act
            await _listener.HandleMessage("rlgl-arduino/device-1/events", "this is not json");

            // Assert
            Assert.That(_gameManager.Players[0].State, Is.EqualTo(PlayerState.Waiting));
        }

        [Test]
        public async Task HandleMessage_WrongTopic_IsIgnored()
        {
            // Act
            await _listener.HandleMessage("some/other/topic/online", "online");

            // Assert
            Assert.That(_gameManager.Players, Is.Empty);
        }
    }
}
