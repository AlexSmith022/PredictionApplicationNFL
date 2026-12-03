using System.Globalization;

namespace NFLPredictions.Models
{
    /// <summary>Defines the available filters for when a game takes place.</summary>
    public enum GamePeriod
    {
        /// <summary>Includes every game.</summary>
        All,
        /// <summary>Includes future games that have yet to be marked final.</summary>
        Upcoming,
        /// <summary>Includes games at or before the cutoff and games marked final.</summary>
        Past,
        /// <summary>Includes final games with both scores.</summary>
        Completed
    }

    /// <summary>Holds the selected team, season, week, and game period.</summary>
    public sealed class GameFilters
    {
        /// <summary>The selected team's ID, if a team filter was supplied.</summary>
        public int? TeamId { get; set; }
        /// <summary>The selected season, if a season filter was supplied.</summary>
        public int? Season { get; set; }
        /// <summary>The selected week, if a week filter was supplied.</summary>
        public int? Week { get; set; }
        /// <summary>The part of the schedule to include.</summary>
        public GamePeriod Period { get; set; }

        /// <summary>Serializes selected filters for sort and pagination links.</summary>
        public Dictionary<string, string> ToRouteValues()
        {
            var values = new Dictionary<string, string> { ["period"] = Period.ToString() };
            if (TeamId.HasValue)
            {
                values["teamId"] = TeamId.Value.ToString(CultureInfo.InvariantCulture);
            }
            if (Season.HasValue)
            {
                values["season"] = Season.Value.ToString(CultureInfo.InvariantCulture);
            }
            if (Week.HasValue)
            {
                values["week"] = Week.Value.ToString(CultureInfo.InvariantCulture);
            }

            return values;
        }
    }

    /// <summary>Represents a team in the game filter dropdown.</summary>
    /// <param name="Id">The database ID.</param>
    /// <param name="Name">The team's full name.</param>
    public sealed record GameFilterTeam(int Id, string Name);

    /// <summary>Pairs the selected filters with the choices shown in the form.</summary>
    /// <param name="Selection">The currently selected filters.</param>
    /// <param name="Teams">The team choices displayed to the user.</param>
    /// <param name="Seasons">The available NFL season years.</param>
    /// <param name="Weeks">The available week choices or week summaries.</param>
    public sealed record GameFilterOptions(
        GameFilters Selection,
        IReadOnlyList<GameFilterTeam> Teams,
        IReadOnlyList<int> Seasons,
        IReadOnlyList<int> Weeks);

    /// <summary>Carries filter choices and sort values for the shared form.</summary>
    /// <param name="Options">The available filters and their selected values.</param>
    /// <param name="SortValues">The sort parameters to preserve when submitting filters.</param>
    public sealed record GameFilterForm(GameFilterOptions Options, Dictionary<string, string> SortValues);

    /// <summary>Carries the filtered schedule and the options used to display it.</summary>
    /// <param name="Games">The games available for selection.</param>
    /// <param name="Filters">The filter choices and currently selected values.</param>
    /// <param name="Sort">The active sort selection.</param>
    public sealed record GamesIndexViewModel(IReadOnlyList<NflGame> Games, GameFilterOptions Filters, GameSort Sort);
}
