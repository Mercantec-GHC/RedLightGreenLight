
using Domain;
using Microsoft.EntityFrameworkCore;
using RedLightGreenLight.Services.Repositories;
using System.Xml.Linq;

namespace RedLightGreenLight.Services
{
    public class PlayerService
    {
        private readonly PlayerRepository _playerRepository;

        public PlayerService(PlayerRepository playerRepository)
        {
            _playerRepository = playerRepository;
        }

        public virtual async Task<PlayerDto> PreparePlayerAsync(string id, IEnumerable<string> namesInUse, bool isGameStarted)
        {
            var player = await _playerRepository.GetPlayerByDeviceIdAsync(id);

            if (player is null)
            {
                var unplayedPlayers = await _playerRepository.GetUnplayedPlayersWithoutDeviceAsync();

                player = unplayedPlayers.FirstOrDefault(p => !namesInUse.Contains(p.Name));
            }

            if (player is null)
            {
                var savedNames = (await _playerRepository.GetPlayersAsync()).Select(p => p.Name);

                var name = NameGenerator.Generate(namesInUse.Concat(savedNames));

                player = new Player(name, id, DateTimeOffset.UtcNow);

                await _playerRepository.InsertPlayerAsync(player);
            }
            else
            {
                player.DeviceId = id;
                player.LastPlayedAt = DateTimeOffset.UtcNow;

                await _playerRepository.UpdatePlayerAsync(player);
            }

            var state = isGameStarted ? PlayerState.Spectating : PlayerState.Waiting;

            return new PlayerDto(player.Id, player.Name, id, state, GameManager.FarRssi);
        }

        public virtual async Task<List<Player>> GetPlayersAsync()
        {
            return await _playerRepository.GetPlayersAsync();
        }

        public virtual async Task<Player?> GetPlayerByIdAsync(int id)
        {
            return await _playerRepository.GetPlayerByIdAsync(id);
        }

        public virtual async Task UpdatePlayerAsync(Player player)
        {
            await _playerRepository.UpdatePlayerAsync(player);
        }

        public virtual async Task<Player?> CreatePlayerAsync(string name)
        {
            name = name.Trim();

            if (string.IsNullOrEmpty(name))
            {
                return null;
            }

            var savedPlayers = await _playerRepository.GetPlayersAsync();

            if (savedPlayers.Any(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase)))
            {
                return null;
            }

            var player = new Player(name);

            await _playerRepository.InsertPlayerAsync(player);

            return player;
        }

        public virtual async Task<Player?> SwapPlayerAsync(string deviceId, int newPlayerId)
        {
            var newPlayer = await _playerRepository.GetPlayerByIdAsync(newPlayerId);

            if (newPlayer is null)
            {
                return null;
            }

            var oldPlayer = await _playerRepository.GetPlayerByDeviceIdAsync(deviceId);

            if (oldPlayer is not null && oldPlayer.Id != newPlayer.Id)
            {
                if (await _playerRepository.HasPlayedAsync(oldPlayer.Id))
                {
                    oldPlayer.DeviceId = null;

                    await _playerRepository.UpdatePlayerAsync(oldPlayer);
                }
                else
                {
                    await _playerRepository.DeletePlayerAsync(oldPlayer);
                }
            }

            newPlayer.DeviceId = deviceId;
            newPlayer.LastPlayedAt = DateTimeOffset.UtcNow;

            await _playerRepository.UpdatePlayerAsync(newPlayer);

            return newPlayer;
        }
    }
}