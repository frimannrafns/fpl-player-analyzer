using Microsoft.AspNetCore.Mvc;
using FPLAnalyzer.Services;

namespace FPLAnalyzer.Controllers;

public class FPLController : Controller
{
    private readonly PlayerAnalyzerService _analyzerService;

    public FPLController(PlayerAnalyzerService analyzerService)
    {
        _analyzerService = analyzerService;
    }

    public IActionResult Index()
    {
        return View();
    }

    public async Task<IActionResult> Analyze()
    {
        var suggestions = await _analyzerService.GetPlayerSuggestionsAsync();
        return View(suggestions);
    }

    public IActionResult MyTeam()
    {
        return View();
    }

    [HttpPost]
    public async Task<IActionResult> AnalyzeMyTeam(int teamId)
    {
        if (teamId <= 0)
        {
            TempData["Error"] = "Please enter a valid team ID";
            return RedirectToAction("MyTeam");
        }

        var analysis = await _analyzerService.AnalyzePersonalTeamAsync(teamId);
        if (analysis == null)
        {
            TempData["Error"] = "Failed to analyze team. Please check the team ID and try again.";
            return RedirectToAction("MyTeam");
        }

        return View(analysis);
    }
}
