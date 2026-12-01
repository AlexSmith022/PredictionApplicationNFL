using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NFLPredictions.Data;
using NFLPredictions.Models;
using NFLPredictions.Services;

namespace NFLPredictions.Controllers
{
    [Authorize]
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

        private const int ResultsPageSize = 25;

        // Show upcoming matchups and final scores for imported games.
        [AllowAnonymous]
        public async Task<IActionResult> Index(int resultsPage = 1)
        {
            var games = _context.Games
                .AsNoTracking()
                .Include(game => game.HomeTeam)
                .Include(game => game.AwayTeam);
            var upcomingGames = await games
                .Where(game => game.Date > DateTimeOffset.UtcNow && game.StatusState.ToLower() != "final")
                .OrderBy(game => game.Date)
                .ToListAsync();

            var finishedGames = games.Where(game => game.StatusState.ToLower() == "final"
                && game.AwayTeamScore.HasValue && game.HomeTeamScore.HasValue);
            var finishedCount = await finishedGames.CountAsync();
            var lastPage = Math.Max(1, (int)Math.Ceiling(finishedCount / (double)ResultsPageSize));
            resultsPage = Math.Clamp(resultsPage, 1, lastPage);

            var userId = User.Identity?.IsAuthenticated == true ? CurrentUserId : null;
            var completedGames = await finishedGames
                .OrderByDescending(game => game.Date)
                .ThenByDescending(game => game.Id)
                .Skip((resultsPage - 1) * ResultsPageSize)
                .Take(ResultsPageSize)
                .Select(game => new CompletedPredictionGame(
                    game,
                    _context.PredictionRecords
                        .Where(prediction => userId != null && prediction.UserId == userId && prediction.GameId == game.Id)
                        .OrderByDescending(prediction => prediction.CreatedAt)
                        .ThenByDescending(prediction => prediction.Id)
                        .Select(prediction => prediction.PredictedWinner)
                        .FirstOrDefault()))
                .ToListAsync();

            return View(new PredictionsIndexViewModel(upcomingGames, completedGames, resultsPage, lastPage));
        }

        // Generate a forecast and save it for a signed-in account.
        [AllowAnonymous]
        public async Task<IActionResult> Details(int id)
        {
            try
            {
                var userId = User.Identity?.IsAuthenticated == true ? CurrentUserId : null;
                var prediction = await _predictionService.GetPredictionAsync(id, userId);

                return View(prediction);
            }
            catch (InvalidOperationException)
            {
                return NotFound();
            }
        }

        // Read the signed-in user's saved prediction records for the history page.
        public async Task<IActionResult> History()
        {
            var predictions = await GetPredictionRecordsAsync();

            return View(predictions);
        }

        // Read one saved prediction record.
        public async Task<IActionResult> Record(int id)
        {
            var prediction = await GetPredictionRecordAsync(id);

            if (prediction == null)
            {
                return NotFound();
            }

            return View(prediction);
        }

        // Update WasCorrect for predictions whose games have finished.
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

        // Show a confirmation page before deleting a prediction record.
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

        // Delete one prediction record while keeping its game.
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

        // Load history records together with game and team names for display.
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

        // Load one record and its related game and teams.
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

        // Show accuracy after updating results for completed games.
        public async Task<IActionResult> Accuracy()
        {
            var userId = CurrentUserId;
            await _predictionService.UpdateCompletedPredictionsAsync(userId);

            var accuracy =
                await _predictionService.GetPredictionAccuracyAsync(userId);

            return View(accuracy);
        }

        private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("The signed-in account has no user identifier.");

        private IQueryable<PredictionRecord> OwnedPredictions()
        {
            var userId = CurrentUserId;
            return _context.PredictionRecords.Where(prediction => prediction.UserId == userId);
        }
    }
}
