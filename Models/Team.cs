using System.ComponentModel.DataAnnotations;

namespace NFLPredictions.Models
{
    public class Team
    {
        public int Id { get; set; }

        public int BallDontLieId { get; set; }

        [Required]
        public string Name { get; set; } = string.Empty;

        public string Abbreviation { get; set; } = string.Empty;

        public string Location { get; set; } = string.Empty;

        public string Conference { get; set; } = string.Empty;

        public string Division { get; set; } = string.Empty;

        // Games where this team is the home team.
        public ICollection<NflGame> HomeGames { get; set; }
            = new List<NflGame>();

        // Games where this team is the away team.
        public ICollection<NflGame> AwayGames { get; set; }
            = new List<NflGame>();
    }
}