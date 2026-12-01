using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NFLPredictions.Data;
using NFLPredictions.Models;
using NFLPredictions.Services;

namespace NFLPredictions.Controllers
{
    public class PredictionsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly PredictionService _predictionService;

        public PredictionsController(
            ApplicationDbContext context,
            PredictionService predictionService)
        {
            _context = context;
            _predictionService = predictionService;
        }

        // Lists upcoming games for which a fan can make a prediction.
        public async Task<IActionResult> Index()
        {
            var upcomingGames = await _context.Games
                .AsNoTracking()
                .Include(game => game.HomeTeam)
                .Include(game => game.AwayTeam)
                .Where(game => game.Date > DateTimeOffset.UtcNow)
                .OrderBy(game => game.Date)
                .ToListAsync();

            return View(upcomingGames);
        }

        // Shows the automatically calculated prediction for a game.
        public async Task<IActionResult> Details(int id)
        {
            try
            {
                var prediction =
                    await _predictionService.GetPredictionAsync(id);

                return View(prediction);
            }
            catch (InvalidOperationException)
            {
                return NotFound();
            }
        }

        // Displays the form for creating a manual prediction.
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

        // Saves the fan's manual prediction.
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
                GameId = game!.Id,
                PredictedWinner = viewModel.PredictedWinner,
                HomeWinProbability = viewModel.HomeWinProbability,
                AwayWinProbability = viewModel.AwayWinProbability,
                PredictionMethod = "Manual Fan Prediction",
                CreatedAt = DateTime.UtcNow,
                WasCorrect = null
            };

            _context.PredictionRecords.Add(prediction);
            await _context.SaveChangesAsync();

            TempData["PredictionMessage"] = "Your prediction was saved.";
            return RedirectToAction(nameof(History));
        }

        // Lists every saved prediction with its game and team names.
        public async Task<IActionResult> History()
        {
            var predictions = await GetPredictionRecordsAsync();
            return View(predictions);
        }

        // Displays one saved prediction record.
        public async Task<IActionResult> Record(int id)
        {
            var prediction = await GetPredictionRecordAsync(id);

            if (prediction == null)
            {
                return NotFound();
            }

            return View(prediction);
        }

        // Displays the edit form for one saved prediction.
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var prediction = await _context.PredictionRecords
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
                HomeWinProbability = prediction.HomeWinProbability,
                AwayWinProbability = prediction.AwayWinProbability,
                Games = await LoadGamesAsync(upcomingOnly: false)
            };

            ViewBag.PredictionId = prediction.Id;
            return View(viewModel);
        }

        // Saves edits to a prediction and resets its result for reevaluation.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(
            int id,
            PredictionRecordFormViewModel viewModel)
        {
            var prediction = await _context.PredictionRecords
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

            prediction.GameId = game!.Id;
            prediction.PredictedWinner = viewModel.PredictedWinner;
            prediction.HomeWinProbability = viewModel.HomeWinProbability;
            prediction.AwayWinProbability = viewModel.AwayWinProbability;
            prediction.PredictionMethod = "Manual Fan Prediction";

            // The prediction changed, so its result must be recalculated.
            prediction.WasCorrect = null;

            await _context.SaveChangesAsync();

            TempData["PredictionMessage"] = "Your prediction was updated.";
            return RedirectToAction(nameof(History));
        }

        // Updates result accuracy for predictions tied to completed games.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RefreshResults()
        {
            var updatedCount =
                await _predictionService.UpdateCompletedPredictionsAsync();

            TempData["PredictionMessage"] =
                $"Updated {updatedCount} completed prediction(s).";

            return RedirectToAction(nameof(History));
        }

        // Shows a confirmation page before deleting a prediction.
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

        // Deletes one prediction record without deleting its game.
        [HttpPost, ActionName("DeleteRecord")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteRecordConfirmed(int id)
        {
            var prediction = await _context.PredictionRecords
                .FirstOrDefaultAsync(record => record.Id == id);

            if (prediction == null)
            {
                return NotFound();
            }

            _context.PredictionRecords.Remove(prediction);
            await _context.SaveChangesAsync();

            TempData["PredictionMessage"] = "Prediction deleted.";
            return RedirectToAction(nameof(History));
        }

        // Shows overall prediction accuracy.
        public async Task<IActionResult> Accuracy()
        {
            await _predictionService.UpdateCompletedPredictionsAsync();

            var accuracy =
                await _predictionService.GetPredictionAccuracyAsync();

            return View(accuracy);
        }

        // Loads games for the game dropdown, including both team names.
        private async Task<List<NflGame>> LoadGamesAsync(bool upcomingOnly)
        {
            var games = _context.Games
                .AsNoTracking()
                .Include(game => game.HomeTeam)
                .Include(game => game.AwayTeam)
                .AsQueryable();

            if (upcomingOnly)
            {
                games = games.Where(game => game.Date > DateTimeOffset.UtcNow);
            }

            return await games
                .OrderBy(game => game.Date)
                .ToListAsync();
        }

        // Loads one game and its teams for validation and saving.
        private Task<NflGame?> LoadGameAsync(int gameId)
        {
            return _context.Games
                .Include(game => game.HomeTeam)
                .Include(game => game.AwayTeam)
                .FirstOrDefaultAsync(game => game.Id == gameId);
        }

        // Checks that the selected winner and probabilities match the game.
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

            if (upcomingOnly && game.Date <= DateTimeOffset.UtcNow)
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

            if (Math.Abs(
                    viewModel.HomeWinProbability
                    + viewModel.AwayWinProbability
                    - 100) > 0.1)
            {
                ModelState.AddModelError(
                    "",
                    "The home and away probabilities must add up to 100%.");
            }
        }

        // Loads all prediction records with their games and teams.
        private Task<List<PredictionRecord>> GetPredictionRecordsAsync()
        {
            return _context.PredictionRecords
                .AsNoTracking()
                .Include(prediction => prediction.Game)
                    .ThenInclude(game => game.HomeTeam)
                .Include(prediction => prediction.Game)
                    .ThenInclude(game => game.AwayTeam)
                .OrderByDescending(prediction => prediction.CreatedAt)
                .ToListAsync();
        }

        // Loads one prediction record with its game and teams.
        private Task<PredictionRecord?> GetPredictionRecordAsync(int id)
        {
            return _context.PredictionRecords
                .AsNoTracking()
                .Include(prediction => prediction.Game)
                    .ThenInclude(game => game.HomeTeam)
                .Include(prediction => prediction.Game)
                    .ThenInclude(game => game.AwayTeam)
                .FirstOrDefaultAsync(prediction => prediction.Id == id);
        }
    }
}