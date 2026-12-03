namespace NFLPredictions.Models
{
    /// <summary>Contains overall, recent, and venue-specific statistics calculated from finished games.</summary>
    public class TeamStatistics
    {
        /// <summary>The team's database ID.</summary>
        public int TeamId { get; set; }

        /// <summary>The full name of the team these statistics describe.</summary>
        public string TeamName { get; set; } = string.Empty;

        /// <summary>The team's short code.</summary>
        public string Abbreviation { get; set; } = string.Empty;

        // Overall season statistics.
        /// <summary>The number of finished games included in the statistics.</summary>
        public int GamesPlayed { get; set; }

        /// <summary>The number of games the team won.</summary>
        public int Wins { get; set; }

        /// <summary>The number of games the team lost.</summary>
        public int Losses { get; set; }

        /// <summary>The number of games that ended in a tie.</summary>
        public int Ties { get; set; }

        /// <summary>The team's win rate as a fraction from 0 to 1.</summary>
        public double WinningPercentage { get; set; }

        /// <summary>The team's average points scored per game.</summary>
        public double AveragePointsScored { get; set; }

        /// <summary>The team's average points conceded per game.</summary>
        public double AveragePointsAllowed { get; set; }

        /// <summary>The total points scored by the team.</summary>
        public int TotalPointsScored { get; set; }

        /// <summary>The total points conceded by the team.</summary>
        public int TotalPointsAllowed { get; set; }

        /// <summary>The team's total points scored minus its total points allowed.</summary>
        public int PointDifferential { get; set; }

        // Recent performance: last five completed games.
        /// <summary>The win, loss, and tie labels for up to five recent games.</summary>
        public string RecentForm { get; set; } = string.Empty;

        /// <summary>The number of games included in the recent form calculation.</summary>
        public int RecentGamesPlayed { get; set; }

        /// <summary>The number of wins in the recent games.</summary>
        public int RecentWins { get; set; }

        /// <summary>The number of losses in the recent games.</summary>
        public int RecentLosses { get; set; }

        /// <summary>The number of ties in the recent games.</summary>
        public int RecentTies { get; set; }

        /// <summary>The win rate over the recent games as a fraction from 0 to 1.</summary>
        public double RecentWinningPercentage { get; set; }

        /// <summary>The team's average points scored over the recent games.</summary>
        public double RecentAveragePointsScored { get; set; }

        /// <summary>The team's average points conceded over the recent games.</summary>
        public double RecentAveragePointsAllowed { get; set; }


        // Home and away performance.
        /// <summary>The number of finished home games in the statistics.</summary>
        public int HomeGamesPlayed { get; set; }
        /// <summary>The number of home wins.</summary>
        public int HomeWins { get; set; }
        /// <summary>The home win rate as a fraction from 0 to 1.</summary>
        public double HomeWinningPercentage { get; set; }

        /// <summary>The number of finished away games in the statistics.</summary>
        public int AwayGamesPlayed { get; set; }
        /// <summary>The number of away wins.</summary>
        public int AwayWins { get; set; }
        /// <summary>The away win rate as a fraction from 0 to 1.</summary>
        public double AwayWinningPercentage { get; set; }
    }
}