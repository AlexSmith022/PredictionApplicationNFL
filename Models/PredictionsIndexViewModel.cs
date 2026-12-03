namespace NFLPredictions.Models
{
    /// <summary>Carries upcoming matchups, past results, filters, and table sort orders.</summary>
    /// <param name="UpcomingGames">The scheduled upcoming games for the active filters.</param>
    /// <param name="PastGames">The page of past matchups with any saved picks.</param>
    /// <param name="ResultsPage">The current page of past games.</param>
    /// <param name="TotalResultsPages">The number of pages of past results.</param>
    /// <param name="Filters">The filter choices and currently selected values.</param>
    /// <param name="UpcomingSort">The active sort order for upcoming games.</param>
    /// <param name="PastSort">The active sort order for past games.</param>
    public sealed record PredictionsIndexViewModel(
        IReadOnlyList<NflGame> UpcomingGames,
        IReadOnlyList<PastPredictionGame> PastGames,
        int ResultsPage,
        int TotalResultsPages,
        GameFilterOptions Filters,
        GameSort UpcomingSort,
        GameSort PastSort);

    /// <summary>Pairs a past game with the user's most recent saved pick for it.</summary>
    public sealed class PastPredictionGame
    {
        /// <summary>The completed or past game displayed in the row.</summary>
        public required NflGame Game { get; init; }
        /// <summary>The user's latest saved pick for the game, if one exists.</summary>
        public string? PredictedWinner { get; init; }
    }
}
