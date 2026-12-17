using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Models.ViewModels;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly VeterinerRaporService _raporService;

    public HomeController(ApplicationDbContext context, VeterinerRaporService raporService)
    {
        _context = context;
        _raporService = raporService;
    }

    public async Task<IActionResult> Index()
    {
        var model = new HomeIndexViewModel
        {
            Klinik = await _context.Klinikler.AsNoTracking().FirstOrDefaultAsync(),
            Hizmetler = await _context.Hizmetler.AsNoTracking().OrderBy(h => h.Ad).ToListAsync(),
            Veterinerler = await _raporService.VeterinerleriGetirAsync()
        };

        return View(model);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}