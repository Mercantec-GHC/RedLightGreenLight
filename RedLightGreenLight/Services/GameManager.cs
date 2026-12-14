using Domain;

namespace RedLightGreenLight.Services
{
    public class GameManager
    {
        public const int FarRssi = 80;
        public const int GoalRssi = 25;

        private readonly List<PlayerDto> players = new();

        // Works like lock(players), but allows await inside it
        private readonly SemaphoreSlim _playersLock = new(1, 1);

        // Stops a light change from overwriting Finished when the game ends at the same time
        private readonly object _stateLock = new();

        public IReadOnlyList<PlayerDto> Players
        {
            get
            {
                _playersLock.Wait();

                try
                {
                    return players.ToArray();
                }
                finally
                {
                    _playersLock.Release();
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
        private readonly PlayerService _playerService;
        private readonly RoundResultService _roundResultService;

        public GameManager(
            WebSocketService webSocketService,
            ILogger<GameManager> logger,
            PlayerService playerService,
            RoundResultService roundResultService)
        {
            _webSocketService = webSocketService;
            _logger = logger;
            _playerService = playerService;
            _roundResultService = roundResultService;

            _logger.LogInformation($"Game manager created. Max players: {Settings.MaxPlayers}, difficulty: {Settings.Difficulty}.");
        }

        #region Player Management

        public async Task<bool> AddPlayer(string id)
        {
            _logger.LogInformation($"Player {id} is trying to join the game.");

            await _playersLock.WaitAsync();

            try
            {
                if (players.Any(p => p.DeviceId == id))
                {
                    _logger.LogInformation($"Device {id} is already in the game.");

                    return false;
                }

                if (players.Count >= Settings.MaxPlayers)
                {
                    _logger.LogWarning($"Player {id} cannot join because the maximum of {Settings.MaxPlayers} players is reached.");

                    return false;
                }

                var player = await _playerService.PreparePlayerAsync(id, players.Select(p => p.Name), IsGameStarted());

                players.Add(player);

                await _webSocketService.SendToDeviceByIdAsync(id, new WebSocketEvent(GameEvent.PlayerJoined, new { player.Name, player.State }));

                _logger.LogInformation($"Player {id} joined the game. Players: {players.Count}/{Settings.MaxPlayers}.");

                return true;
            }
            finally
            {
                _playersLock.Release();
            }
        }

        public async Task<bool> RenamePlayerAsync(int playerId, string name)
        {
            name = name.Trim();

            if (string.IsNullOrEmpty(name))
            {
                _logger.LogWarning($"Player {playerId} cannot be renamed because the name is empty.");

                return false;
            }

            await _playersLock.WaitAsync();

            try
            {
                var savedPlayers = await _playerService.GetPlayersAsync();

                var player = savedPlayers.FirstOrDefault(p => p.Id == playerId);

                if (player is null)
                {
                    _logger.LogWarning($"Player {playerId} cannot be renamed because they were not found.");

                    return false;
                }

                if (savedPlayers.Any(p => p.Id != playerId && p.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
                {
                    _logger.LogWarning($"Player {playerId} cannot be renamed to {name} because the name is in use.");

                    return false;
                }

                player.Name = name;

                await _playerService.UpdatePlayerAsync(player);

                var playerInGame = players.FirstOrDefault(p => p.Id == playerId);

                if (playerInGame is not null)
                {
                    playerInGame.Name = name;

                    await _webSocketService.SendToDeviceByIdAsync(playerInGame.DeviceId!, new WebSocketEvent(GameEvent.PlayerJoined, new { playerInGame.Name, playerInGame.State }));
                }

                _logger.LogInformation($"Player {playerId} was renamed to {name}.");

                return true;
            }
            finally
            {
                _playersLock.Release();
            }
        }

        public async Task<bool> SwapPlayerAsync(string deviceId, int playerId)
        {
            if (IsGameStarted())
            {
                _logger.LogWarning($"Device {deviceId} cannot swap player while the game is running.");

                return false;
            }

            await _playersLock.WaitAsync();

            try
            {
                var device = players.FirstOrDefault(p => p.DeviceId == deviceId);

                if (device is null)
                {
                    _logger.LogWarning($"Device {deviceId} cannot swap player because it is not in the game.");

                    return false;
                }

                if (players.Any(p => p.DeviceId != deviceId && p.Id == playerId))
                {
                    _logger.LogWarning($"Device {deviceId} cannot swap to player {playerId} because another device is using it.");

                    return false;
                }

                var newPlayer = await _playerService.SwapPlayerAsync(deviceId, playerId);

                if (newPlayer is null)
                {
                    _logger.LogWarning($"Device {deviceId} cannot swap to player {playerId} because the player was not found.");

                    return false;
                }

                device.Id = newPlayer.Id;
                device.Name = newPlayer.Name;

                await _webSocketService.SendToDeviceByIdAsync(deviceId, new WebSocketEvent(GameEvent.PlayerJoined, new { device.Name, device.State }));

                _logger.LogInformation($"Device {deviceId} is now playing as {newPlayer.Name}.");

                return true;
            }
            finally
            {
                _playersLock.Release();
            }
        }

        public async Task MarkPlayerAsReadyAsync(string playerId)
        {
            await _playersLock.WaitAsync();

            try
            {
                if (IsGameStarted())
                {
                    _logger.LogWarning($"Cannot mark player {playerId} as ready because the game is running.");

                    return;
                }

                var player = players.FirstOrDefault(p => p.DeviceId == playerId);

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

                _logger.LogInformation($"Player {playerId} is ready. Ready players: {readyCount}/{players.Count}.");
            }
            finally
            {
                _playersLock.Release();
            }

            await _webSocketService.SendToWebAppAsync(new WebSocketEvent(GameEvent.PlayerReady, playerId));

            await StartGameIfAllReadyAsync();
        }

        public async Task MarkPlayerAsWaitingAsync(string playerId)
        {
            await _playersLock.WaitAsync();

            try
            {
                if (IsGameStarted())
                {
                    _logger.LogWarning($"Cannot mark player {playerId} as waiting because the game is running.");

                    return;
                }

                var player = players.FirstOrDefault(p => p.DeviceId == playerId);

                if (player is null)
                {
                    _logger.LogWarning($"Cannot mark player {playerId} as waiting because they were not found.");

                    return;
                }

                player.State = PlayerState.Waiting;
            }
            finally
            {
                _playersLock.Release();
            }

            _logger.LogInformation($"Player {playerId} is no longer ready.");

            await _webSocketService.SendToWebAppAsync(new WebSocketEvent(GameEvent.PlayerWaiting, playerId));
        }

        public async Task RemovePlayerAsync(string playerId)
        {
            await _playersLock.WaitAsync();

            try
            {
                if (players.RemoveAll(p => p.DeviceId == playerId) == 0)
                {
                    _logger.LogWarning($"Cannot remove player {playerId} because they were not found.");

                    return;
                }
            }
            finally
            {
                _playersLock.Release();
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

            var notReady = Players.Where(p => p.State != PlayerState.Ready).Select(p => p.DeviceId).ToList();

            if (notReady.Count > 0)
            {
                _logger.LogWarning($"Cannot start the game because these players are not ready: {string.Join(", ", notReady)}.");

                return;
            }

            foreach (var p in Players)
            {
                p.State = PlayerState.Playing;
                p.Rssi = FarRssi;
                p.EliminatedAtUtc = null;
            }

            CurrentRoundNumber = await _roundResultService.GetLatestRoundNumberAsync() + 1;
            StartedAtUtc = DateTimeOffset.UtcNow;

            _logger.LogInformation($"Game started with {Players.Count} players.");

            await _webSocketService.SendToEveryoneAsync(new WebSocketEvent(GameEvent.GameStarted));

            // Set after GameStarted is sent, so GameHandler's first GreenLight can't reach the Arduinos before it
            State = GameState.GreenLight;
        }

        public bool IsGameStarted()
        {
            return State != GameState.Waiting && State != GameState.Finished;
        }

        public async Task ChangeLightAsync(GameState light)
        {
            GameEvent lightEvent = light switch
            {
                GameState.GreenLight => GameEvent.GreenLight,
                GameState.YellowLight => GameEvent.YellowLight,
                GameState.RedLight => GameEvent.RedLight,
                _ => throw new ArgumentException($"{light} is not a light.", nameof(light))
            };

            lock (_stateLock)
            {
                if (!IsGameStarted())
                {
                    return;
                }

                State = light;
            }

            _logger.LogInformation($"Light changed to {light}.");

            await _webSocketService.SendToEveryoneAsync(new WebSocketEvent(lightEvent));
        }

        public async Task EndGameAsync()
        {
            _logger.LogInformation($"Ending the game (previous state: {State}).");

            lock (_stateLock)
            {
                State = GameState.Finished;
            }

            var players = Players.Where(p => p.State != PlayerState.Spectating).ToList();

            var winner = players.FirstOrDefault(p => p.State == PlayerState.Won);

            players.Where(p => p.State == PlayerState.Playing).ToList().ForEach(p => p.State = PlayerState.Lost);

            EndedAtUtc = DateTimeOffset.UtcNow;

            await _roundResultService.BulkInsertRoundResultAsync(players, CurrentRoundNumber, StartedAtUtc, EndedAtUtc);

            if (winner is null)
            {
                _logger.LogInformation("No players won the game.");

                await _webSocketService.SendToEveryoneAsync(new WebSocketEvent(GameEvent.GameOver));

                return;
            }

            _logger.LogInformation($"Player {winner.DeviceId} has won the game!");

            await _webSocketService.SendToEveryoneAsync(new WebSocketEvent(GameEvent.PlayerWon, winner));
        }

        public async Task PlayerMovedAsync(string playerId, int rssi)
        {
            var player = Players.FirstOrDefault(p => p.DeviceId == playerId);

            if (player is null)
            {
                _logger.LogWarning($"Movement from player {playerId} ignored because they were not found.");

                return;
            }

            if (player.State != PlayerState.Playing)
            {
                return;
            }

            player.Rssi = rssi;

            await _webSocketService.SendToWebAppAsync(new WebSocketEvent(GameEvent.PlayerMoved, playerId));

            if (rssi <= GoalRssi)
            {
                await PlayerWon(player);
            }
        }

        public async Task EliminatePlayerAsync(string playerId)
        {
            var player = Players.FirstOrDefault(p => p.DeviceId == playerId);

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
                _logger.LogWarning($"Player {player.DeviceId} cannot win because they are not playing (state: {player.State}).");

                return;
            }

            player.State = PlayerState.Won;

            _logger.LogInformation($"Player {player.DeviceId} reached the goal.");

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

            _playersLock.Wait();

            try
            {
                players.Clear();
            }
            finally
            {
                _playersLock.Release();
            }

            Settings = new GameSettings();

            State = GameState.Waiting;

            _logger.LogInformation("Game has been reset.");
        }
    }
}