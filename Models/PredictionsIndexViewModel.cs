namespace NFLPredictions.Models
{
    public sealed record PredictionsIndexViewModel(
        IReadOnlyList<NflGame> UpcomingGames,
        IReadOnlyList<PastPredictionGame> PastGames,
        int ResultsPage,
        int TotalResultsPages,
        GameFilterOptions Filters,
        GameSort UpcomingSort,
        GameSort PastSort);

    public sealed class PastPredictionGame
    {
        public required NflGame Game { get; init; }
        public string? PredictedWinner { get; init; }
    }
}
