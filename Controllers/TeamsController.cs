using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NFLPredictions.Controllers.Api;
using NFLPredictions.Data;
using NFLPredictions.Models;
using NFLPredictions.Services;

namespace NFLPredictions.Controllers
{
    /// <summary>Displays team statistics and manages saved comparisons.</summary>
    [Authorize]
    public class TeamsController : Controller
    {
        private readonly TeamStatisticsService _statisticsService;
        private readonly ApplicationDbContext _context;

        /// <summary>Uses the team statistics service and the saved comparison records.</summary>
        /// <param name="statisticsService">The service that calculates team statistics.</param>
        /// <param name="context">The database context used by this component.</param>
        public TeamsController(
            TeamStatisticsService statisticsService,
            ApplicationDbContext context)
        {
            _statisticsService = statisticsService;
            _context = context;
        }

        /// <summary>Displays statistics for all NFL teams.</summary>
        public async Task<IActionResult> Index()
        {
            var statistics =
                await _statisticsService.GetAllTeamStatisticsAsync();

            return View(statistics);
        }

        /// <summary>Displays the details page for one team.</summary>
        /// <param name="id">The team's database ID.</param>
        [HttpGet]
        public IActionResult Details(int id) => id > 0 ? View(id) : NotFound();

        /// <summary>Displays the form for adding a team.</summary>
        [Authorize(Roles = ApplicationRoles.Admin)]
        [HttpGet]
        public IActionResult Create() => View("TeamForm", new TeamRequest());

        /// <summary>Displays the team form with the current record's values.</summary>
        /// <param name="id">The team's database ID.</param>
        [Authorize(Roles = ApplicationRoles.Admin)]
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var team = await _context.Teams
                .Where(team => team.Id == id)
                .Select(team => new TeamRequest
                {
                    BallDontLieId = team.BallDontLieId,
                    Name = team.Name,
                    Abbreviation = team.Abbreviation,
                    Location = team.Location,
                    Conference = team.Conference,
                    Division = team.Division
                })
                .FirstOrDefaultAsync();

            if (team == null)
            {
                return NotFound();
            }

            ViewData["TeamId"] = id;
            return View("TeamForm", team);
        }

        /// <summary>Displays the team comparison form. If two team IDs are provided, it displays their comparison results.</summary>
        /// <param name="team1">The first selected team's database ID.</param>
        /// <param name="team2">The second selected team's database ID.</param>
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

        /// <summary>Saves a comparison after the user loads it on the Compare page.</summary>
        /// <param name="firstTeamId">The first selected team's database ID.</param>
        /// <param name="secondTeamId">The second selected team's database ID.</param>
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
                UserId = CurrentUserId,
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

        /// <summary>Lists the signed-in user's saved comparisons, with the newest one first.</summary>
        public async Task<IActionResult> SavedComparisons()
        {
            var comparisons = await OwnedComparisons()
                .AsNoTracking()
                .Include(comparison => comparison.FirstTeam)
                .Include(comparison => comparison.SecondTeam)
                .OrderByDescending(comparison => comparison.CreatedAt)
                .ToListAsync();

            return View(comparisons);
        }

        /// <summary>Displays one saved comparison and the teams' current statistics.</summary>
        /// <param name="id">The saved comparison's database ID.</param>
        public async Task<IActionResult> ComparisonDetails(int id)
        {
            var comparison = await OwnedComparisons()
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

        /// <summary>Loads the edit form and selects the comparison's current teams.</summary>
        /// <param name="id">The saved comparison's database ID.</param>
        [HttpGet]
        public async Task<IActionResult> EditComparison(int id)
        {
            var comparison = await OwnedComparisons()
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

        /// <summary>Saves the changed team selection to the existing comparison.</summary>
        /// <param name="viewModel">The saved comparison ID and its new team selections.</param>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditComparison(
            EditTeamComparisonViewModel viewModel)
        {
            var comparison = await OwnedComparisons()
                .FirstOrDefaultAsync(saved => saved.Id == viewModel.Id);

            if (comparison == null)
            {
                return NotFound();
            }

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

            // Update both IDs. The user can change one team or both.
            comparison.FirstTeamId = viewModel.FirstTeamId;
            comparison.SecondTeamId = viewModel.SecondTeamId;

            await _context.SaveChangesAsync();

            return RedirectToAction(
                nameof(ComparisonDetails),
                new { id = comparison.Id });
        }

        /// <summary>Shows a confirmation page before deleting a saved comparison.</summary>
        /// <param name="id">The saved comparison's database ID.</param>
        [HttpGet]
        public async Task<IActionResult> DeleteComparison(int id)
        {
            var comparison = await OwnedComparisons()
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

        /// <summary>Deletes the saved comparison after the user confirms.</summary>
        /// <param name="id">The saved comparison's database ID.</param>
        [HttpPost, ActionName("DeleteComparison")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteComparisonConfirmed(int id)
        {
            var comparison = await OwnedComparisons()
                .FirstOrDefaultAsync(saved => saved.Id == id);

            if (comparison == null)
            {
                return NotFound();
            }

            _context.SavedTeamComparisons.Remove(comparison);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(SavedComparisons));
        }

        /// <summary>The ID of the signed-in account.</summary>
        private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("The signed-in account has no user identifier.");

        /// <summary>Builds the query for comparisons owned by the signed-in account.</summary>
        private IQueryable<SavedTeamComparison> OwnedComparisons()
        {
            var userId = CurrentUserId;
            return _context.SavedTeamComparisons.Where(comparison => comparison.UserId == userId);
        }
    }
}
