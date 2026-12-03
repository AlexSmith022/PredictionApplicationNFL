using System.ComponentModel.DataAnnotations;

namespace NFLPredictions.Models
{
    /// <summary>Editable game fields shared by the game forms and REST API.</summary>
    public sealed class GameRequest
    {
        /// <summary>The ID assigned by BALLDONTLIE.</summary>
        [Range(1, int.MaxValue)]
        public int BallDontLieId { get; set; }

        /// <summary>The year in which the NFL season began.</summary>
        [Range(1900, 9999)]
        public int Season { get; set; }

        /// <summary>The NFL week number.</summary>
        [Range(1, 30)]
        public int Week { get; set; }

        /// <summary>The scheduled kickoff time.</summary>
        [Required(ErrorMessage = "Enter the kickoff time.")]
        public DateTimeOffset? Date { get; set; }

        /// <summary>The status text shown to users.</summary>
        [Required, StringLength(100)]
        public string Status { get; set; } = string.Empty;

        /// <summary>The short game state used to identify finished games.</summary>
        [Required, StringLength(50)]
        public string StatusState { get; set; } = string.Empty;

        /// <summary>Whether the game is part of the playoffs.</summary>
        public bool Postseason { get; set; }

        /// <summary>The recorded home score, if available.</summary>
        [Range(0, 100)]
        public int? HomeTeamScore { get; set; }

        /// <summary>The recorded away score, if available.</summary>
        [Range(0, 100)]
        public int? AwayTeamScore { get; set; }

        /// <summary>The home team's database ID.</summary>
        [Range(1, int.MaxValue)]
        public int HomeTeamId { get; set; }

        /// <summary>The visiting team's database ID.</summary>
        [Range(1, int.MaxValue)]
        public int AwayTeamId { get; set; }

        /// <summary>Prepares an existing game's values for the edit form.</summary>
        /// <param name="game">The game being edited.</param>
        public static GameRequest FromGame(NflGame game) => new()
        {
            BallDontLieId = game.BallDontLieId,
            Season = game.Season,
            Week = game.Week,
            Date = game.Date.ToLocalTime(),
            Status = game.Status,
            StatusState = game.StatusState,
            Postseason = game.Postseason,
            HomeTeamScore = game.HomeTeamScore,
            AwayTeamScore = game.AwayTeamScore,
            HomeTeamId = game.HomeTeamId,
            AwayTeamId = game.AwayTeamId
        };

        /// <summary>Copies the validated fields onto a game and stores kickoff in UTC.</summary>
        /// <param name="game">The game being created or updated.</param>
        public void ApplyTo(NflGame game)
        {
            game.BallDontLieId = BallDontLieId;
            game.Season = Season;
            game.Week = Week;
            game.Date = Date!.Value.ToUniversalTime();
            game.Status = Status.Trim();
            game.StatusState = StatusState.Trim();
            game.Postseason = Postseason;
            game.HomeTeamScore = HomeTeamScore;
            game.AwayTeamScore = AwayTeamScore;
            game.HomeTeamId = HomeTeamId;
            game.AwayTeamId = AwayTeamId;
        }
    }
}
