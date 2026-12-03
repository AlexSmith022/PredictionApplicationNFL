namespace NFLPredictions.Models
{
    /// <summary>Holds the teams, week counts, and expanded game list on the admin dashboard.</summary>
    /// <param name="Weeks">The available week choices or week summaries.</param>
    /// <param name="Teams">The team choices displayed to the user.</param>
    /// <param name="ExpandedWeek">The expanded week and its games, if selected.</param>
    public sealed record AdminDashboardViewModel(
        IReadOnlyList<AdminGameWeek> Weeks,
        IReadOnlyList<AdminTeamOption> Teams,
        AdminWeekGames? ExpandedWeek);

    /// <summary>Identifies a season and week with its number of stored games.</summary>
    /// <param name="Season">The year in which the NFL season began.</param>
    /// <param name="Week">The NFL week number.</param>
    /// <param name="GameCount">The number of games in the selection.</param>
    public sealed record AdminGameWeek(int Season, int Week, int GameCount);

    /// <summary>Contains the team fields used in admin selections and headings.</summary>
    /// <param name="Id">The database ID.</param>
    /// <param name="Name">The team's full name.</param>
    /// <param name="Abbreviation">The team's short code.</param>
    public sealed record AdminTeamOption(int Id, string Name, string Abbreviation);

    /// <summary>Contains the game fields shown in admin lists.</summary>
    /// <param name="Id">The database ID.</param>
    /// <param name="Season">The year in which the NFL season began.</param>
    /// <param name="Week">The NFL week number.</param>
    /// <param name="Date">The scheduled kickoff time.</param>
    /// <param name="AwayTeam">The visiting team.</param>
    /// <param name="HomeTeam">The team playing at home.</param>
    /// <param name="Status">The status text shown to users.</param>
    public sealed record AdminGame(
        int Id, int Season, int Week, DateTimeOffset Date, string AwayTeam, string HomeTeam, string Status);

    /// <summary>Pairs an admin game list with the return destination after deletion.</summary>
    /// <param name="Games">The games available for selection.</param>
    /// <param name="ReturnUrl">The local destination after the action completes.</param>
    public sealed record AdminGameList(IReadOnlyList<AdminGame> Games, string ReturnUrl);

    /// <summary>Contains the games shown for an expanded week on the admin dashboard.</summary>
    /// <param name="Season">The year in which the NFL season began.</param>
    /// <param name="Week">The NFL week number.</param>
    /// <param name="Games">The games available for selection.</param>
    public sealed record AdminWeekGames(int Season, int Week, IReadOnlyList<AdminGame> Games);

    /// <summary>Contains a team's games and related comparison count for the admin page.</summary>
    /// <param name="Team">The team the note is about.</param>
    /// <param name="Games">The games available for selection.</param>
    /// <param name="ComparisonCount">The number of saved comparisons involving the team.</param>
    public sealed record AdminTeamGames(AdminTeamOption Team, IReadOnlyList<AdminGame> Games, int ComparisonCount);

    /// <summary>Describes the records affected by a pending team deletion.</summary>
    /// <param name="Team">The team the note is about.</param>
    /// <param name="GameCount">The number of games in the selection.</param>
    /// <param name="ComparisonCount">The number of saved comparisons involving the team.</param>
    /// <param name="IncludeTeam">Whether the team itself is included in the deletion.</param>
    public sealed record AdminTeamDeletion(
        AdminTeamOption Team, int GameCount, int ComparisonCount, bool IncludeTeam);
}
