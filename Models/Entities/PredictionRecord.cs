
using System.ComponentModel.DataAnnotations;

namespace NFLPredictions.Models
{
    /// <summary>Stores a user's pick or a saved model forecast for a game.</summary>
    public class PredictionRecord
    {
        /// <summary>The method stored with a forecast from the site's model.</summary>
        public const string ModelPredictionMethod = "Weighted Formula";

        /// <summary>The database ID.</summary>
        public int Id { get; set; }

        /// <summary>The owning account ID, or null for records saved before ownership was added.</summary>
        public string? UserId { get; set; }

        /// <summary>The game's database ID.</summary>
        public int GameId { get; set; }

        /// <summary>The matchup associated with the record.</summary>
        public NflGame Game { get; set; } = null!;

        /// <summary>The name of the team picked to win.</summary>
        [Required]
        public string PredictedWinner { get; set; } = string.Empty;

        /// <summary>The model's home win probability as a percentage, if stored.</summary>
        public double? HomeWinProbability { get; set; }

        /// <summary>The model's away win probability as a percentage, if stored.</summary>
        public double? AwayWinProbability { get; set; }

        /// <summary>The name of the method used to make the prediction.</summary>
        [Required]
        public string PredictionMethod { get; set; } = ModelPredictionMethod;

        /// <summary>The UTC time when the record was created.</summary>
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        /// <summary>Whether the saved pick was correct, or null until it has been scored.</summary>
        public bool? WasCorrect { get; set; }
    }
}
