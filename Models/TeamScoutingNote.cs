using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace NFLPredictions.Models
{
    // A scouting note created by a signed-in user for an official NFL team.
    public class TeamScoutingNote
    {
        public int Id { get; set; }

        // A valid team must be selected in the form.
        [Range(1, int.MaxValue, ErrorMessage = "Select a team.")]
        public int TeamId { get; set; }

        // The team is loaded by Entity Framework, not submitted in the form.
        [ValidateNever]
        public Team Team { get; set; } = null!;

        // The server assigns this ID to the signed-in user.
        [Required]
        public string UserId { get; set; } = string.Empty;

        [Required]
        [StringLength(100, ErrorMessage = "The title must be 100 characters or fewer.")]
        public string Title { get; set; } = string.Empty;

        [Required]
        [StringLength(2000, ErrorMessage = "The note must be 2,000 characters or fewer.")]
        public string Note { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    }
}