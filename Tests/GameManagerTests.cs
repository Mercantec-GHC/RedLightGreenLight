using Domain;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using RedLightGreenLight.Services;

namespace Tests
{
    public class GameManagerTests
    {
        private FakeWebSocketService _webSocketService = null!;
        private Mock<PlayerService> _playerService = null!;
        private List<Player> _savedPlayers = null!;
        private Mock<RoundResultService> _roundResultService = null!;
        private GameManager _gameManager = null!;

        // Runs before every test, so every test gets a new game
        [SetUp]
        public void SetUp()
        {
            _webSocketService = new FakeWebSocketService();

            _savedPlayers = new List<Player>();

            _playerService = Mocks.CreatePlayerService(_savedPlayers);

            _roundResultService = Mocks.CreateRoundResultService();

            _gameManager = new GameManager(_webSocketService, NullLogger<GameManager>.Instance, _playerService.Object, _roundResultService.Object);
        }

        [TearDown]
        public async Task TearDown()
        {
            await _webSocketService.DisposeAsync();
        }

        [Test]
        public async Task AddPlayer_PlayerJoinsAndIsWaiting()
        {
            // Act
            await _gameManager.AddPlayer("device-1");

            // Assert
            Assert.That(_gameManager.Players.Count, Is.EqualTo(1));
            Assert.That(_gameManager.Players[0].State, Is.EqualTo(PlayerState.Waiting));
            Assert.That(_gameManager.Players[0].Rssi, Is.EqualTo(GameManager.FarRssi));
        }

        [Test]
        public async Task AddPlayer_SameDeviceTwice_OnlyJoinsOnce()
        {
            // Act
            await _gameManager.AddPlayer("device-1");
            await _gameManager.AddPlayer("device-1");

            // Assert
            Assert.That(_gameManager.Players.Count, Is.EqualTo(1));
        }

        [Test]
        public async Task AddPlayer_GameIsFull_PlayerCantJoin()
        {
            // Arrange
            _gameManager.Settings.MaxPlayers = 1;

            // Act
            await _gameManager.AddPlayer("device-1");
            await _gameManager.AddPlayer("device-2");

            // Assert
            Assert.That(_gameManager.Players.Count, Is.EqualTo(1));
        }

        [Test]
        public async Task AddPlayer_GameIsRunning_PlayerIsSpectating()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");
            await _gameManager.MarkPlayerAsReadyAsync("device-1");

            // Act
            await _gameManager.AddPlayer("device-2");

            // Assert
            var newPlayer = _gameManager.Players.First(p => p.DeviceId == "device-2");
            Assert.That(newPlayer.State, Is.EqualTo(PlayerState.Spectating));
        }

        [Test]
        public async Task AddPlayer_UsesTheNameFromThePlayerService()
        {
            // Arrange
            _playerService
                .Setup(s => s.PreparePlayerAsync("device-1", It.IsAny<IEnumerable<string>>(), It.IsAny<bool>()))
                .ReturnsAsync(new PlayerDto("Saved Name", "device-1", PlayerState.Waiting));

            // Act
            await _gameManager.AddPlayer("device-1");

            // Assert
            Assert.That(_gameManager.Players[0].Name, Is.EqualTo("Saved Name"));
        }

        [Test]
        public async Task AddPlayer_SendsTheNamesAlreadyInUseToThePlayerService()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");
            string firstName = _gameManager.Players[0].Name;

            // Act
            await _gameManager.AddPlayer("device-2");

            // Assert
            _playerService.Verify(s => s.PreparePlayerAsync(
                "device-2",
                It.Is<IEnumerable<string>>(names => names.Contains(firstName)),
                false), Times.Once);
        }

        [Test]
        public async Task AddPlayer_GameIsRunning_TellsThePlayerServiceTheGameStarted()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");
            await _gameManager.MarkPlayerAsReadyAsync("device-1");

            // Act
            await _gameManager.AddPlayer("device-2");

            // Assert
            _playerService.Verify(s => s.PreparePlayerAsync("device-2", It.IsAny<IEnumerable<string>>(), true), Times.Once);
        }

        [Test]
        public async Task AddPlayer_SameDeviceTwice_OnlyAsksThePlayerServiceOnce()
        {
            // Act
            await _gameManager.AddPlayer("device-1");
            await _gameManager.AddPlayer("device-1");

            // Assert
            _playerService.Verify(s => s.PreparePlayerAsync("device-1", It.IsAny<IEnumerable<string>>(), It.IsAny<bool>()), Times.Once);
        }

        [Test]
        public async Task AddPlayer_GameIsFull_DoesNotAskThePlayerService()
        {
            // Arrange
            _gameManager.Settings.MaxPlayers = 1;
            await _gameManager.AddPlayer("device-1");

            // Act
            await _gameManager.AddPlayer("device-2");

            // Assert
            _playerService.Verify(s => s.PreparePlayerAsync("device-2", It.IsAny<IEnumerable<string>>(), It.IsAny<bool>()), Times.Never);
        }

        [Test]
        public async Task AddPlayer_ManyPlayersJoinAtTheSameTime_GameDoesNotGetTooFull()
        {
            // Arrange
            _gameManager.Settings.MaxPlayers = 3;

            // The player service takes a little time, so all the joins happen at the same time
            _playerService
                .Setup(s => s.PreparePlayerAsync(It.IsAny<string>(), It.IsAny<IEnumerable<string>>(), It.IsAny<bool>()))
                .Returns(async (string id, IEnumerable<string> namesInUse, bool isGameStarted) =>
                {
                    await Task.Delay(10);

                    return new PlayerDto(id, id, PlayerState.Waiting);
                });

            // Act
            var joins = new List<Task>();

            for (int i = 1; i <= 10; i++)
            {
                joins.Add(_gameManager.AddPlayer($"device-{i}"));
            }

            await Task.WhenAll(joins);

            // Assert
            Assert.That(_gameManager.Players.Count, Is.EqualTo(3));
        }

        [Test]
        public async Task AddPlayer_SameDeviceJoinsManyTimesAtTheSameTime_OnlyJoinsOnce()
        {
            // Arrange
            // The player service takes a little time, so all the joins happen at the same time
            _playerService
                .Setup(s => s.PreparePlayerAsync(It.IsAny<string>(), It.IsAny<IEnumerable<string>>(), It.IsAny<bool>()))
                .Returns(async (string id, IEnumerable<string> namesInUse, bool isGameStarted) =>
                {
                    await Task.Delay(10);

                    return new PlayerDto(id, id, PlayerState.Waiting);
                });

            // Act
            var joins = new List<Task>();

            for (int i = 0; i < 10; i++)
            {
                joins.Add(_gameManager.AddPlayer("device-1"));
            }

            await Task.WhenAll(joins);

            // Assert
            Assert.That(_gameManager.Players.Count, Is.EqualTo(1));
        }

        [Test]
        public async Task RenamePlayer_NewName_PlayerGetsTheNewName()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");

            // Act
            bool renamed = await _gameManager.RenamePlayerAsync(1, "Speedy Snail");

            // Assert
            Assert.That(renamed, Is.True);
            Assert.That(_gameManager.Players[0].Name, Is.EqualTo("Speedy Snail"));
        }

        [Test]
        public async Task RenamePlayer_PlayerIsInTheGame_DeviceGetsTheNewName()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");
            _webSocketService.SentEvents.Clear();

            // Act
            await _gameManager.RenamePlayerAsync(1, "Speedy Snail");

            // Assert
            Assert.That(_webSocketService.SentEvents, Does.Contain(GameEvent.PlayerJoined));
        }

        [Test]
        public async Task RenamePlayer_NewName_IsSavedByThePlayerService()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");

            // Act
            await _gameManager.RenamePlayerAsync(1, "Speedy Snail");

            // Assert
            _playerService.Verify(s => s.UpdatePlayerAsync(It.Is<Player>(p => p.Id == 1 && p.Name == "Speedy Snail")), Times.Once);
        }

        [Test]
        public async Task RenamePlayer_NameHasSpaces_SpacesAreRemoved()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");

            // Act
            await _gameManager.RenamePlayerAsync(1, "  Speedy Snail  ");

            // Assert
            Assert.That(_gameManager.Players[0].Name, Is.EqualTo("Speedy Snail"));
        }

        [Test]
        public async Task RenamePlayer_EmptyName_IsNotRenamed()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");
            var oldName = _gameManager.Players[0].Name;

            // Act
            bool renamed = await _gameManager.RenamePlayerAsync(1, "   ");

            // Assert
            Assert.That(renamed, Is.False);
            Assert.That(_gameManager.Players[0].Name, Is.EqualTo(oldName));
            _playerService.Verify(s => s.UpdatePlayerAsync(It.IsAny<Player>()), Times.Never);
        }

        [Test]
        public async Task RenamePlayer_NameIsUsedByAnotherPlayer_IsNotRenamed()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");
            await _gameManager.AddPlayer("device-2");
            var otherName = _gameManager.Players.First(p => p.DeviceId == "device-2").Name;

            // Act
            bool renamed = await _gameManager.RenamePlayerAsync(1, otherName.ToUpper());

            // Assert
            Assert.That(renamed, Is.False);
            _playerService.Verify(s => s.UpdatePlayerAsync(It.IsAny<Player>()), Times.Never);
        }

        [Test]
        public async Task RenamePlayer_UnknownPlayer_IsNotRenamed()
        {
            // Act
            bool renamed = await _gameManager.RenamePlayerAsync(99, "Speedy Snail");

            // Assert
            Assert.That(renamed, Is.False);
        }

        [Test]
        public async Task RenamePlayer_PlayerNotInTheGame_IsRenamed()
        {
            // Arrange
            _savedPlayers.Add(new Player(10, "Sneaky Potato"));

            // Act
            bool renamed = await _gameManager.RenamePlayerAsync(10, "Speedy Snail");

            // Assert
            Assert.That(renamed, Is.True);
            Assert.That(_savedPlayers[0].Name, Is.EqualTo("Speedy Snail"));
        }

        [Test]
        public async Task RenamePlayer_NameIsUsedByAPlayerNotInTheGame_IsNotRenamed()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");
            _savedPlayers.Add(new Player(10, "Sneaky Potato"));

            // Act
            bool renamed = await _gameManager.RenamePlayerAsync(1, "sneaky potato");

            // Assert
            Assert.That(renamed, Is.False);
        }

        [Test]
        public async Task SwapPlayer_FreePlayer_DeviceGetsTheNewPlayer()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");
            _savedPlayers.Add(new Player(10, "Sneaky Potato"));

            // Act
            bool swapped = await _gameManager.SwapPlayerAsync("device-1", 10);

            // Assert
            Assert.That(swapped, Is.True);
            Assert.That(_gameManager.Players[0].DeviceId, Is.EqualTo("device-1"));
            Assert.That(_gameManager.Players[0].Id, Is.EqualTo(10));
            Assert.That(_gameManager.Players[0].Name, Is.EqualTo("Sneaky Potato"));
        }

        [Test]
        public async Task SwapPlayer_FreePlayer_DeviceGetsTheNewName()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");
            _savedPlayers.Add(new Player(10, "Sneaky Potato"));
            _webSocketService.SentEvents.Clear();

            // Act
            await _gameManager.SwapPlayerAsync("device-1", 10);

            // Assert
            Assert.That(_webSocketService.SentEvents, Does.Contain(GameEvent.PlayerJoined));
        }

        [Test]
        public async Task StartGame_PlayerWasEliminatedLastRound_EliminationIsCleared()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");
            await _gameManager.AddPlayer("device-2");
            await _gameManager.MarkPlayerAsReadyAsync("device-1");
            await _gameManager.MarkPlayerAsReadyAsync("device-2");
            await _gameManager.EliminatePlayerAsync("device-1");
            await _gameManager.EndGameAsync();

            // Act
            await _gameManager.MarkPlayerAsReadyAsync("device-1");
            await _gameManager.MarkPlayerAsReadyAsync("device-2");

            // Assert
            var player = _gameManager.Players.First(p => p.DeviceId == "device-1");
            Assert.That(player.State, Is.EqualTo(PlayerState.Playing));
            Assert.That(player.EliminatedAtUtc, Is.Null);
        }

        [Test]
        public async Task SwapPlayer_PlayerUsedByAnotherDevice_IsNotSwapped()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");
            await _gameManager.AddPlayer("device-2");

            // Act
            bool swapped = await _gameManager.SwapPlayerAsync("device-1", 2);

            // Assert
            Assert.That(swapped, Is.False);
            Assert.That(_gameManager.Players.First(p => p.DeviceId == "device-1").Id, Is.EqualTo(1));
        }

        [Test]
        public async Task SwapPlayer_GameIsRunning_IsNotSwapped()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");
            _savedPlayers.Add(new Player(10, "Sneaky Potato"));
            _gameManager.State = GameState.GreenLight;

            // Act
            bool swapped = await _gameManager.SwapPlayerAsync("device-1", 10);

            // Assert
            Assert.That(swapped, Is.False);
        }

        [Test]
        public async Task MarkPlayerAsReady_NotEveryoneIsReady_GameDoesNotStart()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");
            await _gameManager.AddPlayer("device-2");

            // Act
            await _gameManager.MarkPlayerAsReadyAsync("device-1");

            // Assert
            Assert.That(_gameManager.IsGameStarted(), Is.False);
        }

        [Test]
        public async Task MarkPlayerAsReady_EveryoneIsReady_GameStarts()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");
            await _gameManager.AddPlayer("device-2");

            // Act
            await _gameManager.MarkPlayerAsReadyAsync("device-1");
            await _gameManager.MarkPlayerAsReadyAsync("device-2");

            // Assert
            Assert.That(_gameManager.State, Is.EqualTo(GameState.GreenLight));
            Assert.That(_gameManager.Players.All(p => p.State == PlayerState.Playing), Is.True);
            Assert.That(_webSocketService.SentEvents, Does.Contain(GameEvent.GameStarted));
        }

        [Test]
        public async Task EliminatePlayer_PlayerLoses()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");
            await _gameManager.AddPlayer("device-2");
            await _gameManager.MarkPlayerAsReadyAsync("device-1");
            await _gameManager.MarkPlayerAsReadyAsync("device-2");

            // Act
            await _gameManager.EliminatePlayerAsync("device-1");

            // Assert
            var player = _gameManager.Players.First(p => p.DeviceId == "device-1");
            Assert.That(player.State, Is.EqualTo(PlayerState.Lost));
            Assert.That(_gameManager.IsGameStarted(), Is.True);
        }

        [Test]
        public async Task EliminatePlayer_LastPlayerLoses_GameIsOver()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");
            await _gameManager.MarkPlayerAsReadyAsync("device-1");

            // Act
            await _gameManager.EliminatePlayerAsync("device-1");

            // Assert
            Assert.That(_gameManager.State, Is.EqualTo(GameState.Finished));
            Assert.That(_webSocketService.SentEvents, Does.Contain(GameEvent.GameOver));
        }

        [Test]
        public async Task EliminatePlayer_LastPlayerLoses_SavesRoundResultsWithoutAWinner()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");
            await _gameManager.MarkPlayerAsReadyAsync("device-1");

            // Act
            await _gameManager.EliminatePlayerAsync("device-1");

            // Assert
            _roundResultService.Verify(s => s.BulkInsertRoundResultAsync(
                It.Is<List<PlayerDto>>(players => players.All(p => p.State != PlayerState.Won)),
                It.IsAny<int>(),
                It.IsAny<DateTimeOffset>(),
                It.IsAny<DateTimeOffset>()), Times.Once);
        }

        [Test]
        public async Task PlayerMoved_PlayerReachesTheGoal_PlayerWins()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");
            await _gameManager.AddPlayer("device-2");
            await _gameManager.MarkPlayerAsReadyAsync("device-1");
            await _gameManager.MarkPlayerAsReadyAsync("device-2");

            // Act
            await _gameManager.PlayerMovedAsync("device-1", GameManager.GoalRssi);

            // Assert
            var winner = _gameManager.Players.First(p => p.DeviceId == "device-1");
            var loser = _gameManager.Players.First(p => p.DeviceId == "device-2");
            Assert.That(winner.State, Is.EqualTo(PlayerState.Won));
            Assert.That(loser.State, Is.EqualTo(PlayerState.Lost));
            Assert.That(_gameManager.State, Is.EqualTo(GameState.Finished));
        }

        [Test]
        public async Task PlayerMoved_PlayerReachesTheGoal_SavesRoundResults()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");
            await _gameManager.AddPlayer("device-2");
            await _gameManager.MarkPlayerAsReadyAsync("device-1");
            await _gameManager.MarkPlayerAsReadyAsync("device-2");

            // Act
            await _gameManager.PlayerMovedAsync("device-1", GameManager.GoalRssi);

            // Assert
            _roundResultService.Verify(s => s.BulkInsertRoundResultAsync(
                It.Is<List<PlayerDto>>(players => players.Count == 2),
                It.IsAny<int>(),
                It.IsAny<DateTimeOffset>(),
                It.IsAny<DateTimeOffset>()), Times.Once);
        }

        [Test]
        public async Task EndGame_NoWinner_PlayingPlayersLose()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");
            await _gameManager.AddPlayer("device-2");
            await _gameManager.MarkPlayerAsReadyAsync("device-1");
            await _gameManager.MarkPlayerAsReadyAsync("device-2");

            // Act
            await _gameManager.EndGameAsync();

            // Assert
            Assert.That(_gameManager.Players.All(p => p.State == PlayerState.Lost), Is.True);
        }

        [Test]
        public async Task EndGame_PlayerIsSpectating_NoRoundResultForSpectator()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");
            await _gameManager.MarkPlayerAsReadyAsync("device-1");
            await _gameManager.AddPlayer("device-2");

            // Act
            await _gameManager.PlayerMovedAsync("device-1", GameManager.GoalRssi);

            // Assert
            var spectator = _gameManager.Players.First(p => p.DeviceId == "device-2");
            Assert.That(spectator.State, Is.EqualTo(PlayerState.Spectating));
            _roundResultService.Verify(s => s.BulkInsertRoundResultAsync(
                It.Is<List<PlayerDto>>(players => players.Count == 1 && players[0].DeviceId == "device-1"),
                It.IsAny<int>(),
                It.IsAny<DateTimeOffset>(),
                It.IsAny<DateTimeOffset>()), Times.Once);
        }

        [Test]
        public async Task StartGame_RoundNumberIsOneAfterTheLatestSavedRound()
        {
            // Arrange
            _roundResultService.Setup(s => s.GetLatestRoundNumberAsync()).ReturnsAsync(4);
            await _gameManager.AddPlayer("device-1");

            // Act
            await _gameManager.MarkPlayerAsReadyAsync("device-1");

            // Assert
            Assert.That(_gameManager.CurrentRoundNumber, Is.EqualTo(5));
        }

        [Test]
        public async Task StartGame_RemembersWhenTheGameStarted()
        {
            // Arrange
            var before = DateTimeOffset.UtcNow;
            await _gameManager.AddPlayer("device-1");

            // Act
            await _gameManager.MarkPlayerAsReadyAsync("device-1");

            // Assert
            Assert.That(_gameManager.StartedAtUtc, Is.GreaterThanOrEqualTo(before));
        }

        [Test]
        public async Task EliminatePlayer_RemembersWhenThePlayerWasEliminated()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");
            await _gameManager.AddPlayer("device-2");
            await _gameManager.MarkPlayerAsReadyAsync("device-1");
            await _gameManager.MarkPlayerAsReadyAsync("device-2");

            // Act
            await _gameManager.EliminatePlayerAsync("device-1");

            // Assert
            var player = _gameManager.Players.First(p => p.DeviceId == "device-1");
            Assert.That(player.EliminatedAtUtc, Is.Not.Null);
        }

        [Test]
        public async Task PlayerMoved_PlayerReachesTheGoal_SavesTheCurrentRoundNumber()
        {
            // Arrange
            _roundResultService.Setup(s => s.GetLatestRoundNumberAsync()).ReturnsAsync(2);
            await _gameManager.AddPlayer("device-1");
            await _gameManager.MarkPlayerAsReadyAsync("device-1");

            // Act
            await _gameManager.PlayerMovedAsync("device-1", GameManager.GoalRssi);

            // Assert
            _roundResultService.Verify(s => s.BulkInsertRoundResultAsync(
                It.IsAny<List<PlayerDto>>(),
                3,
                It.IsAny<DateTimeOffset>(),
                It.IsAny<DateTimeOffset>()), Times.Once);
        }

        [Test]
        public async Task PlayerMoved_PlayerIsNotAtTheGoal_GameContinues()        {
            // Arrange
            await _gameManager.AddPlayer("device-1");
            await _gameManager.MarkPlayerAsReadyAsync("device-1");

            // Act
            await _gameManager.PlayerMovedAsync("device-1", 50);

            // Assert
            Assert.That(_gameManager.Players[0].Rssi, Is.EqualTo(50));
            Assert.That(_gameManager.IsGameStarted(), Is.True);
        }

        [Test]
        public async Task RemovePlayer_PlayerIsGone()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");

            // Act
            await _gameManager.RemovePlayerAsync("device-1");

            // Assert
            Assert.That(_gameManager.Players, Is.Empty);
        }

        [Test]
        public async Task Reset_RemovesAllPlayers()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");
            await _gameManager.AddPlayer("device-2");

            // Act
            _gameManager.Reset();

            // Assert
            Assert.That(_gameManager.Players, Is.Empty);
            Assert.That(_gameManager.State, Is.EqualTo(GameState.Waiting));
        }

        [Test]
        public async Task MarkPlayerAsWaiting_ReadyPlayerIsWaitingAgain()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");
            await _gameManager.AddPlayer("device-2");
            await _gameManager.MarkPlayerAsReadyAsync("device-1");

            // Act
            await _gameManager.MarkPlayerAsWaitingAsync("device-1");

            // Assert
            var player = _gameManager.Players.First(p => p.DeviceId == "device-1");
            Assert.That(player.State, Is.EqualTo(PlayerState.Waiting));
        }

        [Test]
        public async Task MarkPlayerAsWaiting_GameIsRunning_PlayerKeepsPlaying()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");
            await _gameManager.MarkPlayerAsReadyAsync("device-1");

            // Act
            await _gameManager.MarkPlayerAsWaitingAsync("device-1");

            // Assert
            Assert.That(_gameManager.Players[0].State, Is.EqualTo(PlayerState.Playing));
        }

        [Test]
        public async Task MarkPlayerAsReady_UnknownPlayer_NothingHappens()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");

            // Act
            await _gameManager.MarkPlayerAsReadyAsync("unknown-device");

            // Assert
            Assert.That(_gameManager.Players[0].State, Is.EqualTo(PlayerState.Waiting));
            Assert.That(_gameManager.IsGameStarted(), Is.False);
        }

        [Test]
        public async Task MarkPlayerAsReady_GameIsOver_NewGameStarts()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");
            await _gameManager.MarkPlayerAsReadyAsync("device-1");
            await _gameManager.EliminatePlayerAsync("device-1");

            // Act
            await _gameManager.MarkPlayerAsReadyAsync("device-1");

            // Assert
            Assert.That(_gameManager.IsGameStarted(), Is.True);
            Assert.That(_gameManager.Players[0].State, Is.EqualTo(PlayerState.Playing));
        }

        [Test]
        public async Task StartGame_NoPlayers_GameDoesNotStart()
        {
            // Act
            await _gameManager.StartGameAsync();

            // Assert
            Assert.That(_gameManager.IsGameStarted(), Is.False);
        }

        [Test]
        public async Task StartGame_PlayersAreNotReady_GameDoesNotStart()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");

            // Act
            await _gameManager.StartGameAsync();

            // Assert
            Assert.That(_gameManager.IsGameStarted(), Is.False);
        }

        [Test]
        public async Task StartGame_PlayersStartFarAway()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");
            _gameManager.Players[0].Rssi = 30;

            // Act
            await _gameManager.MarkPlayerAsReadyAsync("device-1");

            // Assert
            Assert.That(_gameManager.Players[0].Rssi, Is.EqualTo(GameManager.FarRssi));
        }

        [Test]
        public async Task ChangeLight_GameIsRunning_LightChanges()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");
            await _gameManager.MarkPlayerAsReadyAsync("device-1");

            // Act
            await _gameManager.ChangeLightAsync(GameState.RedLight);

            // Assert
            Assert.That(_gameManager.State, Is.EqualTo(GameState.RedLight));
            Assert.That(_webSocketService.SentEvents, Does.Contain(GameEvent.RedLight));
        }

        [Test]
        public async Task ChangeLight_NoGameIsRunning_LightDoesNotChange()
        {
            // Act
            await _gameManager.ChangeLightAsync(GameState.RedLight);

            // Assert
            Assert.That(_gameManager.State, Is.EqualTo(GameState.Waiting));
        }

        [Test]
        public async Task ChangeLight_NotALight_ThrowsError()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");
            await _gameManager.MarkPlayerAsReadyAsync("device-1");

            // Act & Assert
            Assert.ThrowsAsync<ArgumentException>(() => _gameManager.ChangeLightAsync(GameState.Finished));
        }

        [Test]
        public async Task EliminatePlayer_PlayerIsNotPlaying_NothingHappens()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");

            // Act
            await _gameManager.EliminatePlayerAsync("device-1");

            // Assert
            Assert.That(_gameManager.Players[0].State, Is.EqualTo(PlayerState.Waiting));
        }

        [Test]
        public async Task EliminatePlayer_DeviceIsTold()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");
            await _gameManager.AddPlayer("device-2");
            await _gameManager.MarkPlayerAsReadyAsync("device-1");
            await _gameManager.MarkPlayerAsReadyAsync("device-2");

            // Act
            await _gameManager.EliminatePlayerAsync("device-1");

            // Assert
            Assert.That(_webSocketService.SentTopics, Does.Contain("rlgl-server/device-1/events"));
            Assert.That(_webSocketService.SentEvents, Does.Contain(GameEvent.PlayerEliminated));
        }

        [Test]
        public async Task PlayerMoved_PlayerIsNotPlaying_DoesNotMove()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");

            // Act
            await _gameManager.PlayerMovedAsync("device-1", 50);

            // Assert
            Assert.That(_gameManager.Players[0].Rssi, Is.EqualTo(GameManager.FarRssi));
        }

        [Test]
        public async Task PlayerWon_EveryoneIsToldWhoWon()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");
            await _gameManager.MarkPlayerAsReadyAsync("device-1");

            // Act
            await _gameManager.PlayerWon(_gameManager.Players[0]);

            // Assert
            Assert.That(_webSocketService.SentEvents, Does.Contain(GameEvent.PlayerWon));
        }

        [Test]
        public async Task PlayerWon_PlayerIsNotPlaying_CantWin()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");

            // Act
            await _gameManager.PlayerWon(_gameManager.Players[0]);

            // Assert
            Assert.That(_gameManager.Players[0].State, Is.EqualTo(PlayerState.Waiting));
        }

        [Test]
        public async Task RemovePlayer_LastPlayingPlayerLeaves_GameIsOver()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");
            await _gameManager.MarkPlayerAsReadyAsync("device-1");

            // Act
            await _gameManager.RemovePlayerAsync("device-1");

            // Assert
            Assert.That(_gameManager.State, Is.EqualTo(GameState.Finished));
        }

        [Test]
        public async Task RemovePlayer_OnlyReadyPlayersAreLeft_GameStarts()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");
            await _gameManager.AddPlayer("device-2");
            await _gameManager.MarkPlayerAsReadyAsync("device-1");

            // Act
            await _gameManager.RemovePlayerAsync("device-2");

            // Assert
            Assert.That(_gameManager.IsGameStarted(), Is.True);
        }

        [Test]
        public void Reset_SettingsGoBackToDefault()
        {
            // Arrange
            _gameManager.Settings.Difficulty = GameDifficulty.Hard;

            // Act
            _gameManager.Reset();

            // Assert
            Assert.That(_gameManager.Settings.Difficulty, Is.EqualTo(GameDifficulty.Easy));
        }
    }
}
