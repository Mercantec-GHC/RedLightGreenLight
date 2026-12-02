using Domain;

namespace RedLightGreenLight.Services
{
    public class GameHandler : BackgroundService
    {
        private readonly GameManager _gameManager;
        private readonly ILogger<GameHandler> _logger;

        public GameHandler(GameManager gameManager, ILogger<GameHandler> logger)
        {
            _gameManager = gameManager;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    if (!_gameManager.IsGameStarted())
                    {
                        continue;
                    }

                    _logger.LogInformation("Game handler is running the game.");

                    while (_gameManager.IsGameStarted())
                    {
                        await ShowLightAsync(GameState.GreenLight, GetGreenLightDuration(), stoppingToken);

                        if (_gameManager.Settings.Difficulty != GameDifficulty.Hard)
                        {
                            var yellowLightDuration = _gameManager.Settings.Difficulty switch
                            {
                                GameDifficulty.Medium => TimeSpan.FromMilliseconds(500),
                                _ => TimeSpan.FromSeconds(1)
                            };

                            await ShowLightAsync(GameState.YellowLight, yellowLightDuration, stoppingToken);
                        }

                        await ShowLightAsync(GameState.RedLight, GetRedLightDuration(), stoppingToken);
                    }

                    _logger.LogInformation("Game handler stopped running the game.");
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Game handler failed");
                }
            }
        }

        private async Task ShowLightAsync(GameState light, TimeSpan duration, CancellationToken stoppingToken)
        {
            await _gameManager.ChangeLightAsync(light);

            DateTime lightEndsAt = DateTime.UtcNow + duration;

            while (DateTime.UtcNow < lightEndsAt && _gameManager.IsGameStarted())
            {
                await Task.Delay(100, stoppingToken);
            }
        }

        private TimeSpan GetGreenLightDuration()
        {
            var duration = _gameManager.Settings.CurrentDuration;

            return RandomSeconds(duration.MinGreenLight, duration.MaxGreenLight);
        }

        private TimeSpan GetRedLightDuration()
        {
            var duration = _gameManager.Settings.CurrentDuration;

            return RandomSeconds(duration.MinRedLight, duration.MaxRedLight);
        }

        private static TimeSpan RandomSeconds(double min, double max)
        {
            return TimeSpan.FromSeconds(min + Random.Shared.NextDouble() * (max - min));
        }
    }
}