using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

[Authorize]
public class McpAnahtarController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;

    public McpAnahtarController(UserManager<ApplicationUser> userManager)
    {
        _userManager = userManager;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
            return Challenge();

        var mevcutHash = await _userManager.GetAuthenticationTokenAsync(
            user, McpBearerAuthHandler.TokenProvider, McpBearerAuthHandler.TokenName);

        ViewBag.AnahtarVarMi = !string.IsNullOrEmpty(mevcutHash);
        ViewBag.McpAdresi = $"{Request.Scheme}://{Request.Host}/mcp";
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Olustur()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
            return Challenge();

        var rawToken = "vk_" + Convert.ToHexString(RandomNumberGenerator.GetBytes(24)).ToLowerInvariant();
        var hash = McpBearerAuthHandler.HashToken(rawToken);

        await _userManager.SetAuthenticationTokenAsync(
            user, McpBearerAuthHandler.TokenProvider, McpBearerAuthHandler.TokenName, hash);

        TempData["YeniMcpAnahtari"] = rawToken;
        TempData["Basari"] = "Yeni MCP erişim anahtarınız oluşturuldu. Güvenliğiniz için yalnızca bu ekranda gösterilmektedir.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Iptal()
    {
        var user = await _userManager.GetUserAsync(User);
        if (user is null)
            return Challenge();

        await _userManager.RemoveAuthenticationTokenAsync(
            user, McpBearerAuthHandler.TokenProvider, McpBearerAuthHandler.TokenName);

        TempData["Basari"] = "MCP erişim anahtarınız iptal edildi.";
        return RedirectToAction(nameof(Index));
    }
}