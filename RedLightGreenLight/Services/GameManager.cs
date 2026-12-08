using Domain;

namespace RedLightGreenLight.Services
{
    public class GameManager
    {
        public const int FarRssi = 80;
        public const int GoalRssi = 25;

        private readonly List<PlayerDto> players = new();
        public IReadOnlyList<PlayerDto> Players
        {
            get
            {
                lock (players)
                {
                    return players.ToArray();
                }
            }
        }

        public GameSettings Settings { get; set; } = new GameSettings();

        public GameState State { get; set; } = GameState.Waiting;

        public int CurrentRoundNumber { get; set; }
        public DateTimeOffset StartedAtUtc { get; set; }
        public DateTimeOffset EndedAtUtc { get; set; }

        private readonly WebSocketService _webSocketService;
        private readonly ILogger<GameManager> _logger;
        private readonly RoundResultService _roundResultService;

        public GameManager(WebSocketService webSocketService, ILogger<GameManager> logger, RoundResultService roundResultService)
        {
            _webSocketService = webSocketService;
            _logger = logger;
            _roundResultService = roundResultService;

            _logger.LogInformation($"Game manager created. Max players: {Settings.MaxPlayers}, difficulty: {Settings.Difficulty}.");
        }

        #region Player Management

        public void AddPlayer(string id)
        {
            _logger.LogInformation($"Player {id} is trying to join the game.");

            lock (players)
            {
                if (players.Any(p => p.Id == id))
                {
                    _logger.LogInformation($"Device {id} is already in the game.");

                    return;
                }

                if (players.Count >= Settings.MaxPlayers)
                {
                    _logger.LogWarning($"Player {id} cannot join because the maximum of {Settings.MaxPlayers} players is reached.");

                    return;
                }

                var name = NameGenerator.Generate(players.Select(p => p.Name));
                var state = IsGameStarted() ? PlayerState.Spectating : PlayerState.Waiting;

                players.Add(new PlayerDto(id, name, state) { Rssi = FarRssi });

                _webSocketService.SendToDeviceByIdAsync(id, new WebSocketEvent(GameEvent.PlayerJoined, new { name, state }));

                _logger.LogInformation($"Player {id} joined the game. Players: {players.Count}/{Settings.MaxPlayers}.");
            }
        }

        public async Task MarkPlayerAsReadyAsync(string playerId)
        {
            bool allReady;

            lock (players)
            {
                if (IsGameStarted())
                {
                    _logger.LogWarning($"Cannot mark player {playerId} as ready because the game is running.");

                    return;
                }

                var player = players.FirstOrDefault(p => p.Id == playerId);

                if (player is null)
                {
                    _logger.LogWarning($"Cannot mark player {playerId} as ready because they were not found.");

                    return;
                }

                if (State == GameState.Finished)
                {
                    foreach (var participant in players)
                    {
                        participant.State = PlayerState.Waiting;
                        participant.Rssi = FarRssi;
                    }

                    State = GameState.Waiting;
                }

                if (player.State == PlayerState.Ready) return;

                player.State = PlayerState.Ready;

                int readyCount = players.Count(p => p.State == PlayerState.Ready);

                allReady = readyCount == players.Count;

                _logger.LogInformation($"Player {playerId} is ready. Ready players: {readyCount}/{players.Count}.");
            }


            await _webSocketService.SendToWebAppAsync(new WebSocketEvent(GameEvent.PlayerReady, playerId));

            if (!allReady)
            {
                return;
            }

            _logger.LogInformation("All players are ready. Starting the game...");

            await StartGameAsync();
        }

        public async Task MarkPlayerAsWaitingAsync(string playerId)
        {
            if (IsGameStarted())
            {
                _logger.LogWarning($"Cannot mark player {playerId} as waiting because the game is running.");

                return;
            }

            var player = Players.FirstOrDefault(p => p.Id == playerId);

            if (player is null)
            {
                _logger.LogWarning($"Cannot mark player {playerId} as waiting because they were not found.");

                return;
            }

            player.State = PlayerState.Waiting;

            _logger.LogInformation($"Player {playerId} is no longer ready.");

            await _webSocketService.SendToWebAppAsync(new WebSocketEvent(GameEvent.PlayerWaiting, playerId));
        }

        public async Task RemovePlayerAsync(string playerId)
        {
            lock (players)
            {
                if (players.RemoveAll(p => p.Id == playerId) == 0)
                {
                    _logger.LogWarning($"Cannot remove player {playerId} because they were not found.");

                    return;
                }
            }

            _logger.LogInformation($"Player {playerId} left the game (state: {State}). Players: {Players.Count}/{Settings.MaxPlayers}.");

            await EndGameIfNoPlayersLeftAsync();

            await StartGameIfAllReadyAsync();
        }

        #endregion

        #region Game Management and Actions

        public async Task StartGameAsync()
        {
            _logger.LogInformation($"Trying to start the game with {Players.Count} players.");

            if (IsGameStarted())
            {
                _logger.LogInformation($"Game has already started (state: {State}).");

                return;
            }

            if (Players.Count == 0)
            {
                _logger.LogWarning("Cannot start a game without any players.");

                return;
            }

            var notReady = Players.Where(p => p.State != PlayerState.Ready).Select(p => p.Id).ToList();

            if (notReady.Count > 0)
            {
                _logger.LogWarning($"Cannot start the game because these players are not ready: {string.Join(", ", notReady)}.");

                return;
            }

            foreach (var p in Players)
            {
                p.State = PlayerState.Playing;
                p.Rssi = FarRssi;
            }

            State = GameState.GreenLight;

            CurrentRoundNumber = await _roundResultService.GetLatestRoundNumberAsync() + 1;
            StartedAtUtc = DateTimeOffset.UtcNow;

            _logger.LogInformation($"Game started with {Players.Count} players.");

            await _webSocketService.SendToEveryoneAsync(new WebSocketEvent(GameEvent.GameStarted));
        }

        public bool IsGameStarted()
        {
            return State != GameState.Waiting && State != GameState.Finished;
        }

        public async Task ChangeLightAsync(GameState light)
        {
            if (!IsGameStarted())
            {
                return;
            }

            GameEvent lightEvent = light switch
            {
                GameState.GreenLight => GameEvent.GreenLight,
                GameState.YellowLight => GameEvent.YellowLight,
                GameState.RedLight => GameEvent.RedLight,
                _ => throw new ArgumentException($"{light} is not a light.", nameof(light))
            };

            State = light;

            _logger.LogInformation($"Light changed to {light}.");

            await _webSocketService.SendToEveryoneAsync(new WebSocketEvent(lightEvent));
        }

        public async Task EndGameAsync()
        {
            _logger.LogInformation($"Ending the game (previous state: {State}).");

            State = GameState.Finished;

            var winner = Players.FirstOrDefault(p => p.State == PlayerState.Won);

            if (winner is null)
            {
                _logger.LogInformation("No players won the game.");

                await _webSocketService.SendToEveryoneAsync(new WebSocketEvent(GameEvent.GameOver));

                return;
            }

            Players.Where(p => p != winner).ToList().ForEach(p => p.State = PlayerState.Lost);

            EndedAtUtc = DateTimeOffset.UtcNow;

            await _roundResultService.BulkInsertRoundResultAsync(Players.ToList(), CurrentRoundNumber, StartedAtUtc, EndedAtUtc);

            _logger.LogInformation($"Player {winner.Id} has won the game!");

            await _webSocketService.SendToEveryoneAsync(new WebSocketEvent(GameEvent.PlayerWon, winner));
        }

        public async Task PlayerMovedAsync(string playerId, int? rssi = null)
        {
            var player = Players.FirstOrDefault(p => p.Id == playerId);

            if (player is null)
            {
                _logger.LogWarning($"Movement from player {playerId} ignored because they were not found.");

                return;
            }

            if (rssi is int value)
            {
                if (player.State != PlayerState.Playing)
                {
                    return;
                }

                player.Rssi = value;

                await _webSocketService.SendToWebAppAsync(new WebSocketEvent(GameEvent.PlayerMoved, playerId));

                if (value <= GoalRssi)
                {
                    await PlayerWon(player);
                }

                return;
            }

            if (player.State != PlayerState.Playing)
            {
                _logger.LogWarning($"Movement from player {playerId} ignored because they are not playing.");

                return;
            }

            _logger.LogInformation($"Player {playerId} moved during {State}.");
        }

        public async Task EliminatePlayerAsync(string playerId)
        {
            var player = Players.FirstOrDefault(p => p.Id == playerId);

            if (player?.State != PlayerState.Playing)
            {
                _logger.LogWarning($"Cannot eliminate player {playerId} because they are not playing.");

                return;
            }

            player.State = PlayerState.Lost;

            player.EliminatedAtUtc = DateTimeOffset.UtcNow;

            _logger.LogInformation($"Player {playerId} has been eliminated.");

            await _webSocketService.SendToDeviceByIdAsync(playerId, new WebSocketEvent(GameEvent.PlayerEliminated));

            await _webSocketService.SendToWebAppAsync(new WebSocketEvent(GameEvent.PlayerEliminated, playerId));

            await EndGameIfNoPlayersLeftAsync();
        }

        public async Task PlayerWon(PlayerDto player)
        {
            if (!player.State.Equals(PlayerState.Playing))
            {
                _logger.LogWarning($"Player {player.Id} cannot win because they are not playing (state: {player.State}).");

                return;
            }

            player.State = PlayerState.Won;

            _logger.LogInformation($"Player {player.Id} reached the goal.");

            await EndGameAsync();
        }

        private async Task EndGameIfNoPlayersLeftAsync()
        {
            if (!IsGameStarted() || Players.Any(p => p.State == PlayerState.Playing))
            {
                return;
            }

            _logger.LogInformation("No players are left. Ending the game.");

            await EndGameAsync();
        }

        private async Task StartGameIfAllReadyAsync()
        {
            if (IsGameStarted() || Players.Count == 0 || Players.Any(p => p.State != PlayerState.Ready))
            {
                return;
            }
            
            _logger.LogInformation("All players are ready. Starting the game...");
         
            await StartGameAsync();
        }

        #endregion

        public void Reset()
        {
            _logger.LogInformation($"Resetting the game. Removing {Players.Count} players.");

            lock (players)
            {
                players.Clear();
            }

            Settings = new GameSettings();

            State = GameState.Waiting;

            _logger.LogInformation("Game has been reset.");
        }
    }
}