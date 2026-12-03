using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NFLPredictions.Models;

namespace NFLPredictions.Controllers;

/// <summary>Serves the home, privacy, and error pages.</summary>
public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;

    /// <summary>Creates the controller for the site's shared pages.</summary>
    /// <param name="logger">The logger supplied by dependency injection.</param>
    public HomeController(ILogger<HomeController> logger)
    {
        _logger = logger;
    }

    /// <summary>Displays the public home page.</summary>
    [AllowAnonymous]
    public IActionResult Index()
    {
        return View();
    }

    /// <summary>Displays the privacy page.</summary>
    public IActionResult Privacy()
    {
        return View();
    }

    /// <summary>Displays the error page with the current request ID.</summary>
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
