
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NFLPredictions.Data;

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

        // Returns upcoming games, optionally filtered by team.
        [HttpGet("upcoming")]
        public async Task<IActionResult> GetUpcomingGames(
            [FromQuery] int? teamId)
        {
            var query = _context.Games
                .Include(g => g.HomeTeam)
                .Include(g => g.AwayTeam)
                .Where(g => g.StatusState.ToLower() != "final"
                    && g.HomeTeamScore == null
                    && g.AwayTeamScore == null);

            if (teamId.HasValue)
            {
                query = query.Where(g =>
                    g.HomeTeamId == teamId.Value ||
                    g.AwayTeamId == teamId.Value);
            }

            var games = await query
                .OrderBy(g => g.Date)
                .Select(g => new
                {
                    g.Id,
                    g.Date,
                    g.Week,
                    g.Season,
                    g.Status,
                    HomeTeam = g.HomeTeam.Name,
                    AwayTeam = g.AwayTeam.Name
                })
                .ToListAsync();

            return Ok(games);
        }
    }
}
