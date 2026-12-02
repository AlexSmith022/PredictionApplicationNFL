using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NFLPredictions.Data;
using NFLPredictions.Models;

namespace NFLPredictions.Controllers
{
    public class GamesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public GamesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // List games and load the teams used by the filter.
        public async Task<IActionResult> Index(
            GameFilters filters, GameSortColumn sort = GameSortColumn.Date, bool descending = false)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest();
            }

            var tableSort = new GameSort(sort, descending);
            var games = await _context.Games
                .AsNoTracking()
                .Include(game => game.HomeTeam)
                .Include(game => game.AwayTeam)
                .FilterMatchups(filters)
                .FilterPeriod(filters.Period, DateTimeOffset.UtcNow)
                .OrderGames(tableSort)
                .ToListAsync();

            return View(new GamesIndexViewModel(games, await _context.LoadFilterOptionsAsync(filters), tableSort));
        }

        // Show one game's details.
        public async Task<IActionResult> Details(int id)
        {
            var game = await GetGameWithTeamsAsync(id);

            return game == null ? NotFound() : View(game);
        }

        // Show the form for adding a game.
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await LoadTeamsAsync();
            return View(new NflGame { Date = DateTimeOffset.Now });
        }

        // Save a new game.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("BallDontLieId,Season,Week,Date,Status,StatusState,Postseason,HomeTeamScore,AwayTeamScore,HomeTeamId,AwayTeamId")]
            NflGame game)
        {
            await ValidateGameAsync(game);

            if (!ModelState.IsValid)
            {
                await LoadTeamsAsync(game.HomeTeamId, game.AwayTeamId);
                return View(game);
            }

            _context.Games.Add(game);
            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // Show the form for editing a game.
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var game = await _context.Games.FindAsync(id);

            if (game == null)
            {
                return NotFound();
            }

            await LoadTeamsAsync(game.HomeTeamId, game.AwayTeamId);
            return View(game);
        }

        // Save changes to a game.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            [Bind("BallDontLieId,Season,Week,Date,Status,StatusState,Postseason,HomeTeamScore,AwayTeamScore,HomeTeamId,AwayTeamId")]
            NflGame submittedGame)
        {
            await ValidateGameAsync(submittedGame, id);

            if (!ModelState.IsValid)
            {
                submittedGame.Id = id;
                await LoadTeamsAsync(
                    submittedGame.HomeTeamId,
                    submittedGame.AwayTeamId);

                return View(submittedGame);
            }

            var game = await _context.Games.FindAsync(id);

            if (game == null)
            {
                return NotFound();
            }

            game.BallDontLieId = submittedGame.BallDontLieId;
            game.Season = submittedGame.Season;
            game.Week = submittedGame.Week;
            game.Date = submittedGame.Date;
            game.Status = submittedGame.Status;
            game.StatusState = submittedGame.StatusState;
            game.Postseason = submittedGame.Postseason;
            game.HomeTeamScore = submittedGame.HomeTeamScore;
            game.AwayTeamScore = submittedGame.AwayTeamScore;
            game.HomeTeamId = submittedGame.HomeTeamId;
            game.AwayTeamId = submittedGame.AwayTeamId;

            await _context.SaveChangesAsync();

            return RedirectToAction(nameof(Index));
        }

        // Confirm deletion before removing a game and its saved predictions.
        [Authorize(Roles = ApplicationRoles.Admin)]
        [HttpGet]
        public async Task<IActionResult> Delete(int id, string? returnUrl)
        {
            var game = await GetGameWithTeamsAsync(id);
            ViewData["ReturnUrl"] = Url.IsLocalUrl(returnUrl) ? returnUrl : null;

            return game == null ? NotFound() : View(game);
        }

        [Authorize(Roles = ApplicationRoles.Admin)]
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id, string? returnUrl)
        {
            var count = await _context.Games.Where(game => game.Id == id).ExecuteDeleteAsync();

            if (count == 0)
            {
                return NotFound();
            }

            if (Url.IsLocalUrl(returnUrl))
            {
                TempData["AdminResult"] = "Game deleted.";
                return LocalRedirect(returnUrl!);
            }

            return RedirectToAction(nameof(Index));
        }

        // Keep the home and away team dropdowns available in both forms.
        private async Task LoadTeamsAsync(
            int? homeTeamId = null,
            int? awayTeamId = null)
        {
            var teams = await _context.Teams
                .AsNoTracking()
                .OrderBy(team => team.Name)
                .ToListAsync();

            ViewBag.HomeTeams = new SelectList(
                teams, "Id", "Name", homeTeamId);

            ViewBag.AwayTeams = new SelectList(
                teams, "Id", "Name", awayTeamId);
        }

        // Check that each selected team exists and the teams are different.
        private async Task ValidateGameAsync(NflGame game, int? gameId = null)
        {
            if (game.HomeTeamId == game.AwayTeamId)
            {
                ModelState.AddModelError(
                    nameof(game.AwayTeamId),
                    "Choose two different teams.");
            }

            var teamsFound = await _context.Teams.CountAsync(team =>
                team.Id == game.HomeTeamId ||
                team.Id == game.AwayTeamId);

            if (teamsFound != 2)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "Choose existing home and away teams.");
            }

            var duplicateExternalId = await _context.Games.AnyAsync(existing =>
                existing.BallDontLieId == game.BallDontLieId &&
                existing.Id != gameId);

            if (duplicateExternalId)
            {
                ModelState.AddModelError(
                    nameof(game.BallDontLieId),
                    "A game with that external ID already exists.");
            }
        }

        // Load a game together with both team names for display pages.
        private Task<NflGame?> GetGameWithTeamsAsync(int id)
        {
            return _context.Games
                .AsNoTracking()
                .Include(game => game.HomeTeam)
                .Include(game => game.AwayTeam)
                .FirstOrDefaultAsync(game => game.Id == id);
        }
    }
}
