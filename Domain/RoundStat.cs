namespace Domain
{
    public class RoundStat
    {
        public int Id { get; set; }
        public int Length { get; set; } // Length of the round in seconds
        public List<String> Players { get; set; } = new List<string>();
        public string? Winner { get; set; }

        public RoundStat(int length, List<string> players, string? winner)
        {
            Length = length;
            Players = players;
            Winner = winner;
        }
    }
}
