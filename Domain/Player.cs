namespace Domain
{
    public class Player
    {
        public const int FarRssi = 70;
        public const int GoalRssi = 15;

        public string Id { get; set; }
        public string Name { get; set; }
        public int Rssi { get; set; } = FarRssi;
        public PlayerState State { get; set; } = PlayerState.Waiting;

        public Player(string id)
        {
            Name = NameGenerator.Generate();
            Id = id;
        }
    }
}
