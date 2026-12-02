namespace NFLPredictions.Models
{
    // Holds the comparison's selected teams and the choices shown in the edit form.
    public class EditTeamComparisonViewModel
    {
        public int Id { get; set; }

        public int FirstTeamId { get; set; }

        public int SecondTeamId { get; set; }

        // Used to populate both team dropdowns.
        public List<TeamStatistics> Teams { get; set; } = new();
    }
}