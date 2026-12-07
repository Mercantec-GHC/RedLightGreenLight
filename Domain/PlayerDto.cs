namespace Domain
{
    public class PlayerDto : Player
    {
        public const int FarRssi = 80;
        public const int GoalRssi = 25;

        public int Rssi { get; set; } = FarRssi;
        public PlayerState State { get; set; } = PlayerState.Waiting;

        public PlayerDto(string id, string name, PlayerState state)
        {
            DeviceId = id;
            Name = name;
            State = state;
        }
    }
}
