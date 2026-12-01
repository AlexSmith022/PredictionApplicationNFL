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

        // Read upcoming games so a fan can choose a matchup.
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

        // Generate and save a prediction for the selected game.
        public async Task<IActionResult> Details(int id)
        {
            try
            {
                // The service calculates the forecast and saves its record.
                var prediction =
                    await _predictionService.GetPredictionAsync(id);

                return View(prediction);
            }
            catch (InvalidOperationException)
            {
                return NotFound();
            }
        }

        // Read all saved prediction records for the history page.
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
                await _predictionService.UpdateCompletedPredictionsAsync();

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
            var prediction = await _context.PredictionRecords.FindAsync(id);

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
            return _context.PredictionRecords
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
            return _context.PredictionRecords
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
            await _predictionService.UpdateCompletedPredictionsAsync();

            var accuracy =
                await _predictionService.GetPredictionAccuracyAsync();

            return View(accuracy);
        }
    }
}