using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NFLPredictions.Data;
using NFLPredictions.Models;

namespace NFLPredictions.Controllers.Api
{
    /// <summary>Reads the schedule and manages game records through the API.</summary>
    [ApiController]
    [Route("api/games")]
    public class GamesApiController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        /// <summary>Uses the game database for API requests.</summary>
        /// <param name="context">The database context used by this component.</param>
        public GamesApiController(ApplicationDbContext context)
        {
            _context = context;
        }

        /// <summary>Lists games and both team names using the requested filters and sort order.</summary>
        /// <param name="filters">The requested game filters.</param>
        /// <param name="sort">The selected sort column and direction, or the column alone when direction is supplied separately.</param>
        /// <param name="descending">Whether to sort from highest to lowest.</param>
        [HttpGet]
        public async Task<ActionResult<IEnumerable<GameResponse>>> GetAll(
            [FromQuery] GameFilters filters, GameSortColumn sort = GameSortColumn.Date, bool descending = false)
        {
            var games = await _context.Games
                .AsNoTracking()
                .Include(game => game.HomeTeam)
                .Include(game => game.AwayTeam)
                .FilterMatchups(filters)
                .FilterPeriod(filters.Period, DateTimeOffset.UtcNow)
                .OrderGames(new GameSort(sort, descending))
                .ToListAsync();

            return Ok(games.Select(ToResponse));
        }

        /// <summary>Read one game by its database ID.</summary>
        /// <param name="id">The game's database ID.</param>
        [HttpGet("{id:int}")]
        public async Task<ActionResult<GameResponse>> GetById(int id)
        {
            var game = await _context.Games
                .AsNoTracking()
                .Include(game => game.HomeTeam)
                .Include(game => game.AwayTeam)
                .FirstOrDefaultAsync(game => game.Id == id);

            if (game == null)
            {
                return NotFound();
            }

            return Ok(ToResponse(game));
        }

        /// <summary>Create a game after confirming both teams exist.</summary>
        /// <param name="request">The game fields submitted in the request.</param>
        [HttpPost]
        public async Task<ActionResult<GameResponse>> Create(GameRequest request)
        {
            var teamError = await ValidateTeams(request.HomeTeamId, request.AwayTeamId);
            if (teamError != null)
            {
                return teamError;
            }

            var externalIdExists = await _context.Games
                .AnyAsync(game => game.BallDontLieId == request.BallDontLieId);

            if (externalIdExists)
            {
                return Conflict("A game with that external ID already exists.");
            }

            var game = new NflGame();
            ApplyRequest(game, request);

            _context.Games.Add(game);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict("The game could not be saved. Check its team IDs and external ID.");
            }

            var savedGame = await _context.Games
                .AsNoTracking()
                .Include(item => item.HomeTeam)
                .Include(item => item.AwayTeam)
                .FirstAsync(item => item.Id == game.Id);

            return CreatedAtAction(
                nameof(GetById),
                new { id = game.Id },
                ToResponse(savedGame));
        }

        /// <summary>Update a game's details and its home or away team.</summary>
        /// <param name="id">The game's database ID.</param>
        /// <param name="request">The game fields submitted in the request.</param>
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, GameRequest request)
        {
            var game = await _context.Games.FindAsync(id);

            if (game == null)
            {
                return NotFound();
            }

            var teamError = await ValidateTeams(request.HomeTeamId, request.AwayTeamId);
            if (teamError != null)
            {
                return teamError;
            }

            var duplicateExternalId = await _context.Games.AnyAsync(item =>
                item.Id != id && item.BallDontLieId == request.BallDontLieId);

            if (duplicateExternalId)
            {
                return Conflict("Another game already has that external ID.");
            }

            ApplyRequest(game, request);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict("The game could not be saved. Check its team IDs and external ID.");
            }

            return NoContent();
        }

        /// <summary>Delete a game. Its prediction records are deleted by the configured cascade rule.</summary>
        /// <param name="id">The game's database ID.</param>
        [Authorize(Roles = ApplicationRoles.Admin)]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var game = await _context.Games.FindAsync(id);

            if (game == null)
            {
                return NotFound();
            }

            _context.Games.Remove(game);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        /// <summary>Return upcoming games, optionally filtered by one team.</summary>
        /// <param name="teamId">The database ID of the selected team.</param>
        [HttpGet("upcoming")]
        public async Task<IActionResult> GetUpcomingGames([FromQuery] int? teamId)
        {
            var query = _context.Games
                .AsNoTracking()
                .Include(game => game.HomeTeam)
                .Include(game => game.AwayTeam)
                .Where(game => game.StatusState.ToLower() != "final"
                    && game.HomeTeamScore == null
                    && game.AwayTeamScore == null);

            if (teamId.HasValue)
            {
                query = query.Where(game =>
                    game.HomeTeamId == teamId.Value ||
                    game.AwayTeamId == teamId.Value);
            }

            var games = await query
                .OrderBy(game => game.Date)
                .Select(game => new
                {
                    game.Id,
                    game.Date,
                    game.Week,
                    game.Season,
                    game.Status,
                    HomeTeam = game.HomeTeam.Name,
                    AwayTeam = game.AwayTeam.Name
                })
                .ToListAsync();

            return Ok(games);
        }

        /// <summary>Check that the home and away teams are different and both exist.</summary>
        /// <param name="homeTeamId">The home team's database ID.</param>
        /// <param name="awayTeamId">The visiting team's database ID.</param>
        private async Task<ConflictObjectResult?> ValidateTeams(int homeTeamId, int awayTeamId)
        {
            if (homeTeamId == awayTeamId)
            {
                return Conflict("A team cannot play itself.");
            }

            var matchingTeams = await _context.Teams
                .CountAsync(team => team.Id == homeTeamId || team.Id == awayTeamId);

            if (matchingTeams != 2)
            {
                return Conflict("Select existing home and away teams.");
            }

            return null;
        }

        /// <summary>Copy editable request fields onto a game entity.</summary>
        /// <param name="game">The game being read, validated, or updated.</param>
        /// <param name="request">The game fields submitted in the request.</param>
        private static void ApplyRequest(NflGame game, GameRequest request)
        {
            game.BallDontLieId = request.BallDontLieId;
            game.Season = request.Season;
            game.Week = request.Week;
            game.Date = request.Date;
            game.Status = request.Status.Trim();
            game.StatusState = request.StatusState.Trim();
            game.Postseason = request.Postseason;
            game.HomeTeamScore = request.HomeTeamScore;
            game.AwayTeamScore = request.AwayTeamScore;
            game.HomeTeamId = request.HomeTeamId;
            game.AwayTeamId = request.AwayTeamId;
        }

        /// <summary>Return game fields and team names without serializing EF navigation properties.</summary>
        /// <param name="game">The game being read, validated, or updated.</param>
        private static GameResponse ToResponse(NflGame game)
        {
            return new GameResponse(
                game.Id,
                game.BallDontLieId,
                game.Season,
                game.Week,
                game.Date,
                game.Status,
                game.StatusState,
                game.Postseason,
                game.HomeTeamScore,
                game.AwayTeamScore,
                game.HomeTeamId,
                game.HomeTeam.Name,
                game.AwayTeamId,
                game.AwayTeam.Name);
        }
    }

    /// <summary>Fields accepted when creating or updating a game.</summary>
    public sealed class GameRequest
    {
        /// <summary>The ID assigned by BALLDONTLIE.</summary>
        [Range(1, int.MaxValue)]
        public int BallDontLieId { get; set; }

        /// <summary>The year in which the NFL season began.</summary>
        [Range(1900, 2200)]
        public int Season { get; set; }

        /// <summary>The NFL week number.</summary>
        [Range(1, 22)]
        public int Week { get; set; }

        /// <summary>The scheduled kickoff time.</summary>
        public DateTimeOffset Date { get; set; }

        /// <summary>The status text shown to users.</summary>
        [Required, StringLength(100)]
        public string Status { get; set; } = string.Empty;

        /// <summary>The short game state used to identify finished games.</summary>
        [Required, StringLength(50)]
        public string StatusState { get; set; } = string.Empty;

        /// <summary>Whether the game is part of the playoffs.</summary>
        public bool Postseason { get; set; }

        /// <summary>The recorded home score, if available.</summary>
        [Range(0, 100)]
        public int? HomeTeamScore { get; set; }

        /// <summary>The recorded away score, if available.</summary>
        [Range(0, 100)]
        public int? AwayTeamScore { get; set; }

        /// <summary>The home team's database ID.</summary>
        [Range(1, int.MaxValue)]
        public int HomeTeamId { get; set; }

        /// <summary>The visiting team's database ID.</summary>
        [Range(1, int.MaxValue)]
        public int AwayTeamId { get; set; }
    }

    /// <summary>Fields returned by the game API.</summary>
    /// <param name="Id">The database ID.</param>
    /// <param name="BallDontLieId">The ID assigned by BALLDONTLIE.</param>
    /// <param name="Season">The year in which the NFL season began.</param>
    /// <param name="Week">The NFL week number.</param>
    /// <param name="Date">The scheduled kickoff time.</param>
    /// <param name="Status">The status text shown to users.</param>
    /// <param name="StatusState">The short game state used to identify finished games.</param>
    /// <param name="Postseason">Whether the game is part of the playoffs.</param>
    /// <param name="HomeTeamScore">The recorded home score, if available.</param>
    /// <param name="AwayTeamScore">The recorded away score, if available.</param>
    /// <param name="HomeTeamId">The home team's database ID.</param>
    /// <param name="HomeTeam">The team playing at home.</param>
    /// <param name="AwayTeamId">The visiting team's database ID.</param>
    /// <param name="AwayTeam">The visiting team.</param>
    public sealed record GameResponse(
        int Id,
        int BallDontLieId,
        int Season,
        int Week,
        DateTimeOffset Date,
        string Status,
        string StatusState,
        bool Postseason,
        int? HomeTeamScore,
        int? AwayTeamScore,
        int HomeTeamId,
        string HomeTeam,
        int AwayTeamId,
        string AwayTeam);
}
