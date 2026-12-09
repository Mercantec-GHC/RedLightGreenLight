namespace Domain
{
    public class PlayerDto : Player
    {
        public int Rssi { get; set; }
        public PlayerState State { get; set; } = PlayerState.Waiting;
        public DateTimeOffset? EliminatedAtUtc { get; set; }

        public PlayerDto(string name, string deviceId, PlayerState state) : base(name)
        {
            DeviceId = deviceId;
            State = state;
        }

        public PlayerDto(int id, string name, string deviceId, PlayerState state) : this(name, deviceId, state)
        {
            Id = id;
        }

        public PlayerDto(int id, string name, string deviceId, PlayerState state, int rssi) : this(id, name, deviceId, state)
        {
            Rssi = rssi;
        }

        public PlayerDto(int id, string name, string deviceId, PlayerState state, DateTimeOffset? eliminatedAtUtc) : this(id, name, deviceId, state)
        {
            EliminatedAtUtc = eliminatedAtUtc;
        }
    }
}