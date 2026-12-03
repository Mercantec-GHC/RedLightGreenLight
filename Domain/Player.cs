namespace Domain
{
    public class Player
    {
        public const int FarRssi = 80;
        public const int GoalRssi = 25;

        public string Id { get; set; }
        public string Name { get; }
        public int Rssi { get; set; } = FarRssi;
        public PlayerState State { get; set; } = PlayerState.Waiting;

        public Player(string id, string name, PlayerState state)
        {
            Id = id;
            Name = name;
            State = state;
        }
    }
}
