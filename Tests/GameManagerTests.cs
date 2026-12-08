using Domain;
using Microsoft.Extensions.Logging.Abstractions;
using RedLightGreenLight.Services;

namespace Tests
{
    public class GameManagerTests
    {
        private FakeWebSocketService _webSocketService = null!;
        private FakeRoundResultService _roundResultService = null!;
        private GameManager _gameManager = null!;

        // Runs before every test, so every test gets a new game
        [SetUp]
        public void SetUp()
        {
            _webSocketService = new FakeWebSocketService();

            _roundResultService = new FakeRoundResultService();

            _gameManager = new GameManager(_webSocketService, NullLogger<GameManager>.Instance, _roundResultService);
        }

        [TearDown]
        public async Task TearDown()
        {
            await _webSocketService.DisposeAsync();
        }

        [Test]
        public void AddPlayer_PlayerJoinsAndIsWaiting()
        {
            // Act
            _gameManager.AddPlayer("device-1");

            // Assert
            Assert.That(_gameManager.Players.Count, Is.EqualTo(1));
            Assert.That(_gameManager.Players[0].State, Is.EqualTo(PlayerState.Waiting));
            Assert.That(_gameManager.Players[0].Rssi, Is.EqualTo(GameManager.FarRssi));
        }

        [Test]
        public void AddPlayer_SameDeviceTwice_OnlyJoinsOnce()
        {
            // Act
            _gameManager.AddPlayer("device-1");
            _gameManager.AddPlayer("device-1");

            // Assert
            Assert.That(_gameManager.Players.Count, Is.EqualTo(1));
        }

        [Test]
        public void AddPlayer_GameIsFull_PlayerCantJoin()
        {
            // Arrange
            _gameManager.Settings.MaxPlayers = 1;

            // Act
            _gameManager.AddPlayer("device-1");
            _gameManager.AddPlayer("device-2");

            // Assert
            Assert.That(_gameManager.Players.Count, Is.EqualTo(1));
        }

        [Test]
        public async Task AddPlayer_GameIsRunning_PlayerIsSpectating()
        {
            // Arrange
            _gameManager.AddPlayer("device-1");
            await _gameManager.MarkPlayerAsReadyAsync("device-1");

            // Act
            _gameManager.AddPlayer("device-2");

            // Assert
            var newPlayer = _gameManager.Players.First(p => p.Id == "device-2");
            Assert.That(newPlayer.State, Is.EqualTo(PlayerState.Spectating));
        }

        [Test]
        public async Task MarkPlayerAsReady_NotEveryoneIsReady_GameDoesNotStart()
        {
            // Arrange
            _gameManager.AddPlayer("device-1");
            _gameManager.AddPlayer("device-2");

            // Act
            await _gameManager.MarkPlayerAsReadyAsync("device-1");

            // Assert
            Assert.That(_gameManager.IsGameStarted(), Is.False);
        }

        [Test]
        public async Task MarkPlayerAsReady_EveryoneIsReady_GameStarts()
        {
            // Arrange
            _gameManager.AddPlayer("device-1");
            _gameManager.AddPlayer("device-2");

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
            _gameManager.AddPlayer("device-1");
            _gameManager.AddPlayer("device-2");
            await _gameManager.MarkPlayerAsReadyAsync("device-1");
            await _gameManager.MarkPlayerAsReadyAsync("device-2");

            // Act
            await _gameManager.EliminatePlayerAsync("device-1");

            // Assert
            var player = _gameManager.Players.First(p => p.Id == "device-1");
            Assert.That(player.State, Is.EqualTo(PlayerState.Lost));
            Assert.That(_gameManager.IsGameStarted(), Is.True);
        }

        [Test]
        public async Task EliminatePlayer_LastPlayerLoses_GameIsOver()
        {
            // Arrange
            _gameManager.AddPlayer("device-1");
            await _gameManager.MarkPlayerAsReadyAsync("device-1");

            // Act
            await _gameManager.EliminatePlayerAsync("device-1");

            // Assert
            Assert.That(_gameManager.State, Is.EqualTo(GameState.Finished));
            Assert.That(_webSocketService.SentEvents, Does.Contain(GameEvent.GameOver));
        }

        [Test]
        public async Task PlayerMoved_PlayerReachesTheGoal_PlayerWins()
        {
            // Arrange
            _gameManager.AddPlayer("device-1");
            _gameManager.AddPlayer("device-2");
            await _gameManager.MarkPlayerAsReadyAsync("device-1");
            await _gameManager.MarkPlayerAsReadyAsync("device-2");

            // Act
            await _gameManager.PlayerMovedAsync("device-1", GameManager.GoalRssi);

            // Assert
            var winner = _gameManager.Players.First(p => p.Id == "device-1");
            var loser = _gameManager.Players.First(p => p.Id == "device-2");
            Assert.That(winner.State, Is.EqualTo(PlayerState.Won));
            Assert.That(loser.State, Is.EqualTo(PlayerState.Lost));
            Assert.That(_gameManager.State, Is.EqualTo(GameState.Finished));
        }

        [Test]
        public async Task PlayerMoved_PlayerReachesTheGoal_SavesRoundResults()
        {
            // Arrange
            _gameManager.AddPlayer("device-1");
            _gameManager.AddPlayer("device-2");
            await _gameManager.MarkPlayerAsReadyAsync("device-1");
            await _gameManager.MarkPlayerAsReadyAsync("device-2");

            // Act
            await _gameManager.PlayerMovedAsync("device-1", GameManager.GoalRssi);

            // Assert
            Assert.That(_roundResultService.SavedPlayers.Count, Is.EqualTo(2));
        }

        [Test]
        public async Task StartGame_RoundNumberIsOneAfterTheLatestSavedRound()
        {
            // Arrange
            _roundResultService.LatestRoundNumber = 4;
            _gameManager.AddPlayer("device-1");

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
            _gameManager.AddPlayer("device-1");

            // Act
            await _gameManager.MarkPlayerAsReadyAsync("device-1");

            // Assert
            Assert.That(_gameManager.StartedAtUtc, Is.GreaterThanOrEqualTo(before));
        }

        [Test]
        public async Task EliminatePlayer_RemembersWhenThePlayerWasEliminated()
        {
            // Arrange
            _gameManager.AddPlayer("device-1");
            _gameManager.AddPlayer("device-2");
            await _gameManager.MarkPlayerAsReadyAsync("device-1");
            await _gameManager.MarkPlayerAsReadyAsync("device-2");

            // Act
            await _gameManager.EliminatePlayerAsync("device-1");

            // Assert
            var player = _gameManager.Players.First(p => p.Id == "device-1");
            Assert.That(player.EliminatedAtUtc, Is.Not.Null);
        }

        [Test]
        public async Task PlayerMoved_PlayerReachesTheGoal_SavesTheCurrentRoundNumber()
        {
            // Arrange
            _roundResultService.LatestRoundNumber = 2;
            _gameManager.AddPlayer("device-1");
            await _gameManager.MarkPlayerAsReadyAsync("device-1");

            // Act
            await _gameManager.PlayerMovedAsync("device-1", GameManager.GoalRssi);

            // Assert
            Assert.That(_roundResultService.SavedRoundNumber, Is.EqualTo(3));
        }

        [Test]
        public async Task PlayerMoved_PlayerIsNotAtTheGoal_GameContinues()        {
            // Arrange
            _gameManager.AddPlayer("device-1");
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
            _gameManager.AddPlayer("device-1");

            // Act
            await _gameManager.RemovePlayerAsync("device-1");

            // Assert
            Assert.That(_gameManager.Players, Is.Empty);
        }

        [Test]
        public void Reset_RemovesAllPlayers()
        {
            // Arrange
            _gameManager.AddPlayer("device-1");
            _gameManager.AddPlayer("device-2");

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
            _gameManager.AddPlayer("device-1");
            _gameManager.AddPlayer("device-2");
            await _gameManager.MarkPlayerAsReadyAsync("device-1");

            // Act
            await _gameManager.MarkPlayerAsWaitingAsync("device-1");

            // Assert
            var player = _gameManager.Players.First(p => p.Id == "device-1");
            Assert.That(player.State, Is.EqualTo(PlayerState.Waiting));
        }

        [Test]
        public async Task MarkPlayerAsWaiting_GameIsRunning_PlayerKeepsPlaying()
        {
            // Arrange
            _gameManager.AddPlayer("device-1");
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
            _gameManager.AddPlayer("device-1");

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
            _gameManager.AddPlayer("device-1");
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
            _gameManager.AddPlayer("device-1");

            // Act
            await _gameManager.StartGameAsync();

            // Assert
            Assert.That(_gameManager.IsGameStarted(), Is.False);
        }

        [Test]
        public async Task StartGame_PlayersStartFarAway()
        {
            // Arrange
            _gameManager.AddPlayer("device-1");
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
            _gameManager.AddPlayer("device-1");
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
            _gameManager.AddPlayer("device-1");
            await _gameManager.MarkPlayerAsReadyAsync("device-1");

            // Act & Assert
            Assert.ThrowsAsync<ArgumentException>(() => _gameManager.ChangeLightAsync(GameState.Finished));
        }

        [Test]
        public async Task EliminatePlayer_PlayerIsNotPlaying_NothingHappens()
        {
            // Arrange
            _gameManager.AddPlayer("device-1");

            // Act
            await _gameManager.EliminatePlayerAsync("device-1");

            // Assert
            Assert.That(_gameManager.Players[0].State, Is.EqualTo(PlayerState.Waiting));
        }

        [Test]
        public async Task EliminatePlayer_DeviceIsTold()
        {
            // Arrange
            _gameManager.AddPlayer("device-1");
            _gameManager.AddPlayer("device-2");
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
            _gameManager.AddPlayer("device-1");

            // Act
            await _gameManager.PlayerMovedAsync("device-1", 50);

            // Assert
            Assert.That(_gameManager.Players[0].Rssi, Is.EqualTo(GameManager.FarRssi));
        }

        [Test]
        public async Task PlayerWon_EveryoneIsToldWhoWon()
        {
            // Arrange
            _gameManager.AddPlayer("device-1");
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
            _gameManager.AddPlayer("device-1");

            // Act
            await _gameManager.PlayerWon(_gameManager.Players[0]);

            // Assert
            Assert.That(_gameManager.Players[0].State, Is.EqualTo(PlayerState.Waiting));
        }

        [Test]
        public async Task RemovePlayer_LastPlayingPlayerLeaves_GameIsOver()
        {
            // Arrange
            _gameManager.AddPlayer("device-1");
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
            _gameManager.AddPlayer("device-1");
            _gameManager.AddPlayer("device-2");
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
