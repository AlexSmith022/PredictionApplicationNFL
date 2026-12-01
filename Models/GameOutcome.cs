namespace NFLPredictions.Models
{
    public sealed record GameOutcome(int AwayScore, int HomeScore, string? Winner)
    {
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

        public bool MatchesPrediction(string predictedWinner) =>
            Winner != null && string.Equals(predictedWinner, Winner, StringComparison.OrdinalIgnoreCase);
    }
}
