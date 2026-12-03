using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace NFLPredictions.Models
{
    // Holds the fields the fan can enter when making or editing a prediction.
    public class PredictionRecordFormViewModel
    {
        [Range(1, int.MaxValue, ErrorMessage = "Select a game.")]
        public int GameId { get; set; }

        [Required(ErrorMessage = "Choose which team you think will win.")]
        public string PredictedWinner { get; set; } = string.Empty;

        // The controller fills this list for the game dropdown.
        // It is display data, not a field the user submits.
        [ValidateNever]
        public List<NflGame> Games { get; set; } = new();
    }
}
