using Domain;
using Moq;
using RedLightGreenLight.Services;
using RedLightGreenLight.Services.Repositories;

namespace Tests
{
    // Mocked services, so the tests don't need a database
    public static class Mocks
    {
        public static Mock<PlayerService> CreatePlayerService(List<Player>? savedPlayers = null)
        {
            savedPlayers ??= new List<Player>();

            var playerService = new Mock<PlayerService>(new PlayerRepository(null!));

            playerService
                .Setup(s => s.PreparePlayerAsync(It.IsAny<string>(), It.IsAny<IEnumerable<string>>(), It.IsAny<bool>()))
                .ReturnsAsync((string id, IEnumerable<string> namesInUse, bool isGameStarted) =>
                {
                    var name = NameGenerator.Generate(namesInUse);
                    var state = isGameStarted ? PlayerState.Spectating : PlayerState.Waiting;

                    var player = new Player(savedPlayers.Select(p => p.Id).DefaultIfEmpty().Max() + 1, name, id, null);

                    savedPlayers.Add(player);

                    return new PlayerDto(player.Id, name, id, state, GameManager.FarRssi);
                });

            playerService
                .Setup(s => s.GetPlayersAsync())
                .ReturnsAsync(() => savedPlayers);

            playerService
                .Setup(s => s.SwapPlayerAsync(It.IsAny<string>(), It.IsAny<int>()))
                .ReturnsAsync((string deviceId, int newPlayerId) => savedPlayers.FirstOrDefault(p => p.Id == newPlayerId));

            playerService
                .Setup(s => s.CreatePlayerAsync(It.IsAny<string>()))
                .ReturnsAsync((string name) =>
                {
                    if (savedPlayers.Any(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
                    {
                        return null;
                    }

                    var player = new Player(savedPlayers.Select(p => p.Id).DefaultIfEmpty().Max() + 1, name);

                    savedPlayers.Add(player);

                    return player;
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
