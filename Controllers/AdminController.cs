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
        public async Task<IActionResult> Index(int? season, int? week, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid || season.HasValue != week.HasValue)
            {
                return BadRequest();
            }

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

            AdminWeekGames? expandedWeek = null;
            if (season is int selectedSeason && week is int selectedWeek)
            {
                var games = await ListGamesAsync(GamesInWeek(selectedSeason, selectedWeek), cancellationToken);
                expandedWeek = new AdminWeekGames(selectedSeason, selectedWeek, games);
            }

            return View(new AdminDashboardViewModel(weeks, teams, expandedWeek));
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

            var team = await FindTeamAsync(id, cancellationToken);
            if (team == null)
            {
                return NotFound();
            }

            var games = await ListGamesAsync(GamesForTeam(id), cancellationToken);
            var comparisonCount = await ComparisonsForTeam(id).CountAsync(cancellationToken);
            return View(new AdminTeamGames(team, games, comparisonCount));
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

        [HttpGet]
        public Task<IActionResult> DeleteTeamGames(int id, CancellationToken cancellationToken) =>
            ConfirmTeamDeletionAsync(id, includeTeam: false, cancellationToken);

        [HttpPost, ActionName(nameof(DeleteTeamGames))]
        public async Task<IActionResult> DeleteTeamGamesConfirmed(int id, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid || id <= 0)
            {
                return BadRequest();
            }

            var count = await GamesForTeam(id).ExecuteDeleteAsync(cancellationToken);
            TempData["AdminResult"] = $"Deleted {count} game(s) for the selected team.";
            return RedirectToAction(nameof(DeleteTeam), new { id });
        }

        [HttpGet]
        public Task<IActionResult> DeleteTeamAndData(int id, CancellationToken cancellationToken) =>
            ConfirmTeamDeletionAsync(id, includeTeam: true, cancellationToken);

        [HttpPost, ActionName(nameof(DeleteTeamAndData))]
        public async Task<IActionResult> DeleteTeamAndDataConfirmed(int id, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid || id <= 0)
            {
                return BadRequest();
            }

            try
            {
                await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
                var games = await GamesForTeam(id).ExecuteDeleteAsync(cancellationToken);
                var comparisons = await ComparisonsForTeam(id).ExecuteDeleteAsync(cancellationToken);
                var teams = await context.Teams.Where(team => team.Id == id).ExecuteDeleteAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);

                TempData["AdminResult"] = teams == 0
                    ? "The team was already removed."
                    : $"Deleted the team, {games} game(s), and {comparisons} saved comparison(s).";
                return RedirectToAction(nameof(Index));
            }
            catch (PostgresException exception) when (exception.SqlState is
                PostgresErrorCodes.ForeignKeyViolation or PostgresErrorCodes.RestrictViolation or PostgresErrorCodes.DeadlockDetected)
            {
                TempData["AdminError"] = "The team data changed during deletion. Review the current games and try again.";
                return RedirectToAction(nameof(DeleteTeam), new { id });
            }
        }

        private async Task<IActionResult> ConfirmTeamDeletionAsync(
            int id, bool includeTeam, CancellationToken cancellationToken)
        {
            if (!ModelState.IsValid || id <= 0)
            {
                return BadRequest();
            }

            var team = await FindTeamAsync(id, cancellationToken);
            if (team == null)
            {
                return NotFound();
            }

            var games = await GamesForTeam(id).CountAsync(cancellationToken);
            var comparisons = includeTeam ? await ComparisonsForTeam(id).CountAsync(cancellationToken) : 0;
            return View("ConfirmTeamDeletion", new AdminTeamDeletion(team, games, comparisons, includeTeam));
        }

        private Task<AdminTeamOption?> FindTeamAsync(int id, CancellationToken cancellationToken) =>
            context.Teams.Where(team => team.Id == id)
                .Select(team => new AdminTeamOption(team.Id, team.Name, team.Abbreviation))
                .SingleOrDefaultAsync(cancellationToken);

        private static Task<List<AdminGame>> ListGamesAsync(
            IQueryable<NflGame> games, CancellationToken cancellationToken) =>
            games.OrderByDescending(game => game.Season)
                .ThenBy(game => game.Week)
                .ThenBy(game => game.Date)
                .ThenBy(game => game.Id)
                .Select(game => new AdminGame(
                    game.Id, game.Season, game.Week, game.Date, game.AwayTeam.Name, game.HomeTeam.Name, game.Status))
                .ToListAsync(cancellationToken);

        private IQueryable<NflGame> GamesInWeek(int season, int week) =>
            context.Games.Where(game => game.Season == season && game.Week == week);

        private IQueryable<NflGame> GamesForTeam(int id) =>
            context.Games.Where(game => game.HomeTeamId == id || game.AwayTeamId == id);

        private IQueryable<SavedTeamComparison> ComparisonsForTeam(int id) =>
            context.SavedTeamComparisons.Where(comparison => comparison.FirstTeamId == id || comparison.SecondTeamId == id);
    }
}
