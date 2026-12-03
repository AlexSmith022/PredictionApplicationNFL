
using System.Text.Json;

namespace NFLPredictions.Services
{
    /// <summary>Reads NFL teams and schedules from BALLDONTLIE.</summary>
    public class BallDontLieNflService
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;

        /// <summary>Configures the client for authenticated NFL data requests.</summary>
        /// <param name="httpClient">The client used to send HTTP requests.</param>
        /// <param name="configuration">The application configuration.</param>
        public BallDontLieNflService(
            HttpClient httpClient,
            IConfiguration configuration)
        {
            _httpClient = httpClient;
            _configuration = configuration;

            string? apiKey = _configuration["BallDontLie:ApiKey"];

            if (string.IsNullOrWhiteSpace(apiKey))
            {
                throw new InvalidOperationException(
                    "BALLDONTLIE API key is missing from configuration.");
            }

            _httpClient.BaseAddress =
                new Uri("https://api.balldontlie.io/nfl/v1/");

            _httpClient.DefaultRequestHeaders.Add(
                "Authorization", apiKey);
        }

        /// <summary>Requests the team list from BALLDONTLIE.</summary>
        public async Task<JsonDocument> GetTeamsAsync()
        {
            HttpResponseMessage response =
                await _httpClient.GetAsync("teams");

            response.EnsureSuccessStatusCode();

            Stream content =
                await response.Content.ReadAsStreamAsync();

            return await JsonDocument.ParseAsync(content);
        }

        /// <summary>Requests games for one NFL season and week.</summary>
        /// <param name="season">The NFL season year.</param>
        /// <param name="week">The week within the NFL season.</param>
        public async Task<JsonDocument> GetGamesByWeekAsync(
            int season,
            int week)
        {
            string url =
                $"games?seasons%5B%5D={season}" +
                $"&weeks%5B%5D={week}&per_page=100";

            HttpResponseMessage response =
                await _httpClient.GetAsync(url);

            response.EnsureSuccessStatusCode();

            Stream content =
                await response.Content.ReadAsStreamAsync();

            return await JsonDocument.ParseAsync(content);
        }
    }
}
