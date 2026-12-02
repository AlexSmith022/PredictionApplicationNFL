namespace NFLPredictions.Models
{
    public class PredictionAccuracy
    {
        public int TotalPredictions { get; set; }

        public int CorrectPredictions { get; set; }

        public int IncorrectPredictions { get; set; }

        public double AccuracyPercentage { get; set; }
    }
}