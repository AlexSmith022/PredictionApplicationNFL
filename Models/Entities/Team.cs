using System.ComponentModel.DataAnnotations;

namespace NFLPredictions.Models
{
    /// <summary>Stores the identifying details of an NFL team and its games.</summary>
    public class Team
    {
        /// <summary>The database ID.</summary>
        public int Id { get; set; }

        /// <summary>The ID assigned by BALLDONTLIE.</summary>
        public int BallDontLieId { get; set; }

        /// <summary>The team's full name.</summary>
        [Required]
        public string Name { get; set; } = string.Empty;

        /// <summary>The team's short code.</summary>
        public string Abbreviation { get; set; } = string.Empty;

        /// <summary>The city or region the team represents.</summary>
        public string Location { get; set; } = string.Empty;

        /// <summary>The team's conference.</summary>
        public string Conference { get; set; } = string.Empty;

        /// <summary>The team's division.</summary>
        public string Division { get; set; } = string.Empty;

        /// <summary>The games in which the team was the home team.</summary>
        public ICollection<NflGame> HomeGames { get; set; }
            = new List<NflGame>();

        /// <summary>The games in which the team was the visiting team.</summary>
        public ICollection<NflGame> AwayGames { get; set; }
            = new List<NflGame>();
    }
}