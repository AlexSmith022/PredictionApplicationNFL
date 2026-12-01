using System.Globalization;

namespace NFLPredictions.Models
{
    public enum GamePeriod
    {
        All,
        Upcoming,
        Past,
        Completed
    }

    public sealed class GameFilters
    {
        public int? TeamId { get; set; }
        public int? Season { get; set; }
        public int? Week { get; set; }
        public GamePeriod Period { get; set; }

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

    public sealed record GameFilterTeam(int Id, string Name);

    public sealed record GameFilterOptions(
        GameFilters Selection,
        IReadOnlyList<GameFilterTeam> Teams,
        IReadOnlyList<int> Seasons,
        IReadOnlyList<int> Weeks);

    public sealed record GameFilterForm(GameFilterOptions Options, Dictionary<string, string> SortValues);

    public sealed record GamesIndexViewModel(IReadOnlyList<NflGame> Games, GameFilterOptions Filters, GameSort Sort);
}
