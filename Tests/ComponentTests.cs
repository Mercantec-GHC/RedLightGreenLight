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
        private List<Player> _savedPlayers = null!;

        [SetUp]
        public void SetUp()
        {
            _context = new BunitContext();

            _webSocketService = new FakeWebSocketService();

            _savedPlayers = new List<Player>();

            var playerService = Mocks.CreatePlayerService(_savedPlayers).Object;

            _gameManager = new GameManager(_webSocketService, NullLogger<GameManager>.Instance, playerService, Mocks.CreateRoundResultService().Object);

            _context.Services.AddSingleton(_gameManager);
            _context.Services.AddSingleton(playerService);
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
                new PlayerDto("Sneaky Potato", "device-1", PlayerState.Waiting),
                new PlayerDto("Wobbly Penguin", "device-2", PlayerState.Ready)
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
                new PlayerDto("Sneaky Potato", "device-1", PlayerState.Waiting)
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
        public async Task PlayerList_ClickSwap_ShowsThePlayerPicker()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");

            var playerList = _context.Render<PlayerList>(parameters => parameters
                .Add(p => p.Players, _gameManager.Players));

            // Act
            playerList.Find(".swap-player").Click();

            // Assert
            Assert.That(playerList.FindAll(".picker-player"), Has.Count.EqualTo(1));
        }

        [Test]
        public async Task PlayerList_GameIsRunning_HasNoSwapButton()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");
            _gameManager.State = GameState.GreenLight;

            // Act
            var playerList = _context.Render<PlayerList>(parameters => parameters
                .Add(p => p.Players, _gameManager.Players));

            // Assert
            Assert.That(playerList.FindAll(".swap-player"), Is.Empty);
        }

        [Test]
        public async Task PlayerPicker_MarksCurrentAndTakenPlayers()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");
            await _gameManager.AddPlayer("device-2");
            _savedPlayers.Add(new Player(10, "Sneaky Potato"));

            // Act
            var picker = RenderPicker("device-1");

            // Assert
            Assert.That(picker.FindAll(".picker-player"), Has.Count.EqualTo(3));
            Assert.That(picker.FindAll(".picker-player.current"), Has.Count.EqualTo(1));
            Assert.That(picker.Find(".picker-player.taken .state-taken").TextContent, Is.EqualTo("In use"));
        }

        [Test]
        public async Task PlayerPicker_TakenPlayer_CantBeRenamed()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");
            await _gameManager.AddPlayer("device-2");

            // Act
            var picker = RenderPicker("device-1");

            // Assert
            Assert.That(picker.Find(".picker-player.current").QuerySelector(".edit-name"), Is.Not.Null);
            Assert.That(picker.Find(".picker-player.taken").QuerySelector(".edit-name"), Is.Null);
        }

        [Test]
        public async Task PlayerPicker_ShowsWhenThePlayerLastPlayed()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");
            _savedPlayers.Add(new Player(10, "Sneaky Potato", null, DateTimeOffset.UtcNow.AddDays(-3)));
            _savedPlayers.Add(new Player(11, "Wobbly Penguin"));

            // Act
            var picker = RenderPicker("device-1");

            // Assert
            Assert.That(picker.Markup, Does.Contain("Played 3 days ago"));
            Assert.That(picker.Markup, Does.Contain("Never played"));
        }

        [Test]
        public async Task PlayerPicker_ClickFreePlayer_DeviceSwapsPlayer()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");
            _savedPlayers.Add(new Player(10, "Sneaky Potato"));

            var picker = RenderPicker("device-1");

            // Act
            picker.FindAll(".picker-player").First(p => p.TextContent.Contains("Sneaky Potato")).Click();

            // Assert
            Assert.That(_gameManager.Players[0].Name, Is.EqualTo("Sneaky Potato"));
        }

        [Test]
        public async Task PlayerPicker_SaveNewName_PlayerIsRenamed()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");

            var picker = RenderPicker("device-1");

            picker.Find(".edit-name").Click();

            // Act
            picker.Find(".rename-form input").Input("Speedy Snail");
            picker.Find(".rename-form").Submit();

            // Assert
            Assert.That(_gameManager.Players[0].Name, Is.EqualTo("Speedy Snail"));
            Assert.That(picker.FindAll(".rename-form"), Is.Empty);
            Assert.That(picker.Find(".player-name").TextContent, Is.EqualTo("Speedy Snail"));
        }

        [Test]
        public async Task PlayerPicker_SaveEmptyName_ShowsError()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");

            var picker = RenderPicker("device-1");

            picker.Find(".edit-name").Click();

            // Act
            picker.Find(".rename-form input").Input("");
            picker.Find(".rename-form").Submit();

            // Assert
            Assert.That(picker.Find(".rename-error").TextContent, Does.Contain("can't be empty"));
        }

        [Test]
        public async Task PlayerPicker_ClickDice_GetsANameThatIsNotSaved()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");
            _savedPlayers.Add(new Player(10, "Sneaky Potato"));

            var picker = RenderPicker("device-1");

            picker.Find(".picker-player.current .edit-name").Click();
            picker.Find(".rename-form input").Input("");

            // Act
            picker.Find(".rename-form button[title='Random name']").Click();

            // Assert
            var newName = picker.Find(".rename-form input").GetAttribute("value");
            Assert.That(newName, Is.Not.Empty);
            Assert.That(newName, Is.Not.EqualTo("Sneaky Potato"));
        }

        [Test]
        public async Task PlayerPicker_ClickCancel_NameIsNotChanged()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");
            var oldName = _gameManager.Players[0].Name;

            var picker = RenderPicker("device-1");

            picker.Find(".edit-name").Click();
            picker.Find(".rename-form input").Input("Speedy Snail");

            // Act
            picker.Find(".rename-form button[title=Cancel]").Click();

            // Assert
            Assert.That(_gameManager.Players[0].Name, Is.EqualTo(oldName));
            Assert.That(picker.FindAll(".rename-form"), Is.Empty);
        }

        [Test]
        public async Task PlayerPicker_CreatePlayer_PlayerIsAddedToTheList()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");

            var picker = RenderPicker("device-1");

            picker.Find(".new-player").Click();

            // Act
            picker.Find(".create-form input").Input("Speedy Snail");
            picker.Find(".create-form").Submit();

            // Assert
            Assert.That(_savedPlayers.Select(p => p.Name), Does.Contain("Speedy Snail"));
            Assert.That(picker.Find(".picker-player .player-name").TextContent, Is.EqualTo("Speedy Snail"));
            Assert.That(picker.FindAll(".create-form"), Is.Empty);
        }

        [Test]
        public async Task PlayerPicker_CreatePlayerWithNameInUse_ShowsError()
        {
            // Arrange
            await _gameManager.AddPlayer("device-1");
            _savedPlayers.Add(new Player(10, "Sneaky Potato"));

            var picker = RenderPicker("device-1");

            picker.Find(".new-player").Click();

            // Act
            picker.Find(".create-form input").Input("sneaky potato");
            picker.Find(".create-form").Submit();

            // Assert
            Assert.That(picker.Find(".rename-error").TextContent, Does.Contain("already in use"));
            Assert.That(_savedPlayers, Has.Count.EqualTo(2));
        }

        private IRenderedComponent<PlayerPicker> RenderPicker(string deviceId)
        {
            var device = _gameManager.Players.First(p => p.DeviceId == deviceId);

            return _context.Render<PlayerPicker>(parameters => parameters
                .Add(p => p.Device, device));
        }
        [Test]
        public void Overview_ShowsOneDotPerPlayer()
        {
            // Arrange
            var players = new List<PlayerDto>
            {
                new PlayerDto("Sneaky Potato", "device-1", PlayerState.Playing),
                new PlayerDto("Wobbly Penguin", "device-2", PlayerState.Playing)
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
                new PlayerDto("Sneaky Potato", "device-1", PlayerState.Playing),
                new PlayerDto("Wobbly Penguin", "device-2", PlayerState.Spectating)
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
                new PlayerDto("Sneaky Potato", "device-1", PlayerState.Won)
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
                new PlayerStats { PlayerId = 1, Name = "Sneaky Potato", Wins = 3, Rival = "Wobbly Penguin" }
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
