using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Models.ViewModels;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RandevuService _randevuService;
    private readonly VeterinerRaporService _raporService;

    public AdminController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        RandevuService randevuService,
        VeterinerRaporService raporService)
    {
        _context = context;
        _userManager = userManager;
        _randevuService = randevuService;
        _raporService = raporService;
    }

    public async Task<IActionResult> Index()
    {
        var userId = _userManager.GetUserId(User)!;
        var klinik = await _context.Klinikler.AsNoTracking().FirstOrDefaultAsync();
        var randevular = await _randevuService.RandevulariGetirAsync(userId, true, null);
        var rapor = await _raporService.HizmetCiroRaporuGetirAsync();

        var model = new AdminPanelViewModel
        {
            KlinikAdi = klinik?.Ad ?? "Tanımlı Klinik Yok",
            ToplamHizmet = await _context.Hizmetler.CountAsync(),
            ToplamVeteriner = await _context.Veterinerler.CountAsync(),
            ToplamHayvan = await _context.EvcilHayvanlar.CountAsync(),
            ToplamRandevu = randevular.Count,
            BekleyenRandevu = randevular.Count(r => r.Durum == RandevuDurumu.Bekliyor),
            OnaylananRandevu = randevular.Count(r => r.Durum == RandevuDurumu.Onaylandi),
            TamamlananRandevu = randevular.Count(r => r.Durum == RandevuDurumu.Tamamlandi),
            ToplamCiro = rapor.Sum(x => x.TamamlananCiro),
            BeklenenCiro = rapor.Sum(x => x.BeklenenCiro),
            BekleyenRandevular = randevular
                .Where(r => r.Durum == RandevuDurumu.Bekliyor)
                .OrderBy(r => r.BaslangicZamani)
                .Take(8)
                .ToList(),
            HizmetRaporu = rapor
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Klinik()
    {
        var klinik = await _context.Klinikler.FirstOrDefaultAsync();
        if (klinik is null)
            return NotFound("Sistemde tanımlı klinik bulunamadı.");

        return View(new KlinikDuzenleViewModel
        {
            Id = klinik.Id,
            Ad = klinik.Ad,
            Adres = klinik.Adres,
            Telefon = klinik.Telefon,
            AcilisSaati = klinik.AcilisSaati,
            KapanisSaati = klinik.KapanisSaati
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Klinik(KlinikDuzenleViewModel model)
    {
        if (model.KapanisSaati <= model.AcilisSaati)
            ModelState.AddModelError(nameof(model.KapanisSaati), "Kapanış saati, açılış saatinden sonra olmalıdır.");

        if (!ModelState.IsValid)
            return View(model);

        var klinik = await _context.Klinikler.FindAsync(model.Id);
        if (klinik is null)
            return NotFound();

        klinik.Ad = model.Ad.Trim();
        klinik.Adres = model.Adres.Trim();
        klinik.Telefon = model.Telefon.Trim();
        klinik.AcilisSaati = model.AcilisSaati;
        klinik.KapanisSaati = model.KapanisSaati;

        await _context.SaveChangesAsync();
        TempData["Basari"] = "Klinik bilgileri güncellendi.";
        return RedirectToAction(nameof(Klinik));
    }

    [HttpGet]
    public async Task<IActionResult> Rapor(DateTime? baslangic = null, DateTime? bitis = null)
    {
        if (baslangic.HasValue && bitis.HasValue && baslangic.Value.Date > bitis.Value.Date)
        {
            TempData["Hata"] = "Başlangıç tarihi, bitiş tarihinden sonra olamaz.";
            bitis = null;
        }

        ViewBag.Baslangic = baslangic?.ToString("yyyy-MM-dd");
        ViewBag.Bitis = bitis?.ToString("yyyy-MM-dd");

        var rapor = await _raporService.HizmetCiroRaporuGetirAsync(baslangic, bitis);
        return View(rapor);
    }
}