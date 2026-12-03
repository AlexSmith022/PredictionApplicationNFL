using System.ComponentModel.DataAnnotations;

namespace NFLPredictions.Models
{
    /// <summary>Stores an NFL matchup, its kickoff time, and any recorded scores.</summary>
    public class NflGame
    {
        /// <summary>The database ID.</summary>
        public int Id { get; set; }

        /// <summary>The ID assigned by BALLDONTLIE.</summary>
        public int BallDontLieId { get; set; }

        /// <summary>The year in which the NFL season began.</summary>
        public int Season { get; set; }

        /// <summary>The NFL week number.</summary>
        public int Week { get; set; }

        /// <summary>The scheduled kickoff time.</summary>
        public DateTimeOffset Date { get; set; }

        /// <summary>The status text shown to users.</summary>
        public string Status { get; set; } = string.Empty;

        /// <summary>The short game state used to identify finished games.</summary>
        public string StatusState { get; set; } = string.Empty;

        /// <summary>Whether the game is part of the playoffs.</summary>
        public bool Postseason { get; set; }

        /// <summary>The recorded home score, if available.</summary>
        public int? HomeTeamScore { get; set; }

        /// <summary>The recorded away score, if available.</summary>
        public int? AwayTeamScore { get; set; }

        /// <summary>The home team's database ID.</summary>
        public int HomeTeamId { get; set; }

        /// <summary>The team playing at home.</summary>
        public Team HomeTeam { get; set; } = null!;

        /// <summary>The visiting team's database ID.</summary>
        public int AwayTeamId { get; set; }

        /// <summary>The visiting team.</summary>
        public Team AwayTeam { get; set; } = null!;
    }
}