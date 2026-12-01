namespace NFLPredictions.Models
{
    // Stores the two teams chosen for a saved comparison.
    // Team statistics are calculated from the current game data when viewed.
    public class SavedTeamComparison
    {
        public int Id { get; set; }

        public string? UserId { get; set; }

        public int FirstTeamId { get; set; }
        public Team FirstTeam { get; set; } = null!;

        public int SecondTeamId { get; set; }
        public Team SecondTeam { get; set; } = null!;

        // UTC keeps saved timestamps consistent across computers and time zones.
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
