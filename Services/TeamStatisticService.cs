
using Microsoft.EntityFrameworkCore;
using NFLPredictions.Data;
using NFLPredictions.Models;

namespace NFLPredictions.Services
{
    public class TeamStatisticsService
    {
        private readonly ApplicationDbContext _context;

        public TeamStatisticsService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<TeamStatistics>> GetAllTeamStatisticsAsync()
        {
            // Retrieve completed games from the database.
            var games = await _context.Games
                .Include(g => g.HomeTeam)
                .Include(g => g.AwayTeam)
                .Where(g =>
                    g.HomeTeamScore.HasValue &&
                    g.AwayTeamScore.HasValue &&
                    g.StatusState == "final")
                .ToListAsync();

            // Retrieve all NFL teams.
            var teams = await _context.Teams
                .OrderBy(t => t.Name)
                .ToListAsync();

            var statistics = new List<TeamStatistics>();

            foreach (var team in teams)
            {
                // Find all completed games involving this team.
                var teamGames = games
                    .Where(g =>
                        g.HomeTeamId == team.Id ||
                        g.AwayTeamId == team.Id)
                    .OrderBy(g => g.Date)
                    .ToList();

                // Overall statistics.
                int wins = 0;
                int losses = 0;
                int ties = 0;
                int pointsScored = 0;
                int pointsAllowed = 0;

                // Home performance.
                int homeGamesPlayed = 0;
                int homeWins = 0;

                // Away performance.
                int awayGamesPlayed = 0;
                int awayWins = 0;

                foreach (var game in teamGames)
                {
                    int teamScore;
                    int opponentScore;

                    if (game.HomeTeamId == team.Id)
                    {
                        teamScore = game.HomeTeamScore!.Value;
                        opponentScore = game.AwayTeamScore!.Value;

                        homeGamesPlayed++;

                        if (teamScore > opponentScore)
                        {
                            homeWins++;
                        }
                    }
                    else
                    {
                        teamScore = game.AwayTeamScore!.Value;
                        opponentScore = game.HomeTeamScore!.Value;

                        awayGamesPlayed++;

                        if (teamScore > opponentScore)
                        {
                            awayWins++;
                        }
                    }

                    pointsScored += teamScore;
                    pointsAllowed += opponentScore;

                    if (teamScore > opponentScore)
                    {
                        wins++;
                    }
                    else if (teamScore < opponentScore)
                    {
                        losses++;
                    }
                    else
                    {
                        ties++;
                    }
                }

                int gamesPlayed = teamGames.Count;

                double winningPercentage = gamesPlayed > 0
                    ? (wins + (ties * 0.5)) / gamesPlayed
                    : 0;

                double averagePointsScored = gamesPlayed > 0
                    ? (double)pointsScored / gamesPlayed
                    : 0;

                double averagePointsAllowed = gamesPlayed > 0
                    ? (double)pointsAllowed / gamesPlayed
                    : 0;

                // Calculate home and away winning percentages.
                double homeWinningPercentage = homeGamesPlayed > 0
                    ? (double)homeWins / homeGamesPlayed
                    : 0;

                double awayWinningPercentage = awayGamesPlayed > 0
                    ? (double)awayWins / awayGamesPlayed
                    : 0;

                // Get the team's five most recent completed games.
                var recentGames = teamGames
                    .OrderByDescending(g => g.Date)
                    .Take(5)
                    .OrderBy(g => g.Date)
                    .ToList();

                int recentWins = 0;
                int recentLosses = 0;
                int recentTies = 0;

                int recentPointsScored = 0;
                int recentPointsAllowed = 0;

                var recentResults = new List<string>();

                foreach (var game in recentGames)
                {
                    int teamScore;
                    int opponentScore;

                    if (game.HomeTeamId == team.Id)
                    {
                        teamScore = game.HomeTeamScore!.Value;
                        opponentScore = game.AwayTeamScore!.Value;
                    }
                    else
                    {
                        teamScore = game.AwayTeamScore!.Value;
                        opponentScore = game.HomeTeamScore!.Value;
                    }

                    recentPointsScored += teamScore;
                    recentPointsAllowed += opponentScore;

                    if (teamScore > opponentScore)
                    {
                        recentWins++;
                        recentResults.Add("W");
                    }
                    else if (teamScore < opponentScore)
                    {
                        recentLosses++;
                        recentResults.Add("L");
                    }
                    else
                    {
                        recentTies++;
                        recentResults.Add("T");
                    }
                }

                int recentGamesPlayed = recentGames.Count;

                double recentWinningPercentage = recentGamesPlayed > 0
                    ? (recentWins + (recentTies * 0.5)) / recentGamesPlayed
                    : 0;

                double recentAveragePointsScored = recentGamesPlayed > 0
                    ? (double)recentPointsScored / recentGamesPlayed
                    : 0;

                double recentAveragePointsAllowed = recentGamesPlayed > 0
                    ? (double)recentPointsAllowed / recentGamesPlayed
                    : 0;

                // Add the calculated statistics for this team.
                statistics.Add(new TeamStatistics
                {
                    TeamId = team.Id,
                    TeamName = team.Name,
                    Abbreviation = team.Abbreviation,

                    // Overall statistics.
                    GamesPlayed = gamesPlayed,
                    Wins = wins,
                    Losses = losses,
                    Ties = ties,
                    WinningPercentage = winningPercentage,
                    AveragePointsScored = averagePointsScored,
                    AveragePointsAllowed = averagePointsAllowed,
                    TotalPointsScored = pointsScored,
                    TotalPointsAllowed = pointsAllowed,
                    PointDifferential = pointsScored - pointsAllowed,

                    // Recent performance.
                    RecentForm = string.Join("-", recentResults),
                    RecentGamesPlayed = recentGamesPlayed,
                    RecentWins = recentWins,
                    RecentLosses = recentLosses,
                    RecentTies = recentTies,
                    RecentWinningPercentage = recentWinningPercentage,
                    RecentAveragePointsScored = recentAveragePointsScored,
                    RecentAveragePointsAllowed = recentAveragePointsAllowed,

                    // Home performance.
                    HomeGamesPlayed = homeGamesPlayed,
                    HomeWins = homeWins,
                    HomeWinningPercentage = homeWinningPercentage,

                    // Away performance.
                    AwayGamesPlayed = awayGamesPlayed,
                    AwayWins = awayWins,
                    AwayWinningPercentage = awayWinningPercentage
                });
            }

            return statistics;
        }
    }
}
