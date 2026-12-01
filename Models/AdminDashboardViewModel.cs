namespace NFLPredictions.Models
{
    public sealed record AdminDashboardViewModel(
        IReadOnlyList<AdminGameWeek> Weeks,
        IReadOnlyList<AdminTeamOption> Teams,
        AdminWeekGames? ExpandedWeek);

    public sealed record AdminGameWeek(int Season, int Week, int GameCount);

    public sealed record AdminTeamOption(int Id, string Name, string Abbreviation);

    public sealed record AdminGame(
        int Id, int Season, int Week, DateTimeOffset Date, string AwayTeam, string HomeTeam, string Status);

    public sealed record AdminGameList(IReadOnlyList<AdminGame> Games, string ReturnUrl);

    public sealed record AdminWeekGames(int Season, int Week, IReadOnlyList<AdminGame> Games);

    public sealed record AdminTeamGames(AdminTeamOption Team, IReadOnlyList<AdminGame> Games, int ComparisonCount);

    public sealed record AdminTeamDeletion(
        AdminTeamOption Team, int GameCount, int ComparisonCount, bool IncludeTeam);
}
