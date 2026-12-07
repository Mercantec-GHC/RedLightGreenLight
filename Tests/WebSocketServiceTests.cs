using Domain;

namespace Tests
{
    public class WebSocketServiceTests
    {
        private FakeWebSocketService _webSocketService = null!;

        [SetUp]
        public void SetUp()
        {
            _webSocketService = new FakeWebSocketService();
        }

        [TearDown]
        public async Task TearDown()
        {
            await _webSocketService.DisposeAsync();
        }

        [Test]
        public async Task SendToDeviceById_SendsToTheDevicesTopic()
        {
            // Act
            await _webSocketService.SendToDeviceByIdAsync("device-1", new WebSocketEvent(GameEvent.PlayerEliminated));

            // Assert
            Assert.That(_webSocketService.SentTopics, Does.Contain("rlgl-server/device-1/events"));
            Assert.That(_webSocketService.SentEvents, Does.Contain(GameEvent.PlayerEliminated));
        }

        [Test]
        public async Task SendToEveryone_SendsToAllDevices()
        {
            // Act
            await _webSocketService.SendToEveryoneAsync(new WebSocketEvent(GameEvent.RedLight));

            // Assert
            Assert.That(_webSocketService.SentTopics, Does.Contain("rlgl-server/all/events"));
        }

        [Test]
        public async Task SendToEveryone_WebAppAlsoGetsTheEvent()
        {
            // Arrange
            var webAppEvents = new List<GameEvent>();

            _webSocketService.OnSignalR += e =>
            {
                webAppEvents.Add(e.Event);

                return Task.CompletedTask;
            };

            // Act
            await _webSocketService.SendToEveryoneAsync(new WebSocketEvent(GameEvent.GreenLight));

            // Assert
            Assert.That(webAppEvents, Does.Contain(GameEvent.GreenLight));
        }

        [Test]
        public void SendToWebApp_NoPagesAreListening_DoesNotCrash()
        {
            // Act & Assert
            Assert.DoesNotThrowAsync(() => _webSocketService.SendToWebAppAsync(new WebSocketEvent(GameEvent.PlayerJoined)));
        }

        [Test]
        public async Task SendToWebApp_OnePageCrashes_OtherPagesStillGetTheEvent()
        {
            // Arrange
            bool secondPageGotEvent = false;

            _webSocketService.OnSignalR += e => throw new Exception("Page crashed");

            _webSocketService.OnSignalR += e =>
            {
                secondPageGotEvent = true;

                return Task.CompletedTask;
            };

            // Act
            await _webSocketService.SendToWebAppAsync(new WebSocketEvent(GameEvent.PlayerJoined));

            // Assert
            Assert.That(secondPageGotEvent, Is.True);
        }

        [Test]
        public async Task SendToWebApp_DoesNotSendToDevices()
        {
            // Act
            await _webSocketService.SendToWebAppAsync(new WebSocketEvent(GameEvent.PlayerMoved));

            // Assert
            Assert.That(_webSocketService.SentEvents, Is.Empty);
        }
    }
}
