namespace Domain
{
    public class PlayerDto : Player
    {
        public int Rssi { get; set; }
        public PlayerState State { get; set; } = PlayerState.Waiting;
        public DateTimeOffset? EliminatedAtUtc { get; set; }

        public PlayerDto(string id, string name, PlayerState state) : base(id, name)
        {
            State = state;
        }
    }
}
