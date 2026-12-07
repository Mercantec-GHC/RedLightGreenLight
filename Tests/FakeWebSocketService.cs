using Domain;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using RedLightGreenLight.Services;

namespace Tests
{
    // A WebSocketService that doesn't need an MQTT broker. It only remembers what was sent.
    public class FakeWebSocketService : WebSocketService
    {
        public List<GameEvent> SentEvents { get; } = new();

        public List<string> SentTopics { get; } = new();

        public FakeWebSocketService() : base(new ConfigurationBuilder().Build(), NullLogger<WebSocketService>.Instance)
        {
        }

        protected override Task PublishAsync(string topic, WebSocketEvent webSocketEvent)
        {
            SentEvents.Add(webSocketEvent.Event);
            SentTopics.Add(topic);

            return Task.CompletedTask;
        }
    }
}
