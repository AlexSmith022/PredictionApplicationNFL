
using Microsoft.AspNetCore.Mvc;
using NFLPredictions.Services;

namespace NFLPredictions.Controllers.Api
{
    [ApiController]
    [Route("api/teams")]
    public class TeamsApiController : ControllerBase
    {
        private readonly TeamStatisticsService _statisticsService;

        public TeamsApiController(
            TeamStatisticsService statisticsService)
        {
            _statisticsService = statisticsService;
        }

        // Returns statistics for all NFL teams.
        [HttpGet("statistics")]
        public async Task<IActionResult> GetStatistics()
        {
            var statistics =
                await _statisticsService.GetAllTeamStatisticsAsync();

            return Ok(statistics);
        }

        // Returns statistics for two selected teams.
        [HttpGet("compare")]
        public async Task<IActionResult> CompareTeams(
            [FromQuery] int team1,
            [FromQuery] int team2)
        {
            if (team1 == team2)
            {
                return BadRequest(
                    "Please select two different teams.");
            }

            var statistics =
                await _statisticsService.GetAllTeamStatisticsAsync();

            var selectedTeams = statistics
                .Where(t => t.TeamId == team1 || t.TeamId == team2)
                .ToList();

            if (selectedTeams.Count != 2)
            {
                return NotFound("One or both teams could not be found.");
            }

            return Ok(selectedTeams);
        }
    }
}
