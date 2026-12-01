using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NFLPredictions.Data;
using NFLPredictions.Models;
using NFLPredictions.Services;

namespace NFLPredictions.Controllers.Api
{
    [ApiController]
    [Route("api/teams")]
    public class TeamsApiController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly TeamStatisticsService _statisticsService;

        public TeamsApiController(
            ApplicationDbContext context,
            TeamStatisticsService statisticsService)
        {
            _context = context;
            _statisticsService = statisticsService;
        }

        // Read all teams for the teams management page.
        [HttpGet]
        public async Task<ActionResult<IEnumerable<TeamResponse>>> GetAll()
        {
            var teams = await _context.Teams
                .AsNoTracking()
                .OrderBy(team => team.Name)
                .Select(team => ToResponse(team))
                .ToListAsync();

            return Ok(teams);
        }

        // Read one team by its database ID.
        [HttpGet("{id:int}")]
        public async Task<ActionResult<TeamResponse>> GetById(int id)
        {
            var team = await _context.Teams
                .AsNoTracking()
                .FirstOrDefaultAsync(team => team.Id == id);

            if (team == null)
            {
                return NotFound();
            }

            return Ok(ToResponse(team));
        }

        // Create a team from the submitted form data.
        [HttpPost]
        public async Task<ActionResult<TeamResponse>> Create(TeamRequest request)
        {
            var team = new Team
            {
                BallDontLieId = request.BallDontLieId,
                Name = request.Name.Trim(),
                Abbreviation = request.Abbreviation.Trim(),
                Location = request.Location.Trim(),
                Conference = request.Conference.Trim(),
                Division = request.Division.Trim()
            };

            _context.Teams.Add(team);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict("A team with that external ID may already exist.");
            }

            return CreatedAtAction(
                nameof(GetById),
                new { id = team.Id },
                ToResponse(team));
        }

        // Update an existing team's editable information.
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, TeamRequest request)
        {
            var team = await _context.Teams.FindAsync(id);

            if (team == null)
            {
                return NotFound();
            }

            team.BallDontLieId = request.BallDontLieId;
            team.Name = request.Name.Trim();
            team.Abbreviation = request.Abbreviation.Trim();
            team.Location = request.Location.Trim();
            team.Conference = request.Conference.Trim();
            team.Division = request.Division.Trim();

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict("A team with that external ID may already exist.");
            }

            return NoContent();
        }

        // Keep teams that are referenced by games from being deleted.
        [Authorize(Roles = ApplicationRoles.Admin)]
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var team = await _context.Teams.FindAsync(id);

            if (team == null)
            {
                return NotFound();
            }

            var teamIsUsedByGame = await _context.Games.AnyAsync(game =>
                game.HomeTeamId == id || game.AwayTeamId == id);

            if (teamIsUsedByGame)
            {
                return Conflict(
                    "This team is used by a game and cannot be deleted.");
            }

            _context.Teams.Remove(team);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        // Existing endpoint used by the team statistics page.
        [HttpGet("statistics")]
        public async Task<IActionResult> GetStatistics()
        {
            var statistics =
                await _statisticsService.GetAllTeamStatisticsAsync();

            return Ok(statistics);
        }

        // Existing endpoint used by the team comparison page.
        [HttpGet("compare")]
        public async Task<IActionResult> CompareTeams(
            [FromQuery] int team1,
            [FromQuery] int team2)
        {
            if (team1 == team2)
            {
                return BadRequest("Please select two different teams.");
            }

            var statistics =
                await _statisticsService.GetAllTeamStatisticsAsync();

            var selectedTeams = statistics
                .Where(team => team.TeamId == team1 || team.TeamId == team2)
                .ToList();

            if (selectedTeams.Count != 2)
            {
                return NotFound("One or both teams could not be found.");
            }

            return Ok(selectedTeams);
        }

        // Return only team fields, avoiding the related games collections.
        private static TeamResponse ToResponse(Team team)
        {
            return new TeamResponse(
                team.Id,
                team.BallDontLieId,
                team.Name,
                team.Abbreviation,
                team.Location,
                team.Conference,
                team.Division);
        }
    }

    // Fields accepted when creating or updating a team.
    public sealed class TeamRequest
    {
        [Range(1, int.MaxValue)]
        public int BallDontLieId { get; set; }

        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [StringLength(10)]
        public string Abbreviation { get; set; } = string.Empty;

        [StringLength(100)]
        public string Location { get; set; } = string.Empty;

        [StringLength(30)]
        public string Conference { get; set; } = string.Empty;

        [StringLength(30)]
        public string Division { get; set; } = string.Empty;
    }

    // Fields returned by the team API.
    public sealed record TeamResponse(
        int Id,
        int BallDontLieId,
        string Name,
        string Abbreviation,
        string Location,
        string Conference,
        string Division);
}
