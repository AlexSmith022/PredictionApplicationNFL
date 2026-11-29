namespace NFLPredictions.Models
{
    public class TeamStatistics
    {
        public int TeamId { get; set; }

        public string TeamName { get; set; } = string.Empty;

        public string Abbreviation { get; set; } = string.Empty;

        // Overall season statistics.
        public int GamesPlayed { get; set; }

        public int Wins { get; set; }

        public int Losses { get; set; }

        public int Ties { get; set; }

        public double WinningPercentage { get; set; }

        public double AveragePointsScored { get; set; }

        public double AveragePointsAllowed { get; set; }

        public int TotalPointsScored { get; set; }

        public int TotalPointsAllowed { get; set; }

        public int PointDifferential { get; set; }

        // Recent performance: last five completed games.
        public string RecentForm { get; set; } = string.Empty;

        public int RecentGamesPlayed { get; set; }

        public int RecentWins { get; set; }

        public int RecentLosses { get; set; }

        public int RecentTies { get; set; }

        public double RecentWinningPercentage { get; set; }

        public double RecentAveragePointsScored { get; set; }

        public double RecentAveragePointsAllowed { get; set; }


        // Home and away performance.
        public int HomeGamesPlayed { get; set; }
        public int HomeWins { get; set; }
        public double HomeWinningPercentage { get; set; }

        public int AwayGamesPlayed { get; set; }
        public int AwayWins { get; set; }
        public double AwayWinningPercentage { get; set; }
    }
}