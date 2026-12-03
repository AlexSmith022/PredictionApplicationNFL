namespace NFLPredictions.Models
{
    public sealed record PredictionAccuracy(int TotalPredictions, int CorrectPredictions)
    {
        public int IncorrectPredictions => TotalPredictions - CorrectPredictions;

        public double? AccuracyPercentage => TotalPredictions == 0
            ? null
            : (double)CorrectPredictions / TotalPredictions * 100;
    }

    public sealed record PredictionAccuracyViewModel(
        PredictionAccuracy UserPicks,
        PredictionAccuracy ModelPicks,
        int? Season,
        int? Week,
        IReadOnlyList<int> Seasons,
        IReadOnlyList<int> Weeks);
}
