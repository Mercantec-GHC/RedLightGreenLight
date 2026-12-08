
using Domain;
using Microsoft.EntityFrameworkCore;

namespace RedLightGreenLight.Services
{
    public class PlayerService
    {
        private readonly AppDbContext _db;

        public PlayerService(AppDbContext db)
        {
            _db = db;
        }

        public async Task<PlayerDto> ConnectPlayerAsync(
            int playerId,
            string deviceId)
        {
            // Check whether this Arduino has connected before
            var player = await _db.Players
                .FirstOrDefaultAsync(p => p.DeviceId == deviceId);

            if (player == null)
            {
                // Generate a name for a new Arduino
                var namesInUse = await _db.Players
                    .Where(p => p.Name != null)
                    .Select(p => p.Name!)
                    .ToListAsync();

                player = new Player
                {
                    DeviceId = deviceId,
                    Name = NameGenerator.Generate(namesInUse)
                };

                _db.Players.Add(player);
                await _db.SaveChangesAsync();
            }

            return new PlayerDto(
                playerId,
                player.Name!,
                deviceId,
                PlayerState.Waiting
            );
        }
    }
}
