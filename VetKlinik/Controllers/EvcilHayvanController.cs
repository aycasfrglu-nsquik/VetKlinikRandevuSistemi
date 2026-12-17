using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Models.ViewModels;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

[Authorize]
public class EvcilHayvanController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IWebHostEnvironment _env;
    private readonly RandevuService _randevuService;

    private static readonly string[] IzinliUzantilar = [".jpg", ".jpeg", ".png", ".webp"];
    private const long MaksDosyaBoyutu = 2 * 1024 * 1024; // 2 MB

    public EvcilHayvanController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        IWebHostEnvironment env,
        RandevuService randevuService)
    {
        _context = context;
        _userManager = userManager;
        _env = env;
        _randevuService = randevuService;
    }

    public async Task<IActionResult> Index()
    {
        var userId = _userManager.GetUserId(User)!;
        var isAdmin = User.IsInRole("Admin");
        var vetId = await _randevuService.VeterinerIdGetirAsync(userId);

        IQueryable<EvcilHayvan> sorgu = _context.EvcilHayvanlar
            .AsNoTracking()
            .Include(e => e.Sahip)
            .Include(e => e.AsiKayitlari);

        if (isAdmin)
        {
            // Admin tum hayvanlari gorur
        }
        else if (vetId.HasValue)
        {
            sorgu = sorgu.Where(e => e.Randevular.Any(r => r.VeterinerId == vetId.Value));
        }
        else
        {
            sorgu = sorgu.Where(e => e.SahipId == userId);
        }

        var liste = await sorgu.OrderBy(e => e.Ad).ToListAsync();
        return View(liste);
    }

    public async Task<IActionResult> Details(int id)
    {
        var hayvan = await _context.EvcilHayvanlar
            .AsNoTracking()
            .Include(e => e.Sahip)
            .Include(e => e.AsiKayitlari)
            .Include(e => e.Randevular).ThenInclude(r => r.Hizmet)
            .Include(e => e.Randevular).ThenInclude(r => r.Veteriner)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (hayvan is null)
            return NotFound();

        if (!await ErisimVarMiAsync(hayvan))
            return Forbid();

        return View(hayvan);
    }

    [Authorize(Roles = "Uye,Admin")]
    public IActionResult Create()
    {
        return View(new EvcilHayvanFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Uye,Admin")]
    public async Task<IActionResult> Create(EvcilHayvanFormViewModel model)
    {
        if (model.DogumTarihi.Date > DateTime.Today)
            ModelState.AddModelError(nameof(model.DogumTarihi), "Doğum tarihi bugünden ileri bir tarih olamaz.");

        if (!ModelState.IsValid)
            return View(model);

        string? fotoYolu = null;
        if (model.FotografDosyasi is { Length: > 0 })
        {
            var (basarili, sonuc) = await FotografKaydetAsync(model.FotografDosyasi);
            if (!basarili)
            {
                ModelState.AddModelError(nameof(model.FotografDosyasi), sonuc);
                return View(model);
            }
            fotoYolu = sonuc;
        }

        var hayvan = new EvcilHayvan
        {
            SahipId = _userManager.GetUserId(User)!,
            Ad = model.Ad.Trim(),
            Tur = model.Tur.Trim(),
            Irk = model.Irk.Trim(),
            DogumTarihi = model.DogumTarihi.Date,
            Kilo = model.Kilo,
            FotografYolu = fotoYolu
        };

        _context.EvcilHayvanlar.Add(hayvan);
        await _context.SaveChangesAsync();

        TempData["Basari"] = $"{hayvan.Ad} başarıyla kaydedildi.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Uye,Admin")]
    public async Task<IActionResult> Edit(int id)
    {
        var hayvan = await _context.EvcilHayvanlar.FindAsync(id);
        if (hayvan is null)
            return NotFound();

        var userId = _userManager.GetUserId(User)!;
        if (!User.IsInRole("Admin") && hayvan.SahipId != userId)
            return Forbid();

        var model = new EvcilHayvanFormViewModel
        {
            Id = hayvan.Id,
            Ad = hayvan.Ad,
            Tur = hayvan.Tur,
            Irk = hayvan.Irk,
            DogumTarihi = hayvan.DogumTarihi,
            Kilo = hayvan.Kilo,
            MevcutFotografYolu = hayvan.FotografYolu
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Uye,Admin")]
    public async Task<IActionResult> Edit(int id, EvcilHayvanFormViewModel model)
    {
        if (id != model.Id)
            return BadRequest();

        var hayvan = await _context.EvcilHayvanlar.FindAsync(id);
        if (hayvan is null)
            return NotFound();

        var userId = _userManager.GetUserId(User)!;
        if (!User.IsInRole("Admin") && hayvan.SahipId != userId)
            return Forbid();

        if (model.DogumTarihi.Date > DateTime.Today)
            ModelState.AddModelError(nameof(model.DogumTarihi), "Doğum tarihi bugünden ileri bir tarih olamaz.");

        if (!ModelState.IsValid)
        {
            model.MevcutFotografYolu = hayvan.FotografYolu;
            return View(model);
        }

        if (model.FotografDosyasi is { Length: > 0 })
        {
            var (basarili, sonuc) = await FotografKaydetAsync(model.FotografDosyasi);
            if (!basarili)
            {
                ModelState.AddModelError(nameof(model.FotografDosyasi), sonuc);
                model.MevcutFotografYolu = hayvan.FotografYolu;
                return View(model);
            }
            FotografSil(hayvan.FotografYolu);
            hayvan.FotografYolu = sonuc;
        }

        hayvan.Ad = model.Ad.Trim();
        hayvan.Tur = model.Tur.Trim();
        hayvan.Irk = model.Irk.Trim();
        hayvan.DogumTarihi = model.DogumTarihi.Date;
        hayvan.Kilo = model.Kilo;

        await _context.SaveChangesAsync();
        TempData["Basari"] = $"{hayvan.Ad} bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Uye,Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var hayvan = await _context.EvcilHayvanlar
            .AsNoTracking()
            .Include(e => e.Randevular)
            .Include(e => e.AsiKayitlari)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (hayvan is null)
            return NotFound();

        var userId = _userManager.GetUserId(User)!;
        if (!User.IsInRole("Admin") && hayvan.SahipId != userId)
            return Forbid();

        return View(hayvan);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Uye,Admin")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var hayvan = await _context.EvcilHayvanlar
            .Include(e => e.Randevular)
            .Include(e => e.AsiKayitlari)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (hayvan is null)
            return NotFound();

        var userId = _userManager.GetUserId(User)!;
        if (!User.IsInRole("Admin") && hayvan.SahipId != userId)
            return Forbid();

        if (hayvan.Randevular.Count > 0)
        {
            TempData["Hata"] = "Randevu geçmişi bulunan evcil hayvan silinemez.";
            return RedirectToAction(nameof(Index));
        }

        FotografSil(hayvan.FotografYolu);
        _context.EvcilHayvanlar.Remove(hayvan);
        await _context.SaveChangesAsync();

        TempData["Basari"] = "Evcil hayvan kaydı silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<bool> ErisimVarMiAsync(EvcilHayvan hayvan)
    {
        var userId = _userManager.GetUserId(User)!;
        if (User.IsInRole("Admin") || hayvan.SahipId == userId)
            return true;

        var vetId = await _randevuService.VeterinerIdGetirAsync(userId);
        if (vetId.HasValue)
        {
            return await _context.Randevular
                .AnyAsync(r => r.EvcilHayvanId == hayvan.Id && r.VeterinerId == vetId.Value);
        }

        return false;
    }

    private async Task<(bool Basarili, string Sonuc)> FotografKaydetAsync(IFormFile dosya)
    {
        if (dosya.Length > MaksDosyaBoyutu)
            return (false, "Fotoğraf boyutu en fazla 2 MB olabilir.");

        var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();
        if (!IzinliUzantilar.Contains(uzanti))
            return (false, "Sadece .jpg, .jpeg, .png veya .webp dosyaları yüklenebilir.");

        var klasor = Path.Combine(_env.WebRootPath, "uploads", "hayvanlar");
        Directory.CreateDirectory(klasor);

        var dosyaAdi = $"{Guid.NewGuid():N}{uzanti}";
        var tamYol = Path.Combine(klasor, dosyaAdi);

        await using var akis = new FileStream(tamYol, FileMode.Create);
        await dosya.CopyToAsync(akis);

        return (true, $"/uploads/hayvanlar/{dosyaAdi}");
    }

    private void FotografSil(string? goreceliYol)
    {
        if (string.IsNullOrWhiteSpace(goreceliYol) || !goreceliYol.StartsWith("/uploads/hayvanlar/"))
            return;

        var tamYol = Path.Combine(_env.WebRootPath, goreceliYol.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
        if (System.IO.File.Exists(tamYol))
            System.IO.File.Delete(tamYol);
    }
}