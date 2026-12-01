using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NFLPredictions.Data;
using NFLPredictions.Models;
using NFLPredictions.Services;

namespace NFLPredictions.Controllers
{
    public class TeamsController : Controller
    {
        private readonly TeamStatisticsService _statisticsService;
        private readonly ApplicationDbContext _context;

        public TeamsController(
            TeamStatisticsService statisticsService,
            ApplicationDbContext context)
        {
            _statisticsService = statisticsService;
            _context = context;
        }

        // Displays statistics for all NFL teams.
        public async Task<IActionResult> Index()
        {
            var statistics =
                await _statisticsService.GetAllTeamStatisticsAsync();

            return View(statistics);
        }

        // Displays the team comparison form.
        // If two team IDs are provided, it displays their comparison results.
        public async Task<IActionResult> Compare(int? team1, int? team2)
        {
            var statistics =
                await _statisticsService.GetAllTeamStatisticsAsync();

            // Show the selection form when no two teams have been selected.
            if (team1 == null || team2 == null)
            {
                return View(statistics);
            }

            // A team cannot be compared with itself.
            if (team1 == team2)
            {
                ModelState.AddModelError(
                    "",
                    "Please select two different teams.");

                return View(statistics);
            }

            // Find the statistics for the two selected teams.
            var selectedTeams = statistics
                .Where(team => team.TeamId == team1 || team.TeamId == team2)
                .ToList();

            if (selectedTeams.Count != 2)
            {
                return NotFound();
            }

            return View("ComparisonResults", selectedTeams);
        }

        // Saves a comparison after the user loads it on the Compare page.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SaveComparison(
            int firstTeamId,
            int secondTeamId)
        {
            // A team cannot be compared with itself.
            if (firstTeamId == secondTeamId)
            {
                return BadRequest("Choose two different teams.");
            }

            // Confirm that both selected teams exist in the database.
            var selectedTeamIds = new[]
            {
                firstTeamId,
                secondTeamId
            };

            var existingTeamCount = await _context.Teams
                .CountAsync(team => selectedTeamIds.Contains(team.Id));

            if (existingTeamCount != 2)
            {
                return NotFound("One or both teams could not be found.");
            }

            // Create a saved comparison that refers to the selected teams.
            var comparison = new SavedTeamComparison
            {
                FirstTeamId = firstTeamId,
                SecondTeamId = secondTeamId,
                CreatedAt = DateTime.UtcNow
            };

            _context.SavedTeamComparisons.Add(comparison);
            await _context.SaveChangesAsync();

            // Open the saved comparison after it has been created.
            return RedirectToAction(
                nameof(ComparisonDetails),
                new { id = comparison.Id });
        }

        // Lists all saved comparisons, with the newest one first.
        public async Task<IActionResult> SavedComparisons()
        {
            var comparisons = await _context.SavedTeamComparisons
                .AsNoTracking()
                .Include(comparison => comparison.FirstTeam)
                .Include(comparison => comparison.SecondTeam)
                .OrderByDescending(comparison => comparison.CreatedAt)
                .ToListAsync();

            return View(comparisons);
        }

        // Displays one saved comparison and the teams' current statistics.
        public async Task<IActionResult> ComparisonDetails(int id)
        {
            var comparison = await _context.SavedTeamComparisons
                .AsNoTracking()
                .Include(saved => saved.FirstTeam)
                .Include(saved => saved.SecondTeam)
                .FirstOrDefaultAsync(saved => saved.Id == id);

            if (comparison == null)
            {
                return NotFound();
            }

            // Statistics are calculated from the current game data.
            var allStatistics =
                await _statisticsService.GetAllTeamStatisticsAsync();

            var firstTeamStatistics = allStatistics
                .FirstOrDefault(team => team.TeamId == comparison.FirstTeamId);

            var secondTeamStatistics = allStatistics
                .FirstOrDefault(team => team.TeamId == comparison.SecondTeamId);

            if (firstTeamStatistics == null || secondTeamStatistics == null)
            {
                return NotFound("Team statistics could not be found.");
            }

            var viewModel = new SavedTeamComparisonDetailsViewModel
            {
                Comparison = comparison,
                FirstTeamStatistics = firstTeamStatistics,
                SecondTeamStatistics = secondTeamStatistics
            };

            return View(viewModel);
        }

        // Loads the edit form and selects the comparison's current teams.
        [HttpGet]
        public async Task<IActionResult> EditComparison(int id)
        {
            var comparison = await _context.SavedTeamComparisons
                .AsNoTracking()
                .FirstOrDefaultAsync(saved => saved.Id == id);

            if (comparison == null)
            {
                return NotFound();
            }

            var viewModel = new EditTeamComparisonViewModel
            {
                Id = comparison.Id,
                FirstTeamId = comparison.FirstTeamId,
                SecondTeamId = comparison.SecondTeamId,
                Teams = await _statisticsService.GetAllTeamStatisticsAsync()
            };

            return View(viewModel);
        }

        // Saves the changed team selection to the existing comparison.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditComparison(
            EditTeamComparisonViewModel viewModel)
        {
            // A team cannot be compared with itself.
            if (viewModel.FirstTeamId == viewModel.SecondTeamId)
            {
                ModelState.AddModelError(
                    "",
                    "Please select two different teams.");
            }

            // Confirm that both submitted team IDs exist in the database.
            var selectedTeamIds = new[]
            {
                viewModel.FirstTeamId,
                viewModel.SecondTeamId
            };

            var existingTeamCount = await _context.Teams
                .CountAsync(team => selectedTeamIds.Contains(team.Id));

            if (existingTeamCount != 2)
            {
                ModelState.AddModelError(
                    "",
                    "One or both selected teams could not be found.");
            }

            // Reload the dropdown options if the submitted values are invalid.
            if (!ModelState.IsValid)
            {
                viewModel.Teams =
                    await _statisticsService.GetAllTeamStatisticsAsync();

                return View(viewModel);
            }

            var comparison = await _context.SavedTeamComparisons
                .FirstOrDefaultAsync(saved => saved.Id == viewModel.Id);

            if (comparison == null)
            {
                return NotFound();
            }

            // Update both IDs. The user can change one team or both.
            comparison.FirstTeamId = viewModel.FirstTeamId;
            comparison.SecondTeamId = viewModel.SecondTeamId;

            await _context.SaveChangesAsync();

            return RedirectToAction(
                nameof(ComparisonDetails),
                new { id = comparison.Id });
        }

        // Shows a confirmation page before deleting a saved comparison.
        [HttpGet]
        public async Task<IActionResult> DeleteComparison(int id)
        {
            var comparison = await _context.SavedTeamComparisons
                .AsNoTracking()
                .Include(saved => saved.FirstTeam)
                .Include(saved => saved.SecondTeam)
                .FirstOrDefaultAsync(saved => saved.Id == id);

            if (comparison == null)
            {
                return NotFound();
            }

            return View(comparison);
        }

        // Deletes the saved comparison after the user confirms.
        [HttpPost, ActionName("DeleteComparison")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteComparisonConfirmed(int id)
        {
            var comparison = await _context.SavedTeamComparisons
                .FirstOrDefaultAsync(saved => saved.Id == id);

            if (comparison == null)
            {
                return NotFound();
            }

            _context.SavedTeamComparisons.Remove(comparison);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(SavedComparisons));
        }
    }
}