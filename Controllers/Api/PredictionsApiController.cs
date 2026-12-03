using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NFLPredictions.Data;
using NFLPredictions.Models;

namespace NFLPredictions.Controllers.Api
{
    /// <summary>Manages saved predictions belonging to the signed-in account.</summary>
    [ApiController]
    [Route("api/predictions")]
    [Authorize]
    public class PredictionsApiController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        /// <summary>Uses the database to load and save account predictions.</summary>
        /// <param name="context">The database context used by this component.</param>
        public PredictionsApiController(ApplicationDbContext context)
        {
            _context = context;
        }

        /// <summary>Read the signed-in user's saved predictions with their game and team names.</summary>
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

        /// <summary>Read one saved prediction by its database ID.</summary>
        /// <param name="id">The saved prediction's database ID.</param>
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

        /// <summary>Saves a prediction for an existing game under the signed-in account.</summary>
        /// <param name="request">The matchup, pick, probabilities, and method submitted in the request.</param>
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

        /// <summary>Updates a saved prediction whose result has yet to be recorded.</summary>
        /// <param name="id">The saved prediction's database ID.</param>
        /// <param name="request">The matchup, pick, probabilities, and method submitted in the request.</param>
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

        /// <summary>Delete one saved prediction without deleting its game.</summary>
        /// <param name="id">The saved prediction's database ID.</param>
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

        /// <summary>The ID of the signed-in account.</summary>
        private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("The signed-in account has no user identifier.");

        /// <summary>Builds the query for records owned by the signed-in account.</summary>
        private IQueryable<PredictionRecord> OwnedPredictions()
        {
            var userId = CurrentUserId;
            return _context.PredictionRecords.Where(prediction => prediction.UserId == userId);
        }

        /// <summary>Load the selected game and both teams for validation and API responses.</summary>
        /// <param name="gameId">The database ID of the game.</param>
        private Task<NflGame?> GetGameAsync(int gameId)
        {
            return _context.Games
                .Include(game => game.HomeTeam)
                .Include(game => game.AwayTeam)
                .FirstOrDefaultAsync(game => game.Id == gameId);
        }

        /// <summary>Ensure the selected winner belongs to the game and probabilities total 100%.</summary>
        /// <param name="game">The game being read, validated, or updated.</param>
        /// <param name="request">The matchup, pick, probabilities, and method submitted in the request.</param>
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

        /// <summary>Return prediction fields without exposing EF tracking details.</summary>
        /// <param name="prediction">The saved prediction to represent in the response.</param>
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

    /// <summary>Fields accepted when creating or updating a prediction.</summary>
    public sealed class PredictionRequest
    {
        /// <summary>The game's database ID.</summary>
        [Range(1, int.MaxValue)]
        public int GameId { get; set; }

        /// <summary>The name of the team picked to win.</summary>
        [Required]
        [StringLength(100)]
        public string PredictedWinner { get; set; } = string.Empty;

        /// <summary>The home team's estimated chance to win on a 0 to 100 scale.</summary>
        [Range(0, 100)]
        public double HomeWinProbability { get; set; }

        /// <summary>The visiting team's estimated chance to win on a 0 to 100 scale.</summary>
        [Range(0, 100)]
        public double AwayWinProbability { get; set; }

        /// <summary>The name of the method used to make the prediction.</summary>
        [Required]
        [StringLength(100)]
        public string PredictionMethod { get; set; } = "Weighted Formula";
    }

    /// <summary>Fields returned by the prediction API.</summary>
    /// <param name="Id">The database ID.</param>
    /// <param name="GameId">The game's database ID.</param>
    /// <param name="AwayTeam">The visiting team.</param>
    /// <param name="HomeTeam">The team playing at home.</param>
    /// <param name="PredictedWinner">The name of the team picked to win.</param>
    /// <param name="HomeWinProbability">The home team's estimated chance to win on a 0 to 100 scale.</param>
    /// <param name="AwayWinProbability">The visiting team's estimated chance to win on a 0 to 100 scale.</param>
    /// <param name="PredictionMethod">The name of the method used to make the prediction.</param>
    /// <param name="CreatedAt">The UTC time when the record was created.</param>
    /// <param name="WasCorrect">Whether the saved pick was correct, or null until it has been scored.</param>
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
