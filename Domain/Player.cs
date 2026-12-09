namespace Domain
{
    public class Player
    {
        public int Id { get; set; }
        public string Name { get; set; }

        public string? DeviceId { get; set; }
        public DateTimeOffset? LastPlayedAt { get; set; }

        public Player(string name)
        {
            Name = name;
        }

        public Player(int id, string name) : this(name)
        {
            Id = id;
        }

        public Player(string name, string? deviceId, DateTimeOffset? lastPlayedAt) : this(name)
        {
            DeviceId = deviceId;
            LastPlayedAt = lastPlayedAt;
        }

        public Player(int id, string name, string? deviceId, DateTimeOffset? lastPlayedAt) : this(name, deviceId, lastPlayedAt)
        {
            Id = id;
        }
    }
}