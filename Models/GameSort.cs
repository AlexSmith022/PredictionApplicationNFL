namespace NFLPredictions.Models
{
    public enum GameSortColumn
    {
        Date,
        Season,
        Week,
        AwayTeam,
        HomeTeam,
        Status,
        Score,
        Matchup,
        SavedPick,
        Outcome
    }

    public readonly record struct GameSort(GameSortColumn Column, bool Descending)
    {
        public void AddRouteValues(IDictionary<string, string> values, string prefix = "")
        {
            values[prefix.Length == 0 ? "sort" : prefix + "Sort"] = Column.ToString();
            values[prefix.Length == 0 ? "descending" : prefix + "Descending"] = Descending ? "true" : "false";
        }
    }

    public sealed record GameSortHeader(
        string Label,
        GameSortColumn Column,
        GameSort Current,
        Dictionary<string, string> RouteValues,
        string Prefix = "",
        string? Fragment = null,
        string? SortLabel = null);
}
