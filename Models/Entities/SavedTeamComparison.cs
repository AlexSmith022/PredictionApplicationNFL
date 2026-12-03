namespace NFLPredictions.Models
{
    /// <summary>Stores the two teams chosen for a saved comparison. Team statistics are calculated from the current game data when viewed.</summary>
    public class SavedTeamComparison
    {
        /// <summary>The database ID.</summary>
        public int Id { get; set; }

        /// <summary>The owning account ID, or null for comparisons saved before ownership was added.</summary>
        public string? UserId { get; set; }

        /// <summary>The database ID of the first team in the comparison.</summary>
        public int FirstTeamId { get; set; }
        /// <summary>The first team in the comparison.</summary>
        public Team FirstTeam { get; set; } = null!;

        /// <summary>The database ID of the second team in the comparison.</summary>
        public int SecondTeamId { get; set; }
        /// <summary>The second team in the comparison.</summary>
        public Team SecondTeam { get; set; } = null!;

        /// <summary>The UTC time when the record was created.</summary>
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
