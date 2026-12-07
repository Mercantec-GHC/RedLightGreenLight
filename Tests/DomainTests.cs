using Domain;

namespace Tests
{
    public class DomainTests
    {
        [Test]
        public void NameGenerator_GivesANameThatIsNotInUse()
        {
            // Arrange
            var namesInUse = new List<string> { "Sneaky Potato", "Wobbly Penguin" };

            // Act
            string name = NameGenerator.Generate(namesInUse);

            // Assert
            Assert.That(namesInUse, Does.Not.Contain(name));
        }

        [Test]
        public void NameGenerator_AllNamesAreInUse_ThrowsError()
        {
            // Arrange
            var namesInUse = new List<string>();

            // There are 24 adjectives and 24 nouns, so 576 names
            for (int i = 0; i < 576; i++)
            {
                namesInUse.Add(NameGenerator.Generate(namesInUse));
            }

            // Act & Assert
            Assert.Throws<InvalidOperationException>(() => NameGenerator.Generate(namesInUse));
        }

        [Test]
        public void WebSocketEvent_SavesEventAndData()
        {
            // Act
            var webSocketEvent = new WebSocketEvent(GameEvent.PlayerMoved, 50);

            // Assert
            Assert.That(webSocketEvent.Event, Is.EqualTo(GameEvent.PlayerMoved));
            Assert.That(webSocketEvent.Data, Is.EqualTo(50));
        }

        [Test]
        public void GameSettings_CustomWithDurationUsesCustom()
        {
            // Arrange
            var settings = new GameSettings();
            var customDuration = new GameDuration(1, 1, 1, 1);

            // Act
            settings.Durations.Custom = customDuration;
            settings.Difficulty = GameDifficulty.Custom;

            // Assert
            Assert.That(settings.CurrentDuration, Is.EqualTo(customDuration));
        }

        [Test]
        public void NewPlayer_StartsFarAwayFromTheGoal()
        {
            // Act
            var player = new Player("device-1", "Sneaky Potato", PlayerState.Waiting);

            // Assert
            Assert.That(player.Rssi, Is.EqualTo(Player.FarRssi));
        }

        [Test]
        public void GameSettings_StartsOnEasy()
        {
            // Act
            var settings = new GameSettings();

            // Assert
            Assert.That(settings.Difficulty, Is.EqualTo(GameDifficulty.Easy));
        }

        [Test]
        public void GameSettings_HardUsesTheHardDuration()
        {
            // Arrange
            var settings = new GameSettings();

            // Act
            settings.Difficulty = GameDifficulty.Hard;

            // Assert
            Assert.That(settings.CurrentDuration, Is.EqualTo(settings.Durations.Hard));
        }

        [Test]
        public void GameSettings_CustomWithoutDurationUsesEasy()
        {
            // Arrange
            var settings = new GameSettings();

            // Act
            settings.Difficulty = GameDifficulty.Custom;

            // Assert
            Assert.That(settings.CurrentDuration, Is.EqualTo(settings.Durations.Easy));
        }

        [Test]
        public void GameDuration_CopyHasTheSameValues()
        {
            // Arrange
            var duration = new GameDuration(1, 2, 3, 4);

            // Act
            var copy = duration.Copy();

            // Assert
            Assert.That(copy, Is.Not.SameAs(duration));
            Assert.That(copy.MinGreenLight, Is.EqualTo(1));
            Assert.That(copy.MaxGreenLight, Is.EqualTo(2));
            Assert.That(copy.MinRedLight, Is.EqualTo(3));
            Assert.That(copy.MaxRedLight, Is.EqualTo(4));
        }
    }
}
