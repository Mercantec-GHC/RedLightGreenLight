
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
            var player = await _playerRepository.GetPlayerByIdAsync(id);

            if (player is null)
            {
                var name = NameGenerator.Generate(namesInUse);

                player = new Player(id, name);

                await _playerRepository.InsertPlayerAsync(player);
            }

            var state = isGameStarted ? PlayerState.Spectating : PlayerState.Waiting;

            return new PlayerDto(player.Id, player.Name, state) { Rssi = GameManager.FarRssi };
        }

        public virtual async Task UpdatePlayerAsync(Player player)
        {
            await _playerRepository.UpdatePlayerAsync(player);
        }
    }
}