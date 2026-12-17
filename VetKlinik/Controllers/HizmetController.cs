using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Models.ViewModels;

namespace VetKlinik.Controllers;

[Authorize(Roles = "Admin")]
public class HizmetController : Controller
{
    private readonly ApplicationDbContext _context;

    public HizmetController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var hizmetler = await _context.Hizmetler
            .AsNoTracking()
            .Include(h => h.VeterinerHizmetleri)
            .Include(h => h.Randevular)
            .OrderBy(h => h.Ad)
            .ToListAsync();

        return View(hizmetler);
    }

    public IActionResult Create()
    {
        return View(new HizmetFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(HizmetFormViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var klinik = await _context.Klinikler.FirstOrDefaultAsync();
        if (klinik is null)
            return BadRequest("Önce bir klinik tanımlanmalıdır.");

        var hizmet = new Hizmet
        {
            KlinikId = klinik.Id,
            Ad = model.Ad.Trim(),
            Aciklama = string.IsNullOrWhiteSpace(model.Aciklama) ? null : model.Aciklama.Trim(),
            SureDakika = model.SureDakika,
            Ucret = model.Ucret
        };

        _context.Hizmetler.Add(hizmet);
        await _context.SaveChangesAsync();

        TempData["Basari"] = $"'{hizmet.Ad}' hizmeti eklendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var hizmet = await _context.Hizmetler.FindAsync(id);
        if (hizmet is null)
            return NotFound();

        return View(new HizmetFormViewModel
        {
            Id = hizmet.Id,
            Ad = hizmet.Ad,
            Aciklama = hizmet.Aciklama,
            SureDakika = hizmet.SureDakika,
            Ucret = hizmet.Ucret
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, HizmetFormViewModel model)
    {
        if (id != model.Id)
            return BadRequest();

        if (!ModelState.IsValid)
            return View(model);

        var hizmet = await _context.Hizmetler.FindAsync(id);
        if (hizmet is null)
            return NotFound();

        hizmet.Ad = model.Ad.Trim();
        hizmet.Aciklama = string.IsNullOrWhiteSpace(model.Aciklama) ? null : model.Aciklama.Trim();
        hizmet.SureDakika = model.SureDakika;
        hizmet.Ucret = model.Ucret;

        await _context.SaveChangesAsync();
        TempData["Basari"] = $"'{hizmet.Ad}' hizmeti güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var hizmet = await _context.Hizmetler
            .AsNoTracking()
            .Include(h => h.Randevular)
            .FirstOrDefaultAsync(h => h.Id == id);

        if (hizmet is null)
            return NotFound();

        return View(hizmet);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var hizmet = await _context.Hizmetler
            .Include(h => h.Randevular)
            .Include(h => h.VeterinerHizmetleri)
            .FirstOrDefaultAsync(h => h.Id == id);

        if (hizmet is null)
            return NotFound();

        if (hizmet.Randevular.Count > 0)
        {
            TempData["Hata"] = "Randevu kaydı bulunan hizmet silinemez.";
            return RedirectToAction(nameof(Index));
        }

        _context.VeterinerHizmetler.RemoveRange(hizmet.VeterinerHizmetleri);
        _context.Hizmetler.Remove(hizmet);
        await _context.SaveChangesAsync();

        TempData["Basari"] = "Hizmet silindi.";
        return RedirectToAction(nameof(Index));
    }
}