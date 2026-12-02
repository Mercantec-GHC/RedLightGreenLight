namespace Domain
{
    public class GameSettings
    {
        public GameDifficultyDurations Durations { get; set; } = new GameDifficultyDurations();
        public int MaxPlayers { get; set; } = 5;
        public GameDifficulty Difficulty { get; set; } = GameDifficulty.Easy;

        public GameDuration CurrentDuration => Durations.Get(Difficulty);
    }

    public class GameDifficultyDurations
    {
        public GameDuration Easy { get; } = new GameDuration(
            minGreenLight: 3,
            maxGreenLight: 3,
            minRedLight: 3,
            maxRedLight: 3
        );
        public GameDuration Medium { get; } = new GameDuration(
            minGreenLight: 2,
            maxGreenLight: 5,
            minRedLight: 1,
            maxRedLight: 3
        );
        public GameDuration Hard { get; } = new GameDuration(
            minGreenLight: 1,
            maxGreenLight: 2,
            minRedLight: 1,
            maxRedLight: 6
        );
        public GameDuration? Custom { get; set; }

        public GameDuration Get(GameDifficulty difficulty)
        {
            return difficulty switch
            {
                GameDifficulty.Medium => Medium,
                GameDifficulty.Hard => Hard,
                GameDifficulty.Custom => Custom ?? Easy,
                _ => Easy
            };
        }
    }

    public class GameDuration
    {
        public int MinGreenLight { get; set; }
        public int MaxGreenLight { get; set; }
        public int MinRedLight { get; set; }
        public int MaxRedLight { get; set; }

        public GameDuration()
        {

        }

        public GameDuration(int minGreenLight, int maxGreenLight, int minRedLight, int maxRedLight)
        {
            MinGreenLight = minGreenLight;
            MaxGreenLight = maxGreenLight;
            MinRedLight = minRedLight;
            MaxRedLight = maxRedLight;
        }

        public GameDuration Copy()
        {
            return new GameDuration(MinGreenLight, MaxGreenLight, MinRedLight, MaxRedLight);
        }
    }
}
