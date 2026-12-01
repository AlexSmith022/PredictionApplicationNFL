namespace NFLPredictions.Models
{
    public sealed record AdminDashboardViewModel(
        IReadOnlyList<AdminGameWeek> Weeks,
        IReadOnlyList<AdminTeamOption> Teams);

    public sealed record AdminGameWeek(int Season, int Week, int GameCount);

    public sealed record AdminTeamOption(int Id, string Name, string Abbreviation);

    public sealed record AdminTeamDeletion(
        int Id, string Name, string Abbreviation, int GameCount, int ComparisonCount);
}
