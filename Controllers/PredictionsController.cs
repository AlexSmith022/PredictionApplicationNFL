using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NFLPredictions.Data;
using NFLPredictions.Models;
using NFLPredictions.Services;

namespace NFLPredictions.Controllers
{
    /// <summary>Displays the prediction board and manages the signed-in user's picks.</summary>
    [Authorize]
    public class PredictionsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly PredictionService _predictionService;

        /// <summary>Uses the database and model service for prediction pages.</summary>
        /// <param name="context">The database context used by this component.</param>
        /// <param name="predictionService">The service that calculates and scores predictions.</param>
        public PredictionsController(
            ApplicationDbContext context,
            PredictionService predictionService)
        {
            _context = context;
            _predictionService = predictionService;
        }

        private const int ResultsPageSize = 25;

        /// <summary>Show upcoming matchups and past results for imported games.</summary>
        /// <param name="filters">The requested game filters.</param>
        /// <param name="resultsPage">The requested page of past games.</param>
        /// <param name="upcomingSort">The column used to sort upcoming games.</param>
        /// <param name="upcomingDescending">Whether to sort upcoming games in descending order.</param>
        /// <param name="pastSort">The column used to sort past games.</param>
        /// <param name="pastDescending">Whether to sort past games in descending order.</param>
        public async Task<IActionResult> Index(
            GameFilters filters,
            int resultsPage = 1,
            GameSortColumn upcomingSort = GameSortColumn.Date,
            bool upcomingDescending = false,
            GameSortColumn pastSort = GameSortColumn.Date,
            bool pastDescending = true)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest();
            }

            var upcomingOrder = new GameSort(upcomingSort, upcomingDescending);
            var pastOrder = new GameSort(pastSort, pastDescending);
            var now = DateTimeOffset.UtcNow;
            var games = _context.Games
                .AsNoTracking()
                .Include(game => game.HomeTeam)
                .Include(game => game.AwayTeam)
                .FilterMatchups(filters);
            IReadOnlyList<NflGame> upcomingGames = filters.Period is GamePeriod.All or GamePeriod.Upcoming
                ? await games.Upcoming(now).OrderGames(upcomingOrder).ToListAsync()
                : [];

            var filterOptions = await _context.LoadFilterOptionsAsync(filters);
            if (filters.Period == GamePeriod.Upcoming)
            {
                return View(new PredictionsIndexViewModel(upcomingGames, [], 1, 1, filterOptions, upcomingOrder, pastOrder));
            }

            var pastGames = filters.Period == GamePeriod.Completed ? games.WithFinalScores() : games.Past(now);
            var pastCount = await pastGames.CountAsync();
            var lastPage = Math.Max(1, (int)Math.Ceiling(pastCount / (double)ResultsPageSize));
            resultsPage = Math.Clamp(resultsPage, 1, lastPage);

            var userId = CurrentUserId;
            var results = await pastGames
                .Select(game => new PastPredictionGame
                {
                    Game = game,
                    PredictedWinner = _context.PredictionRecords
                        .Where(prediction => prediction.UserId == userId && prediction.GameId == game.Id)
                        .OrderByDescending(prediction => prediction.CreatedAt)
                        .ThenByDescending(prediction => prediction.Id)
                        .Select(prediction => prediction.PredictedWinner)
                        .FirstOrDefault()
                })
                .OrderPastGames(pastOrder)
                .Skip((resultsPage - 1) * ResultsPageSize)
                .Take(ResultsPageSize)
                .ToListAsync();

            return View(new PredictionsIndexViewModel(upcomingGames, results, resultsPage, lastPage, filterOptions,
                upcomingOrder, pastOrder));
        }

        /// <summary>Generate a forecast and save it for a signed-in account.</summary>
        /// <param name="id">The game's database ID.</param>
        public async Task<IActionResult> Details(int id)
        {
            try
            {
                var prediction = await _predictionService.GetPredictionAsync(id, CurrentUserId);

                return View(prediction);
            }
            catch (InvalidOperationException)
            {
                return NotFound();
            }
        }

        /// <summary>Displays the form for creating a manual prediction.</summary>
        /// <param name="gameId">The database ID of the game.</param>
        [HttpGet]
        public async Task<IActionResult> Create(int? gameId)
        {
            var viewModel = new PredictionRecordFormViewModel
            {
                Games = await LoadGamesAsync(upcomingOnly: true)
            };

            // Preselect the game when Create was opened from a game row.
            if (gameId.HasValue &&
                viewModel.Games.Any(game => game.Id == gameId.Value))
            {
                viewModel.GameId = gameId.Value;
            }
            else if (viewModel.Games.Count > 0)
            {
                viewModel.GameId = viewModel.Games[0].Id;
            }

            return View(viewModel);
        }

        /// <summary>Saves the fan's manual prediction.</summary>
        /// <param name="viewModel">The game and winning team submitted in the pick form.</param>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            PredictionRecordFormViewModel viewModel)
        {
            var game = await LoadGameAsync(viewModel.GameId);

            ValidatePrediction(viewModel, game, upcomingOnly: true);

            if (!ModelState.IsValid)
            {
                viewModel.Games = await LoadGamesAsync(upcomingOnly: true);
                return View(viewModel);
            }

            var prediction = new PredictionRecord
            {
                UserId = CurrentUserId,
                GameId = game!.Id,
                PredictedWinner = viewModel.PredictedWinner,
                PredictionMethod = "Manual Fan Prediction",
                CreatedAt = DateTime.UtcNow,
                WasCorrect = null
            };

            _context.PredictionRecords.Add(prediction);
            await _context.SaveChangesAsync();

            TempData["PredictionMessage"] = "Your prediction was saved.";
            return RedirectToAction(nameof(History));
        }

        /// <summary>Read the signed-in user's saved prediction records for the history page.</summary>
        public async Task<IActionResult> History()
        {
            var predictions = await GetPredictionRecordsAsync();

            return View(predictions);
        }

        /// <summary>Read one saved prediction record.</summary>
        /// <param name="id">The saved prediction's database ID.</param>
        public async Task<IActionResult> Record(int id)
        {
            var prediction = await GetPredictionRecordAsync(id);

            if (prediction == null)
            {
                return NotFound();
            }

            return View(prediction);
        }

        /// <summary>Displays the edit form for one saved prediction.</summary>
        /// <param name="id">The saved prediction's database ID.</param>
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var prediction = await OwnedPredictions()
                .AsNoTracking()
                .FirstOrDefaultAsync(record => record.Id == id);

            if (prediction == null)
            {
                return NotFound();
            }

            var viewModel = new PredictionRecordFormViewModel
            {
                GameId = prediction.GameId,
                PredictedWinner = prediction.PredictedWinner,
                Games = await LoadGamesAsync(upcomingOnly: false)
            };

            ViewBag.PredictionId = prediction.Id;
            return View(viewModel);
        }

        /// <summary>Saves the updated pick and clears its recorded result if the pick changed.</summary>
        /// <param name="id">The saved prediction's database ID.</param>
        /// <param name="viewModel">The game and winning team submitted in the pick form.</param>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            PredictionRecordFormViewModel viewModel)
        {
            var prediction = await OwnedPredictions()
                .FirstOrDefaultAsync(record => record.Id == id);

            if (prediction == null)
            {
                return NotFound();
            }

            var game = await LoadGameAsync(viewModel.GameId);

            ValidatePrediction(viewModel, game, upcomingOnly: false);

            if (!ModelState.IsValid)
            {
                viewModel.Games = await LoadGamesAsync(upcomingOnly: false);
                ViewBag.PredictionId = id;
                return View(viewModel);
            }

            if (prediction.GameId != game!.Id ||
                !string.Equals(prediction.PredictedWinner, viewModel.PredictedWinner, StringComparison.OrdinalIgnoreCase))
            {
                prediction.GameId = game.Id;
                prediction.PredictedWinner = viewModel.PredictedWinner;
                prediction.HomeWinProbability = null;
                prediction.AwayWinProbability = null;
                prediction.PredictionMethod = "Manual Fan Prediction";
                prediction.WasCorrect = null;

                await _context.SaveChangesAsync();
            }

            TempData["PredictionMessage"] = "Your prediction was updated.";
            return RedirectToAction(nameof(History));
        }

        /// <summary>Update WasCorrect for predictions whose games have finished.</summary>
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RefreshResults()
        {
            var updatedCount =
                await _predictionService.UpdateCompletedPredictionsAsync(CurrentUserId);

            TempData["PredictionMessage"] =
                $"Updated {updatedCount} completed prediction(s).";

            return RedirectToAction(nameof(History));
        }

        /// <summary>Show a confirmation page before deleting a prediction record.</summary>
        /// <param name="id">The saved prediction's database ID.</param>
        [HttpGet]
        public async Task<IActionResult> DeleteRecord(int id)
        {
            var prediction = await GetPredictionRecordAsync(id);

            if (prediction == null)
            {
                return NotFound();
            }

            return View(prediction);
        }

        /// <summary>Delete one prediction record while keeping its game.</summary>
        /// <param name="id">The saved prediction's database ID.</param>
        [HttpPost, ActionName("DeleteRecord")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteRecordConfirmed(int id)
        {
            var prediction = await OwnedPredictions().FirstOrDefaultAsync(record => record.Id == id);

            if (prediction == null)
            {
                return NotFound();
            }

            _context.PredictionRecords.Remove(prediction);
            await _context.SaveChangesAsync();

            TempData["PredictionMessage"] = "Prediction deleted.";
            return RedirectToAction(nameof(History));
        }

        /// <summary>Loads games for the game dropdown, including both team names.</summary>
        /// <param name="upcomingOnly">Whether to restrict the action to games that have yet to start.</param>
        private async Task<List<NflGame>> LoadGamesAsync(bool upcomingOnly)
        {
            var games = _context.Games
                .AsNoTracking()
                .Include(game => game.HomeTeam)
                .Include(game => game.AwayTeam)
                .AsQueryable();

            if (upcomingOnly)
            {
                games = games.Where(game => game.Date > DateTimeOffset.UtcNow && game.StatusState.ToLower() != "final");
            }

            return await games
                .OrderBy(game => game.Date)
                .ToListAsync();
        }

        /// <summary>Loads one game and its teams for validation and saving.</summary>
        /// <param name="gameId">The database ID of the game.</param>
        private Task<NflGame?> LoadGameAsync(int gameId)
        {
            return _context.Games
                .Include(game => game.HomeTeam)
                .Include(game => game.AwayTeam)
                .FirstOrDefaultAsync(game => game.Id == gameId);
        }

        /// <summary>Checks that the selected winner is playing in the game.</summary>
        /// <param name="viewModel">The game and winning team submitted in the pick form.</param>
        /// <param name="game">The game being read, validated, or updated.</param>
        /// <param name="upcomingOnly">Whether to restrict the action to games that have yet to start.</param>
        private void ValidatePrediction(
            PredictionRecordFormViewModel viewModel,
            NflGame? game,
            bool upcomingOnly)
        {
            if (game == null)
            {
                ModelState.AddModelError("", "Select a valid game.");
                return;
            }

            if (upcomingOnly && (game.Date <= DateTimeOffset.UtcNow
                || string.Equals(game.StatusState, "final", StringComparison.OrdinalIgnoreCase)))
            {
                ModelState.AddModelError(
                    "",
                    "Manual predictions can only be made for upcoming games.");
            }

            bool winnerIsInGame =
                string.Equals(
                    viewModel.PredictedWinner,
                    game.HomeTeam.Name,
                    StringComparison.OrdinalIgnoreCase)
                || string.Equals(
                    viewModel.PredictedWinner,
                    game.AwayTeam.Name,
                    StringComparison.OrdinalIgnoreCase);

            if (!winnerIsInGame)
            {
                ModelState.AddModelError(
                    nameof(viewModel.PredictedWinner),
                    "Choose one of the teams playing in the selected game.");
            }
        }

        /// <summary>Load history records together with game and team names for display.</summary>
        private Task<List<PredictionRecord>> GetPredictionRecordsAsync()
        {
            return OwnedPredictions()
                .AsNoTracking()
                .Include(prediction => prediction.Game)
                    .ThenInclude(game => game.HomeTeam)
                .Include(prediction => prediction.Game)
                    .ThenInclude(game => game.AwayTeam)
                .OrderByDescending(prediction => prediction.CreatedAt)
                .ToListAsync();
        }

        /// <summary>Load one record and its related game and teams.</summary>
        /// <param name="id">The saved prediction's database ID.</param>
        private Task<PredictionRecord?> GetPredictionRecordAsync(int id)
        {
            return OwnedPredictions()
                .AsNoTracking()
                .Include(prediction => prediction.Game)
                    .ThenInclude(game => game.HomeTeam)
                .Include(prediction => prediction.Game)
                    .ThenInclude(game => game.AwayTeam)
                .FirstOrDefaultAsync(prediction => prediction.Id == id);
        }

        /// <summary>Scores finished picks and loads personal and model accuracy.</summary>
        /// <param name="season">The NFL season year.</param>
        /// <param name="week">The week within the NFL season.</param>
        public async Task<IActionResult> Accuracy(int? season, int? week)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest();
            }

            var userId = CurrentUserId;
            await _predictionService.UpdateCompletedPredictionsAsync(userId);

            var accuracy =
                await _predictionService.GetPredictionAccuracyAsync(userId, season, week);

            return View(accuracy);
        }

        /// <summary>The ID of the signed-in account.</summary>
        private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("The signed-in account has no user identifier.");

        /// <summary>Builds the query for records owned by the signed-in account.</summary>
        private IQueryable<PredictionRecord> OwnedPredictions()
        {
            var userId = CurrentUserId;
            return _context.PredictionRecords.Where(prediction => prediction.UserId == userId);
        }
    }
}
