using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NFLPredictions.Data;
using NFLPredictions.Models;

namespace NFLPredictions.Controllers.Api
{
    [ApiController]
    [Route("api/games")]
    public class GamesApiController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public GamesApiController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Read all games, including the names of their two teams.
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

        // Read one game by its database ID.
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

        // Create a game after confirming both teams exist.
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

        // Update a game's details and its home or away team.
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

        // Delete a game. Its prediction records are deleted by the configured cascade rule.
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

        // Return upcoming games, optionally filtered by one team.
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

        // Check that the home and away teams are different and both exist.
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

        // Copy editable request fields onto a game entity.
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

        // Return game fields and team names without serializing EF navigation properties.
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

    // Fields accepted when creating or updating a game.
    public sealed class GameRequest
    {
        [Range(1, int.MaxValue)]
        public int BallDontLieId { get; set; }

        [Range(1900, 2200)]
        public int Season { get; set; }

        [Range(1, 22)]
        public int Week { get; set; }

        public DateTimeOffset Date { get; set; }

        [Required, StringLength(100)]
        public string Status { get; set; } = string.Empty;

        [Required, StringLength(50)]
        public string StatusState { get; set; } = string.Empty;

        public bool Postseason { get; set; }

        [Range(0, 100)]
        public int? HomeTeamScore { get; set; }

        [Range(0, 100)]
        public int? AwayTeamScore { get; set; }

        [Range(1, int.MaxValue)]
        public int HomeTeamId { get; set; }

        [Range(1, int.MaxValue)]
        public int AwayTeamId { get; set; }
    }

    // Fields returned by the game API.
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
