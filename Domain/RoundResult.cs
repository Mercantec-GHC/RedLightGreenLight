namespace Domain
{
    public class RoundResult
    {
        public int Id { get; set; }
        public int RoundNumber { get; set; }
        
        public int PlayerId { get; set; }
        public Player Player { get; set; }

        public int TimeAlive { get; set; }
        public bool IsWinner { get; set; }
    }
}
