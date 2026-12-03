namespace NFLPredictions.Models
{
    /// <summary>Represents both final scores and the winning team, if any.</summary>
    /// <param name="AwayScore">The visiting team's final score.</param>
    /// <param name="HomeScore">The home team's final score.</param>
    /// <param name="Winner">The winning team's name, or null for a tie.</param>
    public sealed record GameOutcome(int AwayScore, int HomeScore, string? Winner)
    {
        /// <summary>Reads the result of a final game with both scores present.</summary>
        /// <param name="game">The game whose status and scores determine the outcome.</param>
        /// <returns>The outcome, or null when the game is still awaiting a final score.</returns>
        public static GameOutcome? FromGame(NflGame game)
        {
            if (!string.Equals(game.StatusState, "final", StringComparison.OrdinalIgnoreCase)
                || game.AwayTeamScore is not int awayScore
                || game.HomeTeamScore is not int homeScore)
            {
                return null;
            }

            var winner = homeScore.CompareTo(awayScore) switch
            {
                > 0 => game.HomeTeam.Name,
                < 0 => game.AwayTeam.Name,
                _ => null
            };

            return new GameOutcome(awayScore, homeScore, winner);
        }

        /// <summary>Checks whether a saved pick matches the winner. Ties count as misses.</summary>
        /// <param name="predictedWinner">The saved winner pick to check against the result.</param>
        public bool MatchesPrediction(string predictedWinner) =>
            Winner != null && string.Equals(predictedWinner, Winner, StringComparison.OrdinalIgnoreCase);
    }
}
