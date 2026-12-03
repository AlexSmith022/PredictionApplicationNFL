using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using NFLPredictions.Data;
using NFLPredictions.Models;

namespace NFLPredictions.Controllers
{
    /// <summary>Displays the schedule and handles the game forms.</summary>
    public class GamesController : Controller
    {
        private readonly ApplicationDbContext _context;

        /// <summary>Uses the database for schedule pages and game forms.</summary>
        /// <param name="context">The database context used by this component.</param>
        public GamesController(ApplicationDbContext context)
        {
            _context = context;
        }

        /// <summary>List games and load the teams used by the filter.</summary>
        /// <param name="filters">The requested game filters.</param>
        /// <param name="sort">The selected sort column and direction, or the column alone when direction is supplied separately.</param>
        /// <param name="descending">Whether to sort from highest to lowest.</param>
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

            var model = new GamesIndexViewModel(games, await _context.LoadFilterOptionsAsync(filters), tableSort);

            Response.Headers.Append("Vary", "X-Requested-With");
            return Request.Headers["X-Requested-With"] == "XMLHttpRequest"
                ? PartialView("_Schedule", model)
                : View(model);
        }

        /// <summary>Show one game's details.</summary>
        /// <param name="id">The game's database ID.</param>
        /// <param name="returnUrl">The local page to return to after viewing the game.</param>
        public async Task<IActionResult> Details(int id, string? returnUrl = null)
        {
            var game = await GetGameWithTeamsAsync(id);
            ViewData["ReturnUrl"] = Url.IsLocalUrl(returnUrl) ? returnUrl : null;

            return game == null ? NotFound() : View(game);
        }

        /// <summary>Show the form for adding a game.</summary>
        [Authorize(Roles = ApplicationRoles.Admin)]
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await LoadTeamsAsync();
            return View(new GameRequest { Date = DateTimeOffset.Now });
        }

        /// <summary>Save a new game.</summary>
        /// <param name="request">The submitted game fields.</param>
        [Authorize(Roles = ApplicationRoles.Admin)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(GameRequest request)
        {
            await ValidateGameAsync(request);

            if (ModelState.IsValid)
            {
                var game = new NflGame();
                request.ApplyTo(game);
                _context.Games.Add(game);
                if (await TrySaveGameAsync())
                {
                    return RedirectToAction(nameof(Details), new { id = game.Id });
                }
            }

            await LoadTeamsAsync(request.HomeTeamId, request.AwayTeamId);
            return View(request);
        }

        /// <summary>Show the form for editing a game.</summary>
        /// <param name="id">The game's database ID.</param>
        /// <param name="returnUrl">The local page to return to after editing.</param>
        [Authorize(Roles = ApplicationRoles.Admin)]
        [HttpGet]
        public async Task<IActionResult> Edit(int id, string? returnUrl = null)
        {
            var game = await _context.Games.FindAsync(id);
            if (game == null)
            {
                return NotFound();
            }

            ViewData["GameId"] = id;
            ViewData["ReturnUrl"] = Url.IsLocalUrl(returnUrl) ? returnUrl : null;
            await LoadTeamsAsync(game.HomeTeamId, game.AwayTeamId);
            return View(GameRequest.FromGame(game));
        }

        /// <summary>Save changes to a game.</summary>
        /// <param name="id">The game's database ID.</param>
        /// <param name="request">The game fields submitted by the edit form.</param>
        /// <param name="returnUrl">The local page to return to after editing.</param>
        [Authorize(Roles = ApplicationRoles.Admin)]
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, GameRequest request, string? returnUrl = null)
        {
            var game = await _context.Games.FindAsync(id);
            if (game == null)
            {
                return NotFound();
            }

            await ValidateGameAsync(request, id);
            var localReturnUrl = Url.IsLocalUrl(returnUrl) ? returnUrl : null;

            if (ModelState.IsValid)
            {
                request.ApplyTo(game);
                if (await TrySaveGameAsync())
                {
                    if (localReturnUrl != null)
                    {
                        TempData["AdminResult"] = "Game updated.";
                        return LocalRedirect(localReturnUrl);
                    }

                    return RedirectToAction(nameof(Details), new { id });
                }
            }

            ViewData["GameId"] = id;
            ViewData["ReturnUrl"] = localReturnUrl;
            await LoadTeamsAsync(request.HomeTeamId, request.AwayTeamId);
            return View(request);
        }

        /// <summary>Confirm deletion before removing a game and its saved predictions.</summary>
        /// <param name="id">The game's database ID.</param>
        /// <param name="returnUrl">The requested page to return to after the action.</param>
        [Authorize(Roles = ApplicationRoles.Admin)]
        [HttpGet]
        public async Task<IActionResult> Delete(int id, string? returnUrl)
        {
            var game = await GetGameWithTeamsAsync(id);
            ViewData["ReturnUrl"] = Url.IsLocalUrl(returnUrl) ? returnUrl : null;

            return game == null ? NotFound() : View(game);
        }

        /// <summary>Deletes the game and lets the database remove its saved predictions.</summary>
        /// <param name="id">The game's database ID.</param>
        /// <param name="returnUrl">The requested page to return to after the action.</param>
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

        /// <summary>Keep the home and away team dropdowns available in both forms.</summary>
        /// <param name="homeTeamId">The home team's database ID.</param>
        /// <param name="awayTeamId">The visiting team's database ID.</param>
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

        /// <summary>Checks for two distinct existing teams and a unique external game ID.</summary>
        /// <param name="request">The submitted game fields.</param>
        /// <param name="gameId">The database ID of the game.</param>
        private async Task ValidateGameAsync(GameRequest request, int? gameId = null)
        {
            if (!ModelState.IsValid)
            {
                return;
            }

            if (request.HomeTeamId == request.AwayTeamId)
            {
                ModelState.AddModelError(nameof(request.AwayTeamId), "Choose two different teams.");
                return;
            }

            var teamsFound = await _context.Teams.CountAsync(team =>
                team.Id == request.HomeTeamId || team.Id == request.AwayTeamId);
            if (teamsFound != 2)
            {
                ModelState.AddModelError(string.Empty, "Choose existing home and away teams.");
            }

            var duplicateExternalId = await _context.Games.AnyAsync(existing =>
                existing.BallDontLieId == request.BallDontLieId && existing.Id != gameId);

            if (duplicateExternalId)
            {
                ModelState.AddModelError(nameof(request.BallDontLieId), "A game with that external ID already exists.");
            }
        }

        /// <summary>Saves the game or reports a conflicting database change on the form.</summary>
        private async Task<bool> TrySaveGameAsync()
        {
            try
            {
                await _context.SaveChangesAsync();
                return true;
            }
            catch (DbUpdateException)
            {
                ModelState.AddModelError(
                    string.Empty,
                    "The game could not be saved. Check its external ID and team selections, then try again.");
                return false;
            }
        }

        /// <summary>Load a game together with both team names for display pages.</summary>
        /// <param name="id">The game's database ID.</param>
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
