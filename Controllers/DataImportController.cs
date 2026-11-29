
using Microsoft.AspNetCore.Mvc;
using NFLPredictions.Services;

namespace NFLPredictions.Controllers
{
    public class DataImportController : Controller
    {
        private readonly NflDataImportService _importService;

        public DataImportController(
            NflDataImportService importService)
        {
            _importService = importService;
        }

        [HttpGet]
        public async Task<IActionResult> ImportTeams()
        {
            int importedCount =
                await _importService.ImportTeamsAsync();

            return Content(
                $"Successfully imported or updated {importedCount} NFL teams.");
        }

        [HttpGet]
        public async Task<IActionResult> ImportGames(
            int season = 2026,
            int week = 12)
        {
            int importedCount =
                await _importService.ImportGamesByWeekAsync(
                    season, week);

            return Content(
                $"Successfully imported or updated {importedCount} NFL games for {season}, Week {week}.");
        }
    }
}