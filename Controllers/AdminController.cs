using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NFLPredictions.Data;
using NFLPredictions.Models;
using Npgsql;

namespace NFLPredictions.Controllers
{
    /// <summary>Provides administrator-only NFL data management tools.</summary>
    [Authorize(Roles = ApplicationRoles.Admin)]
    [AutoValidateAntiforgeryToken]
    public class AdminController(ApplicationDbContext context) : Controller
    {
        [HttpGet]
        public async Task<IActionResult> Index(CancellationToken cancellationToken)
        {
            var weeks = await context.Games
                .GroupBy(game => new { game.Season, game.Week })
                .OrderByDescending(week => week.Key.Season)
                .ThenBy(week => week.Key.Week)
                .Select(week => new AdminGameWeek(week.Key.Season, week.Key.Week, week.Count()))
                .ToListAsync(cancellationToken);

            var teams = await context.Teams
                .OrderBy(team => team.Name)
                .ThenBy(team => team.Id)
                .Select(team => new AdminTeamOption(team.Id, team.Name, team.Abbreviation))
                .ToListAsync(cancellationToken);

            return View(new AdminDashboardViewModel(weeks, teams));
        }

        [HttpGet]
        public async Task<IActionResult> DeleteWeek(int? season, int? week, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid || season is not int selectedSeason || week is not int selectedWeek)
            {
                return BadRequest();
            }

            var count = await GamesInWeek(selectedSeason, selectedWeek).CountAsync(cancellationToken);
            if (count == 0)
            {
                TempData["AdminResult"] = $"No games remain for season {selectedSeason}, week {selectedWeek}.";
                return RedirectToAction(nameof(Index));
            }

            return View(new AdminGameWeek(selectedSeason, selectedWeek, count));
        }

        [HttpPost, ActionName(nameof(DeleteWeek))]
        public async Task<IActionResult> DeleteWeekConfirmed(int? season, int? week, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid || season is not int selectedSeason || week is not int selectedWeek)
            {
                return BadRequest();
            }

            var count = await GamesInWeek(selectedSeason, selectedWeek).ExecuteDeleteAsync(cancellationToken);
            TempData["AdminResult"] = $"Deleted {count} game(s) from season {selectedSeason}, week {selectedWeek}.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> DeleteTeam(int id, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid || id <= 0)
            {
                return BadRequest();
            }

            var team = await context.Teams
                .Where(team => team.Id == id)
                .Select(team => new AdminTeamDeletion(
                    team.Id,
                    team.Name,
                    team.Abbreviation,
                    context.Games.Count(game => game.HomeTeamId == id || game.AwayTeamId == id),
                    context.SavedTeamComparisons.Count(comparison =>
                        comparison.FirstTeamId == id || comparison.SecondTeamId == id)))
                .SingleOrDefaultAsync(cancellationToken);

            return team == null ? NotFound() : View(team);
        }

        [HttpPost, ActionName(nameof(DeleteTeam))]
        public async Task<IActionResult> DeleteTeamConfirmed(int id, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid || id <= 0)
            {
                return BadRequest();
            }

            try
            {
                var count = await context.Teams
                    .Where(team => team.Id == id)
                    .ExecuteDeleteAsync(cancellationToken);
                TempData["AdminResult"] = count == 0 ? "The team was already removed." : "Deleted the team.";
                return RedirectToAction(nameof(Index));
            }
            catch (PostgresException exception) when (exception.SqlState is
                PostgresErrorCodes.ForeignKeyViolation or PostgresErrorCodes.RestrictViolation)
            {
                TempData["AdminError"] = "This team is still used by games or saved comparisons. Remove those records first.";
                return RedirectToAction(nameof(DeleteTeam), new { id });
            }
        }

        private IQueryable<NflGame> GamesInWeek(int season, int week) =>
            context.Games.Where(game => game.Season == season && game.Week == week);
    }
}
