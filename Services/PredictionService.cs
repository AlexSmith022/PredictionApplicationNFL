
using Microsoft.EntityFrameworkCore;
using NFLPredictions.Data;
using NFLPredictions.Models;

namespace NFLPredictions.Services
{
    public class PredictionService
    {
        private readonly ApplicationDbContext _context;
        private readonly TeamStatisticsService _statisticsService;

        public PredictionService(
            ApplicationDbContext context,
            TeamStatisticsService statisticsService)
        {
            _context = context;
            _statisticsService = statisticsService;
        }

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

            // Calculate each team's weighted score.
            double homeScore = CalculateTeamScore(homeStats, true);
            double awayScore = CalculateTeamScore(awayStats, false);

            // Convert weighted scores into percentages.
            double totalScore = homeScore + awayScore;

            if (totalScore <= 0)
            {
                throw new InvalidOperationException(
                    "Unable to calculate a prediction for this game.");
            }

            double homeProbability =
                (homeScore / totalScore) * 100;

            double awayProbability = 100 - homeProbability;

            // Determine the predicted winner.
            string predictedWinner = homeProbability >= awayProbability
                ? game.HomeTeam.Name
                : game.AwayTeam.Name;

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

        // Updates saved predictions when their games have finished.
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

        public async Task<PredictionAccuracyViewModel> GetPredictionAccuracyAsync(string userId)
        {
            var evaluatedPredictions = await (
                from prediction in _context.PredictionRecords
                where prediction.UserId == userId && prediction.WasCorrect.HasValue
                join game in _context.Games.WithFinalScores() on prediction.GameId equals game.Id
                select new
                {
                    prediction.Id,
                    prediction.GameId,
                    prediction.PredictionMethod,
                    prediction.CreatedAt,
                    Kickoff = game.Date,
                    WasCorrect = prediction.WasCorrect!.Value
                }).ToListAsync();

            var userResults = evaluatedPredictions
                .Where(p => p.PredictionMethod != PredictionRecord.ModelPredictionMethod)
                .Select(p => p.WasCorrect);

            // Opening a forecast can save another record. Score the latest pre-kickoff forecast once per game.
            var modelResults = evaluatedPredictions
                .Where(p => p.PredictionMethod == PredictionRecord.ModelPredictionMethod && p.CreatedAt < p.Kickoff.UtcDateTime)
                .GroupBy(p => p.GameId)
                .Select(game => game.MaxBy(p => (p.CreatedAt, p.Id))!.WasCorrect);

            return new PredictionAccuracyViewModel(SummarizeAccuracy(userResults), SummarizeAccuracy(modelResults));
        }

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
