namespace Domain
{
    public class PlayerStats
    {
        public string PlayerId { get; set; }
        public string Name { get; set; }
        public int GamesPlayed { get; set; }
        public int Wins { get; set; }
        public int LongestTimeAlive { get; set; }
        public int AverageTimeAlive { get; set; }
        public int WinRate => GamesPlayed == 0 ? 0 : Wins * 100 / GamesPlayed;
        public string? MostMet { get; set; }
        public string? Rival { get; set; }
    }
}
