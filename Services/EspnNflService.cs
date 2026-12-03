using System.Net.Http;
using System.Threading.Tasks;

namespace NFLPredictions.Services
{
    /// <summary>Reads the NFL scoreboard from ESPN.</summary>
    public class EspnNflService
    {
        private readonly HttpClient _httpClient;

        /// <summary>Stores the HTTP client used for ESPN requests.</summary>
        /// <param name="httpClient">The client used to send HTTP requests.</param>
        public EspnNflService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        /// <summary>Requests the current NFL scoreboard from ESPN.</summary>
        public async Task<string> GetScoreboardAsync()
        {
            string url = "https://site.api.espn.com/apis/site/v2/sports/football/nfl/scoreboard";

            HttpResponseMessage response = await _httpClient.GetAsync(url);

            response.EnsureSuccessStatusCode();

            string json = await response.Content.ReadAsStringAsync();

            return json;
        }
    }
}