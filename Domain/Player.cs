namespace Domain
{
    public class Player
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public PlayerState State { get; set; } = PlayerState.Waiting;

        // Signal strength range in dBm between a player and the router, which is the goal. Closer to 0 means closer to the goal.
        public const int FarRssi = -60;
        public const int GoalRssi = -15;

        public int Rssi { get; set; } = FarRssi;

        public Player(string id)
        {
            Name = NameGenerator.Generate();
            Id = id;
        }
    }
}
