using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NFLPredictions.Data;
using NFLPredictions.Models;
using NFLPredictions.Services;

namespace NFLPredictions.Controllers.Api
{
    /// <summary>Serves the team directory, team statistics, and comparisons.</summary>
    [ApiController]
    [Route("api/teams")]
    public class TeamsApiController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly TeamStatisticsService _statisticsService;

        /// <summary>Uses the team database and statistics service for API requests.</summary>
        /// <param name="context">The database context used by this component.</param>
        /// <param name="statisticsService">The service that calculates team statistics.</param>
        public TeamsApiController(
            ApplicationDbContext context,
            TeamStatisticsService statisticsService)
        {
            _context = context;
            _statisticsService = statisticsService;
        }

        /// <summary>Read all teams for the teams management page.</summary>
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

        /// <summary>Read one team by its database ID.</summary>
        /// <param name="id">The team's database ID.</param>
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

        /// <summary>Adds a team from the request fields.</summary>
        /// <param name="request">The external ID and team details submitted in the request.</param>
        [Authorize(Roles = ApplicationRoles.Admin)]
        [ValidateAntiForgeryToken]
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

        /// <summary>Update an existing team's editable information.</summary>
        /// <param name="id">The team's database ID.</param>
        /// <param name="request">The external ID and team details submitted in the request.</param>
        [Authorize(Roles = ApplicationRoles.Admin)]
        [ValidateAntiForgeryToken]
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

        /// <summary>Deletes a team when no restricted records refer to it.</summary>
        /// <param name="id">The team's database ID.</param>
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

            var teamIsUsedByComparison = await _context.SavedTeamComparisons.AnyAsync(comparison =>
                comparison.FirstTeamId == id || comparison.SecondTeamId == id);
            if (teamIsUsedByComparison)
            {
                return Conflict("This team is used by a saved comparison and cannot be deleted.");
            }

            _context.Teams.Remove(team);
            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                return NotFound();
            }
            catch (DbUpdateException)
            {
                return Conflict("This team could not be deleted. Check whether it is used by a game or saved comparison.");
            }

            return NoContent();
        }

        /// <summary>Returns statistics for all teams.</summary>
        [HttpGet("statistics")]
        public async Task<IActionResult> GetStatistics()
        {
            var statistics =
                await _statisticsService.GetAllTeamStatisticsAsync();

            return Ok(statistics);
        }

        /// <summary>Returns the current statistics for two different teams.</summary>
        /// <param name="team1">The first selected team's database ID.</param>
        /// <param name="team2">The second selected team's database ID.</param>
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

        /// <summary>Return only team fields, avoiding the related games collections.</summary>
        /// <param name="team">The team being returned or measured.</param>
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

    /// <summary>Fields accepted when creating or updating a team.</summary>
    public sealed class TeamRequest
    {
        /// <summary>The ID assigned by BALLDONTLIE.</summary>
        [Range(1, int.MaxValue)]
        public int BallDontLieId { get; set; }

        /// <summary>The team's full name.</summary>
        [Required]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        /// <summary>The team's short code.</summary>
        [StringLength(10)]
        public string Abbreviation { get; set; } = string.Empty;

        /// <summary>The city or region the team represents.</summary>
        [StringLength(100)]
        public string Location { get; set; } = string.Empty;

        /// <summary>The team's conference.</summary>
        [StringLength(30)]
        public string Conference { get; set; } = string.Empty;

        /// <summary>The team's division.</summary>
        [StringLength(30)]
        public string Division { get; set; } = string.Empty;
    }

    /// <summary>Fields returned by the team API.</summary>
    /// <param name="Id">The database ID.</param>
    /// <param name="BallDontLieId">The ID assigned by BALLDONTLIE.</param>
    /// <param name="Name">The team's full name.</param>
    /// <param name="Abbreviation">The team's short code.</param>
    /// <param name="Location">The city or region the team represents.</param>
    /// <param name="Conference">The team's conference.</param>
    /// <param name="Division">The team's division.</param>
    public sealed record TeamResponse(
        int Id,
        int BallDontLieId,
        string Name,
        string Abbreviation,
        string Location,
        string Conference,
        string Division);
}
