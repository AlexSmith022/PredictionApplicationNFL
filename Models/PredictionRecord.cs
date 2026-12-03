
using System.ComponentModel.DataAnnotations;

namespace NFLPredictions.Models
{
    public class PredictionRecord
    {
        public const string ModelPredictionMethod = "Weighted Formula";

        public int Id { get; set; }

        public string? UserId { get; set; }

        public int GameId { get; set; }

        public NflGame Game { get; set; } = null!;

        [Required]
        public string PredictedWinner { get; set; } = string.Empty;

        public double? HomeWinProbability { get; set; }

        public double? AwayWinProbability { get; set; }

        [Required]
        public string PredictionMethod { get; set; } = ModelPredictionMethod;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public bool? WasCorrect { get; set; }
    }
}
