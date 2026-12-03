namespace NFLPredictions.Models
{
    /// <summary>Contains a model forecast and the statistics used to explain it.</summary>
    public class GamePrediction
    {
        /// <summary>The game's database ID.</summary>
        public int GameId { get; set; }

        /// <summary>The home team's name.</summary>
        public string HomeTeamName { get; set; } = string.Empty;

        /// <summary>The visiting team's name.</summary>
        public string AwayTeamName { get; set; } = string.Empty;

        /// <summary>The name of the team picked to win.</summary>
        public string PredictedWinner { get; set; } = string.Empty;

        /// <summary>The home team's estimated chance to win on a 0 to 100 scale.</summary>
        public double HomeWinProbability { get; set; }

        /// <summary>The visiting team's estimated chance to win on a 0 to 100 scale.</summary>
        public double AwayWinProbability { get; set; }

        /// <summary>The explanations shown with the forecast.</summary>
        public List<string> Reasoning { get; set; } = new();

        /// <summary>The name of the method used to make the prediction.</summary>
        public string PredictionMethod { get; set; } = PredictionRecord.ModelPredictionMethod;
    }
}
