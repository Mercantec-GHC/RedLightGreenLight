using Microsoft.Extensions.Logging;
using RedLightGreenLight.Services.Logging;

namespace Tests
{
    public class LogServiceTests
    {
        private LogService _logService = null!;

        [SetUp]
        public void SetUp()
        {
            _logService = new LogService();
        }

        [TearDown]
        public void TearDown()
        {
            _logService.Dispose();
        }

        [Test]
        public void Add_EntryIsSaved()
        {
            // Arrange
            var entry = new LogEntry(DateTime.UtcNow, LogLevel.Information, "Test", "Hello");

            // Act
            _logService.Add(entry);

            // Assert
            Assert.That(_logService.Entries, Does.Contain(entry));
        }

        [Test]
        public void Add_OnLogIsCalled()
        {
            // Arrange
            LogEntry? receivedEntry = null;

            _logService.OnLog += e => receivedEntry = e;

            var entry = new LogEntry(DateTime.UtcNow, LogLevel.Warning, "Test", "Watch out");

            // Act
            _logService.Add(entry);

            // Assert
            Assert.That(receivedEntry, Is.EqualTo(entry));
        }

        [Test]
        public void Add_MoreThanMaxEntries_OldestIsRemoved()
        {
            // Arrange
            for (int i = 0; i < LogService.MaxEntries; i++)
            {
                _logService.Add(new LogEntry(DateTime.UtcNow, LogLevel.Information, "Test", $"Entry {i}"));
            }

            // Act
            _logService.Add(new LogEntry(DateTime.UtcNow, LogLevel.Information, "Test", "Newest"));

            // Assert
            Assert.That(_logService.Entries.Count, Is.EqualTo(LogService.MaxEntries));
            Assert.That(_logService.Entries[0].Message, Is.EqualTo("Entry 1"));
            Assert.That(_logService.Entries[^1].Message, Is.EqualTo("Newest"));
        }

        [Test]
        public void Logger_LogInformation_IsSavedWithCategory()
        {
            // Arrange
            var logger = _logService.CreateLogger("GameManager");

            // Act
            logger.LogInformation("Game started");

            // Assert
            var entry = _logService.Entries[0];
            Assert.That(entry.Message, Is.EqualTo("Game started"));
            Assert.That(entry.Category, Is.EqualTo("GameManager"));
            Assert.That(entry.Level, Is.EqualTo(LogLevel.Information));
        }

        [Test]
        public void Logger_LogError_ExceptionMessageIsAdded()
        {
            // Arrange
            var logger = _logService.CreateLogger("GameManager");

            // Act
            logger.LogError(new Exception("Broker is down"), "Could not send");

            // Assert
            Assert.That(_logService.Entries[0].Message, Does.Contain("Broker is down"));
        }

        [Test]
        public void Logger_IsEnabled_NoneIsTheOnlyLevelTurnedOff()
        {
            // Arrange
            var logger = _logService.CreateLogger("GameManager");

            // Act & Assert
            Assert.That(logger.IsEnabled(LogLevel.Information), Is.True);
            Assert.That(logger.IsEnabled(LogLevel.None), Is.False);
        }
    }
}
