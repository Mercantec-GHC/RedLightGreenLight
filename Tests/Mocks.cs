using Domain;
using Moq;
using RedLightGreenLight.Services;
using RedLightGreenLight.Services.Repositories;

namespace Tests
{
    // Mocked services, so the tests don't need a database
    public static class Mocks
    {
        // Returns a new player with a generated name, like the real PlayerService does for a new Arduino
        public static Mock<PlayerService> CreatePlayerService()
        {
            var playerService = new Mock<PlayerService>(new PlayerRepository(null!));

            playerService
                .Setup(s => s.PreparePlayerAsync(It.IsAny<string>(), It.IsAny<IEnumerable<string>>(), It.IsAny<bool>()))
                .ReturnsAsync((string id, IEnumerable<string> namesInUse, bool isGameStarted) =>
                {
                    var name = NameGenerator.Generate(namesInUse);
                    var state = isGameStarted ? PlayerState.Spectating : PlayerState.Waiting;

                    return new PlayerDto(id, name, state) { Rssi = GameManager.FarRssi };
                });

            return playerService;
        }

        // Does nothing when saving, and says the latest round is 0
        public static Mock<RoundResultService> CreateRoundResultService()
        {
            return new Mock<RoundResultService>(new RoundResultRepository(null!));
        }
    }
}
