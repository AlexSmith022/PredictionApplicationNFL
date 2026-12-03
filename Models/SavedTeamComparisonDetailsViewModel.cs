namespace NFLPredictions.Models
{
    /// <summary>Gives the details page the saved comparison and both teams' current statistics.</summary>
    public class SavedTeamComparisonDetailsViewModel
    {
        /// <summary>The saved comparison chosen by the user.</summary>
        public SavedTeamComparison Comparison { get; set; } = null!;

        /// <summary>The current statistics for the first team.</summary>
        public TeamStatistics FirstTeamStatistics { get; set; } = null!;

        /// <summary>The current statistics for the second team.</summary>
        public TeamStatistics SecondTeamStatistics { get; set; } = null!;
    }
}