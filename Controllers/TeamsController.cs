
using Microsoft.AspNetCore.Mvc;
using NFLPredictions.Services;

namespace NFLPredictions.Controllers
{
    public class TeamsController : Controller
    {
        private readonly TeamStatisticsService _statisticsService;

        public TeamsController(TeamStatisticsService statisticsService)
        {
            _statisticsService = statisticsService;
        }

        // Displays statistics for all NFL teams.
        public async Task<IActionResult> Index()
        {
            var statistics =
                await _statisticsService.GetAllTeamStatisticsAsync();

            return View(statistics);
        }

        // Displays the team comparison page.
        public async Task<IActionResult> Compare(int? team1, int? team2)
        {
            var statistics =
                await _statisticsService.GetAllTeamStatisticsAsync();

            if (team1 == null || team2 == null)
            {
                return View(statistics);
            }

            if (team1 == team2)
            {
                ModelState.AddModelError("", "Please select two different teams.");
                return View(statistics);
            }

            var selectedTeams = statistics
                .Where(t => t.TeamId == team1 || t.TeamId == team2)
                .ToList();

            if (selectedTeams.Count != 2)
            {
                return NotFound();
            }

            return View("ComparisonResults", selectedTeams);
        }
    }
}
