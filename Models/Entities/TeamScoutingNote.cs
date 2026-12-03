using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace NFLPredictions.Models
{
    /// <summary>A scouting note created by a signed-in user for an official NFL team.</summary>
    public class TeamScoutingNote
    {
        /// <summary>The database ID.</summary>
        public int Id { get; set; }

        /// <summary>The team's database ID.</summary>
        [Range(1, int.MaxValue, ErrorMessage = "Select a team.")]
        public int TeamId { get; set; }

        /// <summary>The team the note is about.</summary>
        [ValidateNever]
        public Team Team { get; set; } = null!;

        /// <summary>The ID of the account that owns the record.</summary>
        [Required]
        public string UserId { get; set; } = string.Empty;

        /// <summary>The heading of the scouting note.</summary>
        [Required]
        [StringLength(100, ErrorMessage = "The title must be 100 characters or fewer.")]
        public string Title { get; set; } = string.Empty;

        /// <summary>The text of the scouting note.</summary>
        [Required]
        [StringLength(2000, ErrorMessage = "The note must be 2,000 characters or fewer.")]
        public string Note { get; set; } = string.Empty;

        /// <summary>The UTC time when the record was created.</summary>
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        /// <summary>The UTC time when the note was last changed.</summary>
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}