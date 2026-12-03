namespace NFLPredictions.Models
{
    public class GamePrediction
    {
        public int GameId { get; set; }

        public string HomeTeamName { get; set; } = string.Empty;

        public string AwayTeamName { get; set; } = string.Empty;

        public string PredictedWinner { get; set; } = string.Empty;

        public double HomeWinProbability { get; set; }

        public double AwayWinProbability { get; set; }

        public List<string> Reasoning { get; set; } = new();

        public string PredictionMethod { get; set; } = PredictionRecord.ModelPredictionMethod;
    }
}
