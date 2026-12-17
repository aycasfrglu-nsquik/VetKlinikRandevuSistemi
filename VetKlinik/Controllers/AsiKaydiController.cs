using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Models.ViewModels;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

[Authorize]
public class AsiKaydiController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly AsiService _asiService;
    private readonly RandevuService _randevuService;

    public AsiKaydiController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        AsiService asiService,
        RandevuService randevuService)
    {
        _context = context;
        _userManager = userManager;
        _asiService = asiService;
        _randevuService = randevuService;
    }

    public async Task<IActionResult> Index(int? hayvanId = null)
    {
        var userId = _userManager.GetUserId(User)!;
        var isAdmin = User.IsInRole("Admin");
        var vetId = await _randevuService.VeterinerIdGetirAsync(userId);

        if (hayvanId.HasValue)
        {
            var kontrol = await _asiService.HayvanAsilariGetirAsync(hayvanId.Value, userId, isAdmin, vetId);
            if (!kontrol.Basarili)
                return kontrol.DurumKodu == 404 ? NotFound() : Forbid();
            ViewBag.SeciliHayvanAdi = kontrol.Veri!.HayvanAdi;
            ViewBag.SeciliHayvanId = hayvanId.Value;
        }

        IQueryable<AsiKaydi> sorgu = _context.AsiKayitlari
            .AsNoTracking()
            .Include(a => a.EvcilHayvan).ThenInclude(e => e!.Sahip);

        if (isAdmin)
        {
            // Admin tum kayitlari gorur
        }
        else if (vetId.HasValue)
        {
            sorgu = sorgu.Where(a => a.EvcilHayvan!.Randevular.Any(r => r.VeterinerId == vetId.Value));
        }
        else
        {
            sorgu = sorgu.Where(a => a.EvcilHayvan!.SahipId == userId);
        }

        if (hayvanId.HasValue)
            sorgu = sorgu.Where(a => a.EvcilHayvanId == hayvanId.Value);

        var liste = await sorgu
            .OrderByDescending(a => a.YapildigiTarih)
            .ToListAsync();

        return View(liste);
    }

    public async Task<IActionResult> Create(int? hayvanId = null)
    {
        var hayvanlar = await ErisilebilirHayvanlarAsync();
        if (hayvanId.HasValue && !hayvanlar.Any(h => h.Id == hayvanId.Value))
            return Forbid();

        ViewBag.Hayvanlar = new SelectList(hayvanlar.Select(h => new { h.Id, Etiket = $"{h.Ad} ({h.Tur})" }), "Id", "Etiket", hayvanId);
        return View(new AsiKaydiFormViewModel { EvcilHayvanId = hayvanId ?? 0 });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(AsiKaydiFormViewModel model)
    {
        var userId = _userManager.GetUserId(User)!;
        var isAdmin = User.IsInRole("Admin");
        var vetId = await _randevuService.VeterinerIdGetirAsync(userId);

        if (ModelState.IsValid)
        {
            var sonuc = await _asiService.AsiEkleAsync(
                model.EvcilHayvanId,
                model.AsiAdi,
                model.YapildigiTarih,
                model.SonrakiDozTarihi,
                model.Notlar,
                userId,
                isAdmin,
                vetId);

            if (sonuc.Basarili)
            {
                TempData["Basari"] = "Aşı kaydı eklendi.";
                return RedirectToAction(nameof(Index), new { hayvanId = model.EvcilHayvanId });
            }

            if (sonuc.DurumKodu == 403)
                return Forbid();

            ModelState.AddModelError(string.Empty, sonuc.Mesaj);
        }

        var hayvanlar = await ErisilebilirHayvanlarAsync();
        ViewBag.Hayvanlar = new SelectList(hayvanlar.Select(h => new { h.Id, Etiket = $"{h.Ad} ({h.Tur})" }), "Id", "Etiket", model.EvcilHayvanId);
        return View(model);
    }

    public async Task<IActionResult> Edit(int id)
    {
        var kayit = await _context.AsiKayitlari
            .Include(a => a.EvcilHayvan)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (kayit is null)
            return NotFound();

        if (!await KayitErisimVarMiAsync(kayit.EvcilHayvanId, kayit.EvcilHayvan!.SahipId))
            return Forbid();

        ViewBag.HayvanAdi = kayit.EvcilHayvan.Ad;
        return View(new AsiKaydiFormViewModel
        {
            Id = kayit.Id,
            EvcilHayvanId = kayit.EvcilHayvanId,
            AsiAdi = kayit.AsiAdi,
            YapildigiTarih = kayit.YapildigiTarih,
            SonrakiDozTarihi = kayit.SonrakiDozTarihi,
            Notlar = kayit.Notlar
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, AsiKaydiFormViewModel model)
    {
        if (id != model.Id)
            return BadRequest();

        var kayit = await _context.AsiKayitlari
            .Include(a => a.EvcilHayvan)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (kayit is null)
            return NotFound();

        if (!await KayitErisimVarMiAsync(kayit.EvcilHayvanId, kayit.EvcilHayvan!.SahipId))
            return Forbid();

        if (model.SonrakiDozTarihi.HasValue && model.SonrakiDozTarihi.Value.Date < model.YapildigiTarih.Date)
            ModelState.AddModelError(nameof(model.SonrakiDozTarihi), "Sonraki doz tarihi, yapıldığı tarihten önce olamaz.");

        if (!ModelState.IsValid)
        {
            ViewBag.HayvanAdi = kayit.EvcilHayvan.Ad;
            return View(model);
        }

        kayit.AsiAdi = model.AsiAdi.Trim();
        kayit.YapildigiTarih = model.YapildigiTarih.Date;
        kayit.SonrakiDozTarihi = model.SonrakiDozTarihi?.Date;
        kayit.Notlar = string.IsNullOrWhiteSpace(model.Notlar) ? null : model.Notlar.Trim();

        await _context.SaveChangesAsync();
        TempData["Basari"] = "Aşı kaydı güncellendi.";
        return RedirectToAction(nameof(Index), new { hayvanId = kayit.EvcilHayvanId });
    }

    public async Task<IActionResult> Delete(int id)
    {
        var kayit = await _context.AsiKayitlari
            .AsNoTracking()
            .Include(a => a.EvcilHayvan)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (kayit is null)
            return NotFound();

        if (!await KayitErisimVarMiAsync(kayit.EvcilHayvanId, kayit.EvcilHayvan!.SahipId))
            return Forbid();

        return View(kayit);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var kayit = await _context.AsiKayitlari
            .Include(a => a.EvcilHayvan)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (kayit is null)
            return NotFound();

        if (!await KayitErisimVarMiAsync(kayit.EvcilHayvanId, kayit.EvcilHayvan!.SahipId))
            return Forbid();

        var hayvanId = kayit.EvcilHayvanId;
        _context.AsiKayitlari.Remove(kayit);
        await _context.SaveChangesAsync();

        TempData["Basari"] = "Aşı kaydı silindi.";
        return RedirectToAction(nameof(Index), new { hayvanId });
    }

    private async Task<List<EvcilHayvan>> ErisilebilirHayvanlarAsync()
    {
        var userId = _userManager.GetUserId(User)!;
        var isAdmin = User.IsInRole("Admin");
        var vetId = await _randevuService.VeterinerIdGetirAsync(userId);

        IQueryable<EvcilHayvan> sorgu = _context.EvcilHayvanlar.AsNoTracking();
        if (isAdmin)
            return await sorgu.OrderBy(h => h.Ad).ToListAsync();
        if (vetId.HasValue)
            return await sorgu.Where(h => h.Randevular.Any(r => r.VeterinerId == vetId.Value)).OrderBy(h => h.Ad).ToListAsync();
        return await sorgu.Where(h => h.SahipId == userId).OrderBy(h => h.Ad).ToListAsync();
    }

    private async Task<bool> KayitErisimVarMiAsync(int evcilHayvanId, string sahipId)
    {
        var userId = _userManager.GetUserId(User)!;
        if (User.IsInRole("Admin") || sahipId == userId)
            return true;

        var vetId = await _randevuService.VeterinerIdGetirAsync(userId);
        if (vetId.HasValue)
            return await _context.Randevular.AnyAsync(r => r.EvcilHayvanId == evcilHayvanId && r.VeterinerId == vetId.Value);

        return false;
    }
}