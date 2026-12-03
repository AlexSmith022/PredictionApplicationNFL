using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NFLPredictions.Data;
using NFLPredictions.Models;
using Npgsql;

namespace NFLPredictions.Controllers
{
    /// <summary>Provides administrator-only NFL data management tools.</summary>
    /// <param name="context">The database context used by this component.</param>
    [Authorize(Roles = ApplicationRoles.Admin)]
    [AutoValidateAntiforgeryToken]
    public class AdminController(ApplicationDbContext context) : Controller
    {
        /// <summary>Lists the teams and game weeks available for administration.</summary>
        /// <param name="season">The NFL season year.</param>
        /// <param name="week">The week within the NFL season.</param>
        /// <param name="cancellationToken">The token that cancels database work when the request ends.</param>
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

        /// <summary>Shows how many games will be removed before confirming a week deletion.</summary>
        /// <param name="season">The NFL season year.</param>
        /// <param name="week">The week within the NFL season.</param>
        /// <param name="cancellationToken">The token that cancels database work when the request ends.</param>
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

        /// <summary>Deletes the selected week's games and their saved predictions.</summary>
        /// <param name="season">The NFL season year.</param>
        /// <param name="week">The week within the NFL season.</param>
        /// <param name="cancellationToken">The token that cancels database work when the request ends.</param>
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

        /// <summary>Lists a team's games and saved comparisons before deletion.</summary>
        /// <param name="id">The team's database ID.</param>
        /// <param name="cancellationToken">The token that cancels database work when the request ends.</param>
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

        /// <summary>Deletes a team if no restricted records still refer to it.</summary>
        /// <param name="id">The team's database ID.</param>
        /// <param name="cancellationToken">The token that cancels database work when the request ends.</param>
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

        /// <summary>Shows the confirmation for removing a team's games.</summary>
        /// <param name="id">The team's database ID.</param>
        /// <param name="cancellationToken">The token that cancels database work when the request ends.</param>
        [HttpGet]
        public Task<IActionResult> DeleteTeamGames(int id, CancellationToken cancellationToken) =>
            ConfirmTeamDeletionAsync(id, includeTeam: false, cancellationToken);

        /// <summary>Removes the selected team's games and their saved predictions.</summary>
        /// <param name="id">The team's database ID.</param>
        /// <param name="cancellationToken">The token that cancels database work when the request ends.</param>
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

        /// <summary>Shows the confirmation for removing a team and its related data.</summary>
        /// <param name="id">The team's database ID.</param>
        /// <param name="cancellationToken">The token that cancels database work when the request ends.</param>
        [HttpGet]
        public Task<IActionResult> DeleteTeamAndData(int id, CancellationToken cancellationToken) =>
            ConfirmTeamDeletionAsync(id, includeTeam: true, cancellationToken);

        /// <summary>Removes a team, its games, and its saved comparisons in one transaction.</summary>
        /// <param name="id">The team's database ID.</param>
        /// <param name="cancellationToken">The token that cancels database work when the request ends.</param>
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

        /// <summary>Counts the related records and opens the team deletion confirmation.</summary>
        /// <param name="id">The team's database ID.</param>
        /// <param name="includeTeam">Whether the deletion also removes the team.</param>
        /// <param name="cancellationToken">The token that cancels database work when the request ends.</param>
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

        /// <summary>Looks up the team name and abbreviation for an admin page.</summary>
        /// <param name="id">The team's database ID.</param>
        /// <param name="cancellationToken">The token that cancels database work when the request ends.</param>
        private Task<AdminTeamOption?> FindTeamAsync(int id, CancellationToken cancellationToken) =>
            context.Teams.Where(team => team.Id == id)
                .Select(team => new AdminTeamOption(team.Id, team.Name, team.Abbreviation))
                .SingleOrDefaultAsync(cancellationToken);

        /// <summary>Loads the selected games in season, week, and kickoff order.</summary>
        /// <param name="games">The game query to filter, sort, or load.</param>
        /// <param name="cancellationToken">The token that cancels database work when the request ends.</param>
        private static Task<List<AdminGame>> ListGamesAsync(
            IQueryable<NflGame> games, CancellationToken cancellationToken) =>
            games.OrderByDescending(game => game.Season)
                .ThenBy(game => game.Week)
                .ThenBy(game => game.Date)
                .ThenBy(game => game.Id)
                .Select(game => new AdminGame(
                    game.Id, game.Season, game.Week, game.Date, game.AwayTeam.Name, game.HomeTeam.Name, game.Status))
                .ToListAsync(cancellationToken);

        /// <summary>Builds the query for games from one season and week.</summary>
        /// <param name="season">The NFL season year.</param>
        /// <param name="week">The week within the NFL season.</param>
        private IQueryable<NflGame> GamesInWeek(int season, int week) =>
            context.Games.Where(game => game.Season == season && game.Week == week);

        /// <summary>Builds the query for games where the team played home or away.</summary>
        /// <param name="id">The team's database ID.</param>
        private IQueryable<NflGame> GamesForTeam(int id) =>
            context.Games.Where(game => game.HomeTeamId == id || game.AwayTeamId == id);

        /// <summary>Builds the query for saved comparisons containing the selected team.</summary>
        /// <param name="id">The team's database ID.</param>
        private IQueryable<SavedTeamComparison> ComparisonsForTeam(int id) =>
            context.SavedTeamComparisons.Where(comparison => comparison.FirstTeamId == id || comparison.SecondTeamId == id);
    }
}
