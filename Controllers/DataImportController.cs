
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NFLPredictions.Data;
using NFLPredictions.Models;
using NFLPredictions.Services;

namespace NFLPredictions.Controllers
{
    /// <summary>Lets administrators refresh NFL teams and games using the existing import service.</summary>
    [Authorize(Roles = ApplicationRoles.Admin)]
    [AutoValidateAntiforgeryToken]
    public class DataImportController : Controller
    {
        private readonly NflDataImportService _importService;

        /// <summary>Receives the service that imports NFL data.</summary>
        /// <param name="importService">The service that fetches and saves teams and games.</param>
        public DataImportController(
            NflDataImportService importService)
        {
            _importService = importService;
        }

        /// <summary>Displays the import forms with the default season and week.</summary>
        /// <returns>The administrator's data import page.</returns>
        [HttpGet]
        public IActionResult Index() => View(new GameImportViewModel { Season = 2026, Week = 12 });

        /// <summary>Runs the existing teams import.</summary>
        /// <returns>A redirect to the import page with the number of teams processed.</returns>
        [HttpPost]
        public async Task<IActionResult> ImportTeams()
        {
            int importedCount =
                await _importService.ImportTeamsAsync();

            TempData["ImportResult"] = $"Imported or updated {importedCount} NFL teams.";
            return RedirectToAction(nameof(Index));
        }

        /// <summary>Validates the selected season and week, then runs the existing games import.</summary>
        /// <param name="model">The administrator's season and week selections.</param>
        /// <returns>A redirect with the result or the import form with validation errors.</returns>
        [HttpPost]
        public async Task<IActionResult> ImportGames(GameImportViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(nameof(Index), model);
            }

            int importedCount =
                await _importService.ImportGamesByWeekAsync(
                    model.Season!.Value, model.Week!.Value);

            TempData["ImportResult"] =
                $"Imported or updated {importedCount} NFL games for {model.Season}, Week {model.Week}.";
            return RedirectToAction(nameof(Index));
        }
    }
}
