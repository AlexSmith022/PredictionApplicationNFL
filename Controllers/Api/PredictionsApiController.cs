using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NFLPredictions.Data;
using NFLPredictions.Models;

namespace NFLPredictions.Controllers.Api
{
    [ApiController]
    [Route("api/predictions")]
    [Authorize]
    public class PredictionsApiController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public PredictionsApiController(ApplicationDbContext context)
        {
            _context = context;
        }

        // Read the signed-in user's saved predictions with their game and team names.
        [HttpGet]
        public async Task<ActionResult<IEnumerable<PredictionResponse>>> GetAll()
        {
            var predictions = await OwnedPredictions()
                .AsNoTracking()
                .Include(prediction => prediction.Game)
                    .ThenInclude(game => game.HomeTeam)
                .Include(prediction => prediction.Game)
                    .ThenInclude(game => game.AwayTeam)
                .OrderByDescending(prediction => prediction.CreatedAt)
                .ToListAsync();

            return Ok(predictions.Select(ToResponse));
        }

        // Read one saved prediction by its database ID.
        [HttpGet("{id:int}")]
        public async Task<ActionResult<PredictionResponse>> GetById(int id)
        {
            var prediction = await OwnedPredictions()
                .AsNoTracking()
                .Include(item => item.Game)
                    .ThenInclude(game => game.HomeTeam)
                .Include(item => item.Game)
                    .ThenInclude(game => game.AwayTeam)
                .FirstOrDefaultAsync(item => item.Id == id);

            if (prediction == null)
            {
                return NotFound();
            }

            return Ok(ToResponse(prediction));
        }

        // Create a prediction for an existing game.
        [HttpPost]
        public async Task<ActionResult<PredictionResponse>> Create(
            PredictionRequest request)
        {
            var game = await GetGameAsync(request.GameId);

            if (game == null)
            {
                return NotFound("The selected game could not be found.");
            }

            var validationError = ValidatePrediction(game, request);
            if (validationError != null)
            {
                return BadRequest(validationError);
            }

            var prediction = new PredictionRecord
            {
                UserId = CurrentUserId,
                GameId = game.Id,
                Game = game,
                PredictedWinner = request.PredictedWinner.Trim(),
                HomeWinProbability = request.HomeWinProbability,
                AwayWinProbability = request.AwayWinProbability,
                PredictionMethod = request.PredictionMethod.Trim(),
                CreatedAt = DateTime.UtcNow
            };

            _context.PredictionRecords.Add(prediction);
            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetById),
                new { id = prediction.Id },
                ToResponse(prediction));
        }

        // Update a prediction that has not yet been scored.
        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(
            int id,
            PredictionRequest request)
        {
            var prediction = await OwnedPredictions()
                .Include(item => item.Game)
                    .ThenInclude(game => game.HomeTeam)
                .Include(item => item.Game)
                    .ThenInclude(game => game.AwayTeam)
                .FirstOrDefaultAsync(item => item.Id == id);

            if (prediction == null)
            {
                return NotFound();
            }

            // Keep completed results unchanged so accuracy history stays reliable.
            if (prediction.WasCorrect.HasValue)
            {
                return Conflict("A completed prediction cannot be edited.");
            }

            var game = await GetGameAsync(request.GameId);

            if (game == null)
            {
                return NotFound("The selected game could not be found.");
            }

            var validationError = ValidatePrediction(game, request);
            if (validationError != null)
            {
                return BadRequest(validationError);
            }

            prediction.GameId = game.Id;
            prediction.Game = game;
            prediction.PredictedWinner = request.PredictedWinner.Trim();
            prediction.HomeWinProbability = request.HomeWinProbability;
            prediction.AwayWinProbability = request.AwayWinProbability;
            prediction.PredictionMethod = request.PredictionMethod.Trim();

            await _context.SaveChangesAsync();

            return NoContent();
        }

        // Delete one saved prediction without deleting its game.
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var prediction = await OwnedPredictions().FirstOrDefaultAsync(record => record.Id == id);

            if (prediction == null)
            {
                return NotFound();
            }

            _context.PredictionRecords.Remove(prediction);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("The signed-in account has no user identifier.");

        private IQueryable<PredictionRecord> OwnedPredictions()
        {
            var userId = CurrentUserId;
            return _context.PredictionRecords.Where(prediction => prediction.UserId == userId);
        }

        // Load the selected game and both teams for validation and API responses.
        private Task<NflGame?> GetGameAsync(int gameId)
        {
            return _context.Games
                .Include(game => game.HomeTeam)
                .Include(game => game.AwayTeam)
                .FirstOrDefaultAsync(game => game.Id == gameId);
        }

        // Ensure the selected winner belongs to the game and probabilities total 100%.
        private static string? ValidatePrediction(
            NflGame game,
            PredictionRequest request)
        {
            var winnerIsInGame =
                string.Equals(
                    request.PredictedWinner.Trim(),
                    game.HomeTeam.Name,
                    StringComparison.OrdinalIgnoreCase)
                || string.Equals(
                    request.PredictedWinner.Trim(),
                    game.AwayTeam.Name,
                    StringComparison.OrdinalIgnoreCase);

            if (!winnerIsInGame)
            {
                return "The predicted winner must be one of the teams in the selected game.";
            }

            if (Math.Abs(
                    request.HomeWinProbability
                    + request.AwayWinProbability
                    - 100) > 0.1)
            {
                return "Home and away win probabilities must total 100%.";
            }

            return null;
        }

        // Return prediction fields without exposing EF tracking details.
        private static PredictionResponse ToResponse(
            PredictionRecord prediction)
        {
            return new PredictionResponse(
                prediction.Id,
                prediction.GameId,
                prediction.Game.AwayTeam.Name,
                prediction.Game.HomeTeam.Name,
                prediction.PredictedWinner,
                prediction.HomeWinProbability,
                prediction.AwayWinProbability,
                prediction.PredictionMethod,
                prediction.CreatedAt,
                prediction.WasCorrect);
        }
    }

    // Fields accepted when creating or updating a prediction.
    public sealed class PredictionRequest
    {
        [Range(1, int.MaxValue)]
        public int GameId { get; set; }

        [Required]
        [StringLength(100)]
        public string PredictedWinner { get; set; } = string.Empty;

        [Range(0, 100)]
        public double HomeWinProbability { get; set; }

        [Range(0, 100)]
        public double AwayWinProbability { get; set; }

        [Required]
        [StringLength(100)]
        public string PredictionMethod { get; set; } = "Weighted Formula";
    }

    // Fields returned by the prediction API.
    public sealed record PredictionResponse(
        int Id,
        int GameId,
        string AwayTeam,
        string HomeTeam,
        string PredictedWinner,
        double? HomeWinProbability,
        double? AwayWinProbability,
        string PredictionMethod,
        DateTime CreatedAt,
        bool? WasCorrect);
}
