using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NFLPredictions.Data;

namespace NFLPredictions.Controllers
{
    /// <summary>Provides the starting page for administrator-only tools.</summary>
    [Authorize(Roles = ApplicationRoles.Admin)]
    public class AdminController : Controller
    {
        /// <summary>Displays the administrator dashboard.</summary>
        /// <returns>The dashboard with a link to the NFL data import tools.</returns>
        [HttpGet]
        public IActionResult Index() => View();
    }
}
