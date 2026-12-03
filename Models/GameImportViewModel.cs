using System.ComponentModel.DataAnnotations;

namespace NFLPredictions.Models
{
    /// <summary>Describes the NFL season and week selected for a game import.</summary>
    public class GameImportViewModel
    {
        /// <summary>The NFL season to import.</summary>
        [Required, Range(1920, 9999)]
        public int? Season { get; set; }

        /// <summary>The week to import from the selected season.</summary>
        [Required, Range(1, 30)]
        public int? Week { get; set; }
    }
}
