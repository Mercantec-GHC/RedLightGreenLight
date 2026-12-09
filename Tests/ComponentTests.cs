using Bunit;
using Domain;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using RedLightGreenLight.Components.Game;
using RedLightGreenLight.Services;

namespace Tests
{
    // Renders the Blazor components and checks the HTML they show
    public class ComponentTests
    {
        private BunitContext _context = null!;
        private FakeWebSocketService _webSocketService = null!;
        private GameManager _gameManager = null!;

        [SetUp]
        public void SetUp()
        {
            _context = new BunitContext();

            _webSocketService = new FakeWebSocketService();

            _gameManager = new GameManager(_webSocketService, NullLogger<GameManager>.Instance, Mocks.CreatePlayerService().Object, Mocks.CreateRoundResultService().Object);

            // The player list uses the game manager to rename players
            _context.Services.AddSingleton(_gameManager);
        }

        [TearDown]
        public async Task TearDown()
        {
            _context.Dispose();

            await _webSocketService.DisposeAsync();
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
        public async Task PlayerList_ClickPencil_ShowsTheNameInATextBox()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");

            var playerList = _context.Render<PlayerList>(parameters => parameters
                .Add(p => p.Players, _gameManager.Players));

            // Act
            playerList.Find(".edit-name").Click();

            // Assert
            Assert.That(playerList.Find(".rename-form input").GetAttribute("value"), Is.EqualTo(_gameManager.Players[0].Name));
        }

        [Test]
        public async Task PlayerList_SaveNewName_PlayerIsRenamed()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");

            var playerList = _context.Render<PlayerList>(parameters => parameters
                .Add(p => p.Players, _gameManager.Players));

            playerList.Find(".edit-name").Click();

            // Act
            playerList.Find(".rename-form input").Input("Speedy Snail");
            playerList.Find(".rename-form").Submit();

            // Assert
            Assert.That(_gameManager.Players[0].Name, Is.EqualTo("Speedy Snail"));
            Assert.That(playerList.FindAll(".rename-form"), Is.Empty);
            Assert.That(playerList.Find(".player-name").TextContent, Is.EqualTo("Speedy Snail"));
        }

        [Test]
        public async Task PlayerList_SaveEmptyName_ShowsError()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");

            var playerList = _context.Render<PlayerList>(parameters => parameters
                .Add(p => p.Players, _gameManager.Players));

            playerList.Find(".edit-name").Click();

            // Act
            playerList.Find(".rename-form input").Input("");
            playerList.Find(".rename-form").Submit();

            // Assert
            Assert.That(playerList.Find(".rename-error").TextContent, Does.Contain("can't be empty"));
        }

        [Test]
        public async Task PlayerList_ClickDice_GetsANameThatIsNotInUse()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");
            await _gameManager.AddPlayer("device-2");
            var otherName = _gameManager.Players.First(p => p.Id == "device-2").Name;

            var playerList = _context.Render<PlayerList>(parameters => parameters
                .Add(p => p.Players, _gameManager.Players));

            playerList.FindAll(".edit-name")[0].Click();
            playerList.Find(".rename-form input").Input("");

            // Act
            playerList.Find(".rename-form button[title='Random name']").Click();

            // Assert
            var newName = playerList.Find(".rename-form input").GetAttribute("value");
            Assert.That(newName, Is.Not.Empty);
            Assert.That(newName, Is.Not.EqualTo(otherName));
        }

        [Test]
        public async Task PlayerList_ClickCancel_NameIsNotChanged()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");
            var oldName = _gameManager.Players[0].Name;

            var playerList = _context.Render<PlayerList>(parameters => parameters
                .Add(p => p.Players, _gameManager.Players));

            playerList.Find(".edit-name").Click();
            playerList.Find(".rename-form input").Input("Speedy Snail");

            // Act
            playerList.Find(".rename-form button[title=Cancel]").Click();

            // Assert
            Assert.That(_gameManager.Players[0].Name, Is.EqualTo(oldName));
            Assert.That(playerList.FindAll(".rename-form"), Is.Empty);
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

        [Test]
        public void Leaderboard_ShowsPlayersAndTheirStatsInThePopover()
        {
            // Arrange
            var roundResultService = Mocks.CreateRoundResultService();
            roundResultService.Setup(s => s.GetPlayerStatsAsync()).ReturnsAsync(new List<PlayerStats>
            {
                new PlayerStats { PlayerId = "device-1", Name = "Sneaky Potato", Wins = 3, Rival = "Wobbly Penguin" }
            });
            _context.Services.AddSingleton(roundResultService.Object);

            // Act
            var leaderboard = _context.Render<Leaderboard>();

            // Assert
            Assert.That(leaderboard.Find(".leaderboard-list .player-name").TextContent, Is.EqualTo("Sneaky Potato"));
            Assert.That(leaderboard.Find(".player-popover").TextContent, Does.Contain("Wobbly Penguin"));
        }
    }
}
