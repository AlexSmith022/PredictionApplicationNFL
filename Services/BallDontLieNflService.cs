
using System.Text.Json;

namespace NFLPredictions.Services
{
    public class BallDontLieNflService
    {
        private readonly HttpClient _httpClient;
        private readonly IConfiguration _configuration;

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

        public async Task<JsonDocument> GetTeamsAsync()
        {
            HttpResponseMessage response =
                await _httpClient.GetAsync("teams");

            response.EnsureSuccessStatusCode();

            Stream content =
                await response.Content.ReadAsStreamAsync();

            return await JsonDocument.ParseAsync(content);
        }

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
