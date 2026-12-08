using Bunit;
using Domain;
using RedLightGreenLight.Components.Game;

namespace Tests
{
    // Renders the Blazor components and checks the HTML they show
    public class ComponentTests
    {
        private BunitContext _context = null!;

        [SetUp]
        public void SetUp()
        {
            _context = new BunitContext();
        }

        [TearDown]
        public void TearDown()
        {
            _context.Dispose();
        }

        [Test]
        public void PlayerList_ShowsPlayerNames()
        {
            // Arrange
            var players = new List<PlayerDto>
            {
                new PlayerDto("device-1", "Sneaky Potato", PlayerState.Waiting),
                new PlayerDto("device-2", "Wobbly Penguin", PlayerState.Ready)
            };

            // Act
            var playerList = _context.Render<PlayerList>(parameters => parameters
                .Add(p => p.Players, players)
                .Add(p => p.MaxPlayers, 5));

            // Assert
            Assert.That(playerList.Markup, Does.Contain("Sneaky Potato"));
            Assert.That(playerList.Markup, Does.Contain("Wobbly Penguin"));
        }

        [Test]
        public void PlayerList_ShowsPlayerCount()
        {
            // Arrange
            var players = new List<PlayerDto>
            {
                new PlayerDto("device-1", "Sneaky Potato", PlayerState.Waiting)
            };

            // Act
            var playerList = _context.Render<PlayerList>(parameters => parameters
                .Add(p => p.Players, players)
                .Add(p => p.MaxPlayers, 5));

            // Assert
            Assert.That(playerList.Find(".count").TextContent, Is.EqualTo("1 / 5"));
        }

        [Test]
        public void PlayerList_NoPlayers_ShowsWaitingText()
        {
            // Act
            var playerList = _context.Render<PlayerList>(parameters => parameters
                .Add(p => p.Players, new List<PlayerDto>())
                .Add(p => p.MaxPlayers, 5));

            // Assert
            Assert.That(playerList.Markup, Does.Contain("Waiting for players to join"));
        }

        [Test]
        public void Overview_ShowsOneDotPerPlayer()
        {
            // Arrange
            var players = new List<PlayerDto>
            {
                new PlayerDto("device-1", "Sneaky Potato", PlayerState.Playing),
                new PlayerDto("device-2", "Wobbly Penguin", PlayerState.Playing)
            };

            // Act
            var overview = _context.Render<Overview>(parameters => parameters
                .Add(p => p.Players, players));

            // Assert
            Assert.That(overview.FindAll(".dot").Count, Is.EqualTo(2));
        }

        [Test]
        public void Overview_SpectatorsAreNotShown()
        {
            // Arrange
            var players = new List<PlayerDto>
            {
                new PlayerDto("device-1", "Sneaky Potato", PlayerState.Playing),
                new PlayerDto("device-2", "Wobbly Penguin", PlayerState.Spectating)
            };

            // Act
            var overview = _context.Render<Overview>(parameters => parameters
                .Add(p => p.Players, players));

            // Assert
            Assert.That(overview.FindAll(".dot").Count, Is.EqualTo(1));
            Assert.That(overview.Markup, Does.Not.Contain("Wobbly Penguin"));
        }

        [Test]
        public void Overview_PlayerWon_ShowsWinnerBanner()
        {
            // Arrange
            var players = new List<PlayerDto>
            {
                new PlayerDto("device-1", "Sneaky Potato", PlayerState.Won)
            };

            // Act
            var overview = _context.Render<Overview>(parameters => parameters
                .Add(p => p.Players, players));

            // Assert
            Assert.That(overview.Find(".winner-banner").TextContent, Does.Contain("Sneaky Potato wins!"));
        }
    }
}
