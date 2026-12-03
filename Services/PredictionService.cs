
using Microsoft.EntityFrameworkCore;
using NFLPredictions.Data;
using NFLPredictions.Models;

namespace NFLPredictions.Services
{
    /// <summary>Calculates game forecasts and scores predictions against final results.</summary>
    public class PredictionService
    {
        private readonly ApplicationDbContext _context;
        private readonly TeamStatisticsService _statisticsService;

        /// <summary>Uses the local games and team statistics to produce forecasts.</summary>
        /// <param name="context">The database context used by this component.</param>
        /// <param name="statisticsService">The service that calculates team statistics.</param>
        public PredictionService(
            ApplicationDbContext context,
            TeamStatisticsService statisticsService)
        {
            _context = context;
            _statisticsService = statisticsService;
        }

        /// <summary>Forecasts a game's winner and saves the forecast when an account ID is supplied.</summary>
        /// <param name="gameId">The database ID of the game.</param>
        /// <param name="userId">The account to save the forecast for, or null to calculate it without saving.</param>
        /// <exception cref="InvalidOperationException">The game or its statistics are unavailable.</exception>
        public async Task<GamePrediction> GetPredictionAsync(int gameId, string? userId)
        {
            // Find the selected game and its two teams.
            var game = await _context.Games
                .Include(g => g.HomeTeam)
                .Include(g => g.AwayTeam)
                .FirstOrDefaultAsync(g => g.Id == gameId);

            if (game == null)
            {
                throw new InvalidOperationException(
                    "The selected game could not be found.");
            }

            // Retrieve statistics for all teams.
            var allStatistics =
                await _statisticsService.GetAllTeamStatisticsAsync();

            var homeStats = allStatistics.FirstOrDefault(
                s => s.TeamId == game.HomeTeamId);

            var awayStats = allStatistics.FirstOrDefault(
                s => s.TeamId == game.AwayTeamId);

            if (homeStats == null || awayStats == null)
            {
                throw new InvalidOperationException(
                    "Team statistics could not be found.");
            }

            var (predictedWinner, homeProbability, awayProbability) = CalculateForecast(game, homeStats, awayStats);

            // Generate explanations for the prediction.
            var reasoning = new List<string>();

            // Compare overall winning percentages.
            if (homeStats.WinningPercentage >
                awayStats.WinningPercentage)
            {
                reasoning.Add(
                    $"{game.HomeTeam.Name} has a better overall winning percentage.");
            }
            else if (awayStats.WinningPercentage >
                     homeStats.WinningPercentage)
            {
                reasoning.Add(
                    $"{game.AwayTeam.Name} has a better overall winning percentage.");
            }
            else
            {
                reasoning.Add(
                    "Both teams have the same overall winning percentage.");
            }

            // Compare offensive performance.
            if (homeStats.AveragePointsScored >
                awayStats.AveragePointsScored)
            {
                reasoning.Add(
                    $"{game.HomeTeam.Name} averages more points scored per game.");
            }
            else if (awayStats.AveragePointsScored >
                     homeStats.AveragePointsScored)
            {
                reasoning.Add(
                    $"{game.AwayTeam.Name} averages more points scored per game.");
            }

            // Compare defensive performance.
            if (homeStats.AveragePointsAllowed <
                awayStats.AveragePointsAllowed)
            {
                reasoning.Add(
                    $"{game.HomeTeam.Name} allows fewer points per game.");
            }
            else if (awayStats.AveragePointsAllowed <
                     homeStats.AveragePointsAllowed)
            {
                reasoning.Add(
                    $"{game.AwayTeam.Name} allows fewer points per game.");
            }

            // Compare recent performance.
            if (homeStats.RecentWinningPercentage >
                awayStats.RecentWinningPercentage)
            {
                reasoning.Add(
                    $"{game.HomeTeam.Name} has performed better in its recent games.");
            }
            else if (awayStats.RecentWinningPercentage >
                     homeStats.RecentWinningPercentage)
            {
                reasoning.Add(
                    $"{game.AwayTeam.Name} has performed better in its recent games.");
            }

            // Compare home and away records.
            if (homeStats.HomeWinningPercentage >
                awayStats.AwayWinningPercentage)
            {
                reasoning.Add(
                    $"{game.HomeTeam.Name} has a better home winning percentage than {game.AwayTeam.Name} has on the road.");
            }
            else if (awayStats.AwayWinningPercentage >
                     homeStats.HomeWinningPercentage)
            {
                reasoning.Add(
                    $"{game.AwayTeam.Name} has a better road winning percentage than {game.HomeTeam.Name} has at home.");
            }
            else
            {
                reasoning.Add(
                    "The teams have equal winning percentages in their respective home and away games.");
            }

            // Compare point differentials.
            if (homeStats.PointDifferential >
                awayStats.PointDifferential)
            {
                reasoning.Add(
                    $"{game.HomeTeam.Name} has a better overall point differential.");
            }
            else if (awayStats.PointDifferential >
                     homeStats.PointDifferential)
            {
                reasoning.Add(
                    $"{game.AwayTeam.Name} has a better overall point differential.");
            }

            reasoning.Add(
                $"{game.HomeTeam.Name} receives a home-field advantage in the prediction formula.");

            // Create the prediction result.
            var prediction = new GamePrediction
            {
                GameId = game.Id,
                HomeTeamName = game.HomeTeam.Name,
                AwayTeamName = game.AwayTeam.Name,
                PredictedWinner = predictedWinner,
                HomeWinProbability = homeProbability,
                AwayWinProbability = awayProbability,
                Reasoning = reasoning
            };

            if (userId != null)
            {
                _context.PredictionRecords.Add(new PredictionRecord
                {
                    UserId = userId,
                    GameId = game.Id,
                    PredictedWinner = predictedWinner,
                    HomeWinProbability = homeProbability,
                    AwayWinProbability = awayProbability,
                    PredictionMethod = prediction.PredictionMethod,
                    CreatedAt = DateTime.UtcNow
                });
                await _context.SaveChangesAsync();
            }

            return prediction;
        }

        /// <summary>Updates saved predictions when their games have finished.</summary>
        /// <param name="userId">The ID of the account whose predictions are being handled.</param>
        public async Task<int> UpdateCompletedPredictionsAsync(string userId)
        {
            var pendingPredictions = await _context.PredictionRecords
                .Include(p => p.Game)
                    .ThenInclude(g => g.HomeTeam)
                .Include(p => p.Game)
                    .ThenInclude(g => g.AwayTeam)
                .Where(p => p.UserId == userId && p.WasCorrect == null)
                .ToListAsync();

            int updatedCount = 0;

            foreach (var prediction in pendingPredictions)
            {
                var outcome = GameOutcome.FromGame(prediction.Game);
                if (outcome == null)
                {
                    continue;
                }

                prediction.WasCorrect = outcome.MatchesPrediction(prediction.PredictedWinner);
                updatedCount++;
            }

            if (updatedCount > 0)
            {
                await _context.SaveChangesAsync();
            }

            return updatedCount;
        }

        /// <summary>Summarizes saved picks and backtests the model using earlier games.</summary>
        /// <param name="userId">The ID of the account whose predictions are being handled.</param>
        /// <param name="season">The NFL season year.</param>
        /// <param name="week">The week within the NFL season.</param>
        public async Task<PredictionAccuracyViewModel> GetPredictionAccuracyAsync(string userId, int? season, int? week)
        {
            var finalGames = _context.Games.WithFinalScores();
            var selectedGames = finalGames.FilterMatchups(new GameFilters { Season = season, Week = week });
            var userResults = await (
                from prediction in _context.PredictionRecords
                where prediction.UserId == userId && prediction.WasCorrect.HasValue
                    && prediction.PredictionMethod != PredictionRecord.ModelPredictionMethod
                join game in selectedGames on prediction.GameId equals game.Id
                select prediction.WasCorrect!.Value).ToListAsync();

            var completedGames = await finalGames
                .AsNoTrackingWithIdentityResolution()
                .Include(game => game.HomeTeam)
                .Include(game => game.AwayTeam)
                .OrderBy(game => game.Date)
                .ThenBy(game => game.Id)
                .ToListAsync();

            var gamesByTeam = completedGames
                .SelectMany(game => new[] { game.HomeTeamId, game.AwayTeamId }.Distinct()
                    .Select(teamId => (teamId, game)))
                .ToLookup(entry => entry.teamId, entry => entry.game);

            // A filter selects which forecasts to score. Earlier games still supply the team statistics.
            var modelResults = completedGames
                .Where(game => (!season.HasValue || game.Season == season) && (!week.HasValue || game.Week == week))
                .Select(game =>
                {
                    var homeHistory = gamesByTeam[game.HomeTeamId].TakeWhile(prior => prior.Date < game.Date).ToList();
                    var awayHistory = gamesByTeam[game.AwayTeamId].TakeWhile(prior => prior.Date < game.Date).ToList();
                    var homeStats = TeamStatisticsService.CalculateStatistics(game.HomeTeam, homeHistory);
                    var awayStats = TeamStatisticsService.CalculateStatistics(game.AwayTeam, awayHistory);
                    var (winner, _, _) = CalculateForecast(game, homeStats, awayStats);
                    return GameOutcome.FromGame(game)!.MatchesPrediction(winner);
                });

            var seasons = completedGames.Select(game => game.Season).ToHashSet();
            var weeks = completedGames.Select(game => game.Week).ToHashSet();
            if (season is int selectedSeason)
            {
                seasons.Add(selectedSeason);
            }
            if (week is int selectedWeek)
            {
                weeks.Add(selectedWeek);
            }

            return new PredictionAccuracyViewModel(
                SummarizeAccuracy(userResults), SummarizeAccuracy(modelResults), season, week,
                seasons.OrderDescending().ToList(), weeks.Order().ToList());
        }

        /// <summary>Counts the total and correct predictions in a set of results.</summary>
        /// <param name="results">The correct or incorrect result for each scored prediction.</param>
        private static PredictionAccuracy SummarizeAccuracy(IEnumerable<bool> results)
        {
            int total = 0;
            int correct = 0;
            foreach (var wasCorrect in results)
            {
                total++;
                if (wasCorrect)
                {
                    correct++;
                }
            }

            return new PredictionAccuracy(total, correct);
        }

        /// <summary>Turns the team ratings into win probabilities and selects the higher one.</summary>
        /// <param name="game">The game being read, validated, or updated.</param>
        /// <param name="homeStats">The home team's statistics supplied to the model.</param>
        /// <param name="awayStats">The visiting team's statistics supplied to the model.</param>
        private static (string Winner, double HomeProbability, double AwayProbability) CalculateForecast(
            NflGame game, TeamStatistics homeStats, TeamStatistics awayStats)
        {
            double homeScore = CalculateTeamScore(homeStats, true);
            double awayScore = CalculateTeamScore(awayStats, false);
            double totalScore = homeScore + awayScore;
            if (totalScore <= 0)
            {
                throw new InvalidOperationException("Unable to calculate a prediction for this game.");
            }

            double homeProbability = homeScore / totalScore * 100;
            double awayProbability = 100 - homeProbability;
            var winner = homeProbability >= awayProbability ? game.HomeTeam.Name : game.AwayTeam.Name;
            return (winner, homeProbability, awayProbability);
        }

        /// <summary>Rates a team using its results, scoring, recent games, and venue performance.</summary>
        /// <param name="stats">The team statistics used to calculate the rating.</param>
        /// <param name="isHomeTeam">Whether to use home performance and add home-field advantage.</param>
        private static double CalculateTeamScore(
            TeamStatistics stats,
            bool isHomeTeam)
        {
            // Use neutral values when a team has no completed games.
            double winningPercentage = stats.GamesPlayed > 0
                ? stats.WinningPercentage
                : 0.5;

            double averagePointsScored = stats.GamesPlayed > 0
                ? stats.AveragePointsScored
                : 21;

            double averagePointsAllowed = stats.GamesPlayed > 0
                ? stats.AveragePointsAllowed
                : 21;

            double recentWinningPercentage =
                stats.RecentGamesPlayed > 0
                    ? stats.RecentWinningPercentage
                    : 0.5;

            // Use the appropriate home or away winning percentage.
            double venueWinningPercentage;

            if (isHomeTeam)
            {
                venueWinningPercentage =
                    stats.HomeGamesPlayed > 0
                        ? stats.HomeWinningPercentage
                        : 0.5;
            }
            else
            {
                venueWinningPercentage =
                    stats.AwayGamesPlayed > 0
                        ? stats.AwayWinningPercentage
                        : 0.5;
            }

            // Normalize statistics to a scale from 0 to 1.
            double offenseRating = Math.Clamp(
                averagePointsScored / 35.0, 0, 1);

            double defenseRating = Math.Clamp(
                (35.0 - averagePointsAllowed) / 35.0, 0, 1);

            double averagePointDifferential =
                stats.GamesPlayed > 0
                    ? (double)stats.PointDifferential / stats.GamesPlayed
                    : 0;

            double pointDifferentialRating = Math.Clamp(
                (averagePointDifferential + 30.0) / 60.0, 0, 1);

            // Apply the weighted formula.
            double score =
                (winningPercentage * 20) +
                (offenseRating * 20) +
                (defenseRating * 15) +
                (recentWinningPercentage * 15) +
                (pointDifferentialRating * 10) +
                (venueWinningPercentage * 15);

            // Add home-field advantage.
            if (isHomeTeam)
            {
                score += 5;
            }

            return score;
        }
    }
}
