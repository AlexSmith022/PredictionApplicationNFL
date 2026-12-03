namespace NFLPredictions.Models
{
    /// <summary>Lists the columns that can sort games in the schedule and prediction board.</summary>
    public enum GameSortColumn
    {
        /// <summary>Sorts by kickoff.</summary>
        Date,
        /// <summary>Sorts by NFL season.</summary>
        Season,
        /// <summary>Sorts by league week number.</summary>
        Week,
        /// <summary>Sorts by the visiting team name.</summary>
        AwayTeam,
        /// <summary>Sorts by the home team name.</summary>
        HomeTeam,
        /// <summary>Sorts by game status text.</summary>
        Status,
        /// <summary>Sorts by combined points, with missing scores last.</summary>
        Score,
        /// <summary>Sorts by the away and then home team name.</summary>
        Matchup,
        /// <summary>Sorts by picked winner, with missing picks last.</summary>
        SavedPick,
        /// <summary>Sorts by the final winner or the current game status.</summary>
        Outcome
    }

    /// <summary>Specifies the active sort column and direction.</summary>
    /// <param name="Column">The column being sorted.</param>
    /// <param name="Descending">Whether to sort in descending order.</param>
    public readonly record struct GameSort(GameSortColumn Column, bool Descending)
    {
        /// <summary>Adds the sort selection to the route values for filters or paging.</summary>
        /// <param name="values">The route-value dictionary to update.</param>
        /// <param name="prefix">The optional prefix that identifies one table's sort parameters.</param>
        public void AddRouteValues(IDictionary<string, string> values, string prefix = "")
        {
            values[prefix.Length == 0 ? "sort" : prefix + "Sort"] = Column.ToString();
            values[prefix.Length == 0 ? "descending" : prefix + "Descending"] = Descending ? "true" : "false";
        }
    }

    /// <summary>Describes a sortable table header and the route for its link.</summary>
    /// <param name="Label">The text displayed in the column header.</param>
    /// <param name="Column">The column being sorted.</param>
    /// <param name="Current">The currently active sort selection.</param>
    /// <param name="RouteValues">The route values to preserve when changing the sort.</param>
    /// <param name="Prefix">The optional prefix that identifies the table's sort parameters.</param>
    /// <param name="Fragment">The link fragment for returning to the table, if supplied.</param>
    /// <param name="SortLabel">The optional screen reader label for the sort action.</param>
    public sealed record GameSortHeader(
        string Label,
        GameSortColumn Column,
        GameSort Current,
        Dictionary<string, string> RouteValues,
        string Prefix = "",
        string? Fragment = null,
        string? SortLabel = null);
}
