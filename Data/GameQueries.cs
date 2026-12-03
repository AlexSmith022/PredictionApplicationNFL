using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using NFLPredictions.Models;

namespace NFLPredictions.Data
{
    /// <summary>Provides shared filters and sorting for the schedule and prediction board.</summary>
    public static class GameQueries
    {
        /// <summary>Applies the selected team, season, and week filters.</summary>
        /// <param name="games">The game query to filter, sort, or load.</param>
        /// <param name="filters">The requested game filters.</param>
        public static IQueryable<NflGame> FilterMatchups(this IQueryable<NflGame> games, GameFilters filters)
        {
            if (filters.TeamId is int teamId)
            {
                games = games.Where(game => game.HomeTeamId == teamId || game.AwayTeamId == teamId);
            }

            if (filters.Season is int season)
            {
                games = games.Where(game => game.Season == season);
            }

            if (filters.Week is int week)
            {
                games = games.Where(game => game.Week == week);
            }

            return games;
        }

        /// <summary>Limits games to the requested part of the schedule.</summary>
        /// <param name="games">The game query to filter, sort, or load.</param>
        /// <param name="period">The part of the schedule to include.</param>
        /// <param name="now">The instant used to separate upcoming games from past games.</param>
        public static IQueryable<NflGame> FilterPeriod(
            this IQueryable<NflGame> games, GamePeriod period, DateTimeOffset now) =>
            period switch
            {
                GamePeriod.Upcoming => games.Upcoming(now),
                GamePeriod.Past => games.Past(now),
                GamePeriod.Completed => games.WithFinalScores(),
                _ => games
            };

        /// <summary>Selects games scheduled after the cutoff that have yet to be marked final.</summary>
        /// <param name="games">The game query to filter, sort, or load.</param>
        /// <param name="now">The instant used to separate upcoming games from past games.</param>
        public static IQueryable<NflGame> Upcoming(this IQueryable<NflGame> games, DateTimeOffset now) =>
            games.Where(game => game.Date > now && game.StatusState.ToLower() != "final");

        /// <summary>Selects games at or before the cutoff and games already marked final.</summary>
        /// <param name="games">The game query to filter, sort, or load.</param>
        /// <param name="now">The instant used to separate upcoming games from past games.</param>
        public static IQueryable<NflGame> Past(this IQueryable<NflGame> games, DateTimeOffset now) =>
            games.Where(game => game.Date <= now || game.StatusState.ToLower() == "final");

        /// <summary>Selects final games with a score recorded for both teams.</summary>
        /// <param name="games">The game query to filter, sort, or load.</param>
        public static IQueryable<NflGame> WithFinalScores(this IQueryable<NflGame> games) =>
            games.Where(game => game.StatusState.ToLower() == "final"
                && game.AwayTeamScore.HasValue && game.HomeTeamScore.HasValue);

        /// <summary>Sorts schedule rows and uses the game ID to break ties.</summary>
        /// <param name="games">The game query to filter, sort, or load.</param>
        /// <param name="sort">The selected sort column and direction, or the column alone when direction is supplied separately.</param>
        public static IOrderedQueryable<NflGame> OrderGames(this IQueryable<NflGame> games, GameSort sort)
        {
            var ordered = sort.Column switch
            {
                GameSortColumn.Season => games.OrderByDirection(game => game.Season, sort.Descending),
                GameSortColumn.Week => games.OrderByDirection(game => game.Week, sort.Descending),
                GameSortColumn.AwayTeam => games.OrderByDirection(game => game.AwayTeam.Name, sort.Descending),
                GameSortColumn.HomeTeam => games.OrderByDirection(game => game.HomeTeam.Name, sort.Descending),
                GameSortColumn.Status => games.OrderByDirection(game => game.Status, sort.Descending),
                GameSortColumn.Score => games.OrderBy(game => game.HomeTeamScore == null || game.AwayTeamScore == null)
                    .ThenByDirection(game => (long?)game.HomeTeamScore + game.AwayTeamScore, sort.Descending),
                _ => games.OrderByDirection(game => game.Date, sort.Descending)
            };

            return ordered.ThenByDirection(game => game.Id, sort.Descending);
        }

        /// <summary>Sorts past games by matchup, pick, outcome, or another supported column.</summary>
        /// <param name="games">The game query to filter, sort, or load.</param>
        /// <param name="sort">The selected sort column and direction, or the column alone when direction is supplied separately.</param>
        public static IOrderedQueryable<PastPredictionGame> OrderPastGames(
            this IQueryable<PastPredictionGame> games, GameSort sort)
        {
            var ordered = sort.Column switch
            {
                GameSortColumn.Season => games.OrderByDirection(row => row.Game.Season, sort.Descending),
                GameSortColumn.Week => games.OrderByDirection(row => row.Game.Week, sort.Descending),
                GameSortColumn.Matchup => games.OrderByDirection(row => row.Game.AwayTeam.Name, sort.Descending)
                    .ThenByDirection(row => row.Game.HomeTeam.Name, sort.Descending),
                GameSortColumn.SavedPick => games.OrderBy(row => row.PredictedWinner == null)
                    .ThenByDirection(row => row.PredictedWinner, sort.Descending),
                GameSortColumn.Outcome => games.OrderByDirection(row =>
                    row.Game.StatusState.ToLower() == "final" &&
                    row.Game.HomeTeamScore.HasValue && row.Game.AwayTeamScore.HasValue
                        ? row.Game.HomeTeamScore > row.Game.AwayTeamScore ? row.Game.HomeTeam.Name
                            : row.Game.HomeTeamScore < row.Game.AwayTeamScore ? row.Game.AwayTeam.Name : "Tie"
                        : string.IsNullOrWhiteSpace(row.Game.Status) ? "Awaiting final score" : row.Game.Status,
                    sort.Descending),
                _ => games.OrderByDirection(row => row.Game.Date, sort.Descending)
            };

            return ordered.ThenByDirection(row => row.Game.Id, sort.Descending);
        }

        /// <summary>Orders a query by its first sort key.</summary>
        /// <typeparam name="T">The queried item type.</typeparam>
        /// <typeparam name="TKey">The type of the selected sort key.</typeparam>
        /// <param name="values">The values to order or the route values to update.</param>
        /// <param name="key">The expression that selects the sort key.</param>
        /// <param name="descending">Whether to sort from highest to lowest.</param>
        private static IOrderedQueryable<T> OrderByDirection<T, TKey>(
            this IQueryable<T> values, Expression<Func<T, TKey>> key, bool descending) =>
            descending ? values.OrderByDescending(key) : values.OrderBy(key);

        /// <summary>Adds a sort key to an ordered query.</summary>
        /// <typeparam name="T">The queried item type.</typeparam>
        /// <typeparam name="TKey">The type of the selected sort key.</typeparam>
        /// <param name="values">The values to order or the route values to update.</param>
        /// <param name="key">The expression that selects the sort key.</param>
        /// <param name="descending">Whether to sort from highest to lowest.</param>
        private static IOrderedQueryable<T> ThenByDirection<T, TKey>(
            this IOrderedQueryable<T> values, Expression<Func<T, TKey>> key, bool descending) =>
            descending ? values.ThenByDescending(key) : values.ThenBy(key);

        /// <summary>Loads filter choices and keeps selections from bookmarked URLs visible.</summary>
        /// <param name="context">The database context used by this component.</param>
        /// <param name="filters">The requested game filters.</param>
        public static async Task<GameFilterOptions> LoadFilterOptionsAsync(
            this ApplicationDbContext context, GameFilters filters)
        {
            var teams = await context.Teams
                .OrderBy(team => team.Name)
                .ThenBy(team => team.Id)
                .Select(team => new GameFilterTeam(team.Id, team.Name))
                .ToListAsync();

            var seasons = await context.Games.Select(game => game.Season).Distinct().ToListAsync();
            var weeks = await context.Games.Select(game => game.Week).Distinct().ToListAsync();
            // Keep a bookmarked selection visible even after its games are removed.
            if (filters.Season is int season && !seasons.Contains(season))
            {
                seasons.Add(season);
            }
            if (filters.Week is int week && !weeks.Contains(week))
            {
                weeks.Add(week);
            }
            if (filters.TeamId is int teamId && teams.All(team => team.Id != teamId))
            {
                teams.Add(new GameFilterTeam(teamId, "Unavailable team"));
            }

            return new GameFilterOptions(filters, teams, seasons.OrderDescending().ToList(), weeks.Order().ToList());
        }
    }
}
