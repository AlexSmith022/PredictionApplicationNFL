namespace NFLPredictions.Models
{
    public sealed record PredictionsIndexViewModel(
        IReadOnlyList<NflGame> UpcomingGames,
        IReadOnlyList<CompletedPredictionGame> CompletedGames,
        int ResultsPage,
        int TotalResultsPages);

    public sealed record CompletedPredictionGame(NflGame Game, string? PredictedWinner);
}
