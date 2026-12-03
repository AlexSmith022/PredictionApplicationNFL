using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace NFLPredictions.Models
{
    /// <summary>Holds the fields the fan can enter when making or editing a prediction.</summary>
    public class PredictionRecordFormViewModel
    {
        /// <summary>The game's database ID.</summary>
        [Range(1, int.MaxValue, ErrorMessage = "Select a game.")]
        public int GameId { get; set; }

        /// <summary>The name of the team picked to win.</summary>
        [Required(ErrorMessage = "Choose which team you think will win.")]
        public string PredictedWinner { get; set; } = string.Empty;

        // The controller fills this list for the game dropdown.
        // It is display data, not a field the user submits.
        /// <summary>The games available for selection.</summary>
        [ValidateNever]
        public List<NflGame> Games { get; set; } = new();
    }
}
