using System.ComponentModel.DataAnnotations;

namespace NFLPredictions.Models
{
    public class NflGame
    {
        public int Id { get; set; }

        public int BallDontLieId { get; set; }

        public int Season { get; set; }

        public int Week { get; set; }

        public DateTimeOffset Date { get; set; }

        public string Status { get; set; } = string.Empty;

        public string StatusState { get; set; } = string.Empty;

        public bool Postseason { get; set; }

        public int? HomeTeamScore { get; set; }

        public int? AwayTeamScore { get; set; }

        // Home team relationship.
        public int HomeTeamId { get; set; }

        public Team HomeTeam { get; set; } = null!;

        // Away team relationship.
        public int AwayTeamId { get; set; }

        public Team AwayTeam { get; set; } = null!;
    }
}