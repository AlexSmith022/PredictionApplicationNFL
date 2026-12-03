
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NFLPredictions.Data;
using NFLPredictions.Models;

namespace NFLPredictions.Services
{
    /// <summary>Updates local team and game records from BALLDONTLIE.</summary>
    public class NflDataImportService
    {
        private readonly ApplicationDbContext _context;
        private readonly BallDontLieNflService _nflService;

        /// <summary>Uses the provider client and local database for imports.</summary>
        /// <param name="context">The database context used by this component.</param>
        /// <param name="nflService">The client used to fetch NFL data from BALLDONTLIE.</param>
        public NflDataImportService(
            ApplicationDbContext context,
            BallDontLieNflService nflService)
        {
            _context = context;
            _nflService = nflService;
        }

        /// <summary>Adds or updates teams and reports how many were processed.</summary>
        public async Task<int> ImportTeamsAsync()
        {
            using JsonDocument response =
                await _nflService.GetTeamsAsync();

            JsonElement teams =
                response.RootElement.GetProperty("data");

            int importedCount = 0;

            foreach (JsonElement teamData in teams.EnumerateArray())
            {
                int externalId =
                    teamData.GetProperty("id").GetInt32();

                Team? team = await _context.Teams
                    .FirstOrDefaultAsync(t =>
                        t.BallDontLieId == externalId);

                if (team == null)
                {
                    team = new Team
                    {
                        BallDontLieId = externalId
                    };

                    _context.Teams.Add(team);
                }

                team.Name =
                    teamData.GetProperty("full_name").GetString()
                    ?? string.Empty;

                team.Abbreviation =
                    teamData.GetProperty("abbreviation").GetString()
                    ?? string.Empty;

                team.Location =
                    teamData.GetProperty("location").GetString()
                    ?? string.Empty;

                team.Conference =
                    teamData.GetProperty("conference").GetString()
                    ?? string.Empty;

                team.Division =
                    teamData.GetProperty("division").GetString()
                    ?? string.Empty;

                importedCount++;
            }

            await _context.SaveChangesAsync();

            return importedCount;
        }

        /// <summary>Adds or updates games and skips games with missing teams.</summary>
        /// <param name="season">The NFL season year.</param>
        /// <param name="week">The week within the NFL season.</param>
        public async Task<int> ImportGamesByWeekAsync(
            int season,
            int week)
        {
            using JsonDocument response =
                await _nflService.GetGamesByWeekAsync(season, week);

            JsonElement games =
                response.RootElement.GetProperty("data");

            // Load our teams so we can match API team IDs to database teams.
            Dictionary<int, Team> teams =
                await _context.Teams.ToDictionaryAsync(
                    t => t.BallDontLieId);

            // Load existing games so we can update instead of creating duplicates.
            Dictionary<int, NflGame> existingGames =
                await _context.Games.ToDictionaryAsync(
                    g => g.BallDontLieId);

            int importedCount = 0;

            foreach (JsonElement gameData in games.EnumerateArray())
            {
                int externalGameId =
                    gameData.GetProperty("id").GetInt32();

                int homeExternalId =
                    gameData.GetProperty("home_team")
                        .GetProperty("id").GetInt32();

                int awayExternalId =
                    gameData.GetProperty("visitor_team")
                        .GetProperty("id").GetInt32();

                if (!teams.TryGetValue(homeExternalId, out Team? homeTeam))
                {
                    throw new InvalidOperationException(
                        $"Home team {homeExternalId} was not found in the database.");
                }

                if (!teams.TryGetValue(awayExternalId, out Team? awayTeam))
                {
                    throw new InvalidOperationException(
                        $"Away team {awayExternalId} was not found in the database.");
                }

                if (!existingGames.TryGetValue(
                    externalGameId, out NflGame? game))
                {
                    game = new NflGame
                    {
                        BallDontLieId = externalGameId
                    };

                    _context.Games.Add(game);
                    existingGames.Add(externalGameId, game);
                }

                game.Season =
                    gameData.GetProperty("season").GetInt32();

                game.Week =
                    gameData.GetProperty("week").GetInt32();

                game.Date =
                    gameData.GetProperty("date").GetDateTimeOffset();

                game.Status =
                    gameData.GetProperty("status").GetString()
                    ?? string.Empty;

                game.StatusState =
                    gameData.GetProperty("status_state").GetString()
                    ?? "unknown";

                game.Postseason =
                    gameData.GetProperty("postseason").GetBoolean();

                game.HomeTeamId = homeTeam.Id;
                game.AwayTeamId = awayTeam.Id;

                game.HomeTeamScore =
                    GetNullableInt(gameData, "home_team_score");

                game.AwayTeamScore =
                    GetNullableInt(gameData, "visitor_team_score");

                importedCount++;
            }

            await _context.SaveChangesAsync();

            return importedCount;
        }

        /// <summary>Reads an integer that may be absent or null in a provider response.</summary>
        /// <param name="element">The JSON object containing the property.</param>
        /// <param name="propertyName">The name of the integer property to read.</param>
        private static int? GetNullableInt(
            JsonElement element,
            string propertyName)
        {
            if (!element.TryGetProperty(
                propertyName, out JsonElement property))
            {
                return null;
            }

            if (property.ValueKind == JsonValueKind.Null)
            {
                return null;
            }

            return property.GetInt32();
        }
    }
}
