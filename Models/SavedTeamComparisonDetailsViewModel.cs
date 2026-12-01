namespace NFLPredictions.Models
{
    // Gives the details page the saved comparison and both teams' current statistics.
    public class SavedTeamComparisonDetailsViewModel
    {
        public SavedTeamComparison Comparison { get; set; } = null!;

        public TeamStatistics FirstTeamStatistics { get; set; } = null!;

        public TeamStatistics SecondTeamStatistics { get; set; } = null!;
    }
}