namespace NFLPredictions.Models
{
    /// <summary>Holds the comparison's selected teams and the choices shown in the edit form.</summary>
    public class EditTeamComparisonViewModel
    {
        /// <summary>The database ID.</summary>
        public int Id { get; set; }

        /// <summary>The database ID of the first team in the comparison.</summary>
        public int FirstTeamId { get; set; }

        /// <summary>The database ID of the second team in the comparison.</summary>
        public int SecondTeamId { get; set; }

        // Used to populate both team dropdowns.
        /// <summary>The team choices displayed to the user.</summary>
        public List<TeamStatistics> Teams { get; set; } = new();
    }
}