namespace Domain
{
    public class PlayerDto : Player
    {
        public const int FarRssi = 80;
        public const int GoalRssi = 25;
        public int Rssi { get; set; } = FarRssi;
        public PlayerState State { get; set; } = PlayerState.Waiting;

        public PlayerDto(int id, string name, string deviceId, PlayerState state)
        {
            DeviceId = deviceId;
            Name = name;
            State = state;
        }
    }
}
