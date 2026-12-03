namespace NFLPredictions.Models
{
    /// <summary>Counts the correct predictions among finished picks.</summary>
    /// <param name="TotalPredictions">The total number of scored predictions.</param>
    /// <param name="CorrectPredictions">The number of predictions that matched the result.</param>
    public sealed record PredictionAccuracy(int TotalPredictions, int CorrectPredictions)
    {
        /// <summary>The number of scored picks that missed the result.</summary>
        public int IncorrectPredictions => TotalPredictions - CorrectPredictions;

        /// <summary>The percentage of scored picks that were correct, or null when there are none.</summary>
        public double? AccuracyPercentage => TotalPredictions == 0
            ? null
            : (double)CorrectPredictions / TotalPredictions * 100;
    }

    /// <summary>Carries personal and model accuracy with the selected filters.</summary>
    /// <param name="UserPicks">The signed-in user's accuracy statistics.</param>
    /// <param name="ModelPicks">The model's accuracy statistics.</param>
    /// <param name="Season">The year in which the NFL season began.</param>
    /// <param name="Week">The NFL week number.</param>
    /// <param name="Seasons">The available NFL season years.</param>
    /// <param name="Weeks">The available week choices or week summaries.</param>
    public sealed record PredictionAccuracyViewModel(
        PredictionAccuracy UserPicks,
        PredictionAccuracy ModelPicks,
        int? Season,
        int? Week,
        IReadOnlyList<int> Seasons,
        IReadOnlyList<int> Weeks);
}
