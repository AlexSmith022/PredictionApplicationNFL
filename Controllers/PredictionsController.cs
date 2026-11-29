using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NFLPredictions.Data;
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

        // Displays upcoming games users can select.
        public async Task<IActionResult> Index()
        {
            var upcomingGames = await _context.Games
                .Include(g => g.HomeTeam)
                .Include(g => g.AwayTeam)
                .Where(g => g.Date > DateTimeOffset.UtcNow)
                .OrderBy(g => g.Date)
                .ToListAsync();

            return View(upcomingGames);
        }


    // Displays overall prediction accuracy.
public async Task<IActionResult> Accuracy()
{
    // Update results for games that have finished.
    await _predictionService.UpdateCompletedPredictionsAsync();

    var accuracy =
        await _predictionService.GetPredictionAccuracyAsync();

    return View(accuracy);
}

        // Displays previously saved predictions.
        // Displays previously saved predictions and updates completed results.
    public async Task<IActionResult> History()
        {
    // Check pending predictions against completed game results.
    await _predictionService.UpdateCompletedPredictionsAsync();

    var predictions = await _context.PredictionRecords
        .Include(p => p.Game)
            .ThenInclude(g => g.HomeTeam)
        .Include(p => p.Game)
            .ThenInclude(g => g.AwayTeam)
        .OrderByDescending(p => p.CreatedAt)
        .ToListAsync();

    return View(predictions);
        }

        // Displays a prediction for the selected game.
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
    }
}