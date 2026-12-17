using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Models.ViewModels;

namespace VetKlinik.Controllers;

[Authorize(Roles = "Admin")]
public class VeterinerController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public VeterinerController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var veterinerler = await _context.Veterinerler
            .AsNoTracking()
            .Include(v => v.ApplicationUser)
            .Include(v => v.VeterinerHizmetleri).ThenInclude(vh => vh.Hizmet)
            .Include(v => v.Musaitlikler)
            .Include(v => v.Randevular)
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();

        return View(veterinerler);
    }

    public async Task<IActionResult> Create()
    {
        ViewBag.TumHizmetler = await _context.Hizmetler.AsNoTracking().OrderBy(h => h.Ad).ToListAsync();
        return View(new VeterinerFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VeterinerFormViewModel model)
    {
        if (!string.IsNullOrWhiteSpace(model.Email) && string.IsNullOrWhiteSpace(model.Sifre))
            ModelState.AddModelError(nameof(model.Sifre), "Giriş hesabı oluşturmak için şifre girilmelidir.");

        if (!ModelState.IsValid)
        {
            ViewBag.TumHizmetler = await _context.Hizmetler.AsNoTracking().OrderBy(h => h.Ad).ToListAsync();
            return View(model);
        }

        var klinik = await _context.Klinikler.FirstOrDefaultAsync();
        if (klinik is null)
            return BadRequest("Önce bir klinik tanımlanmalıdır.");

        string? userId = null;
        if (!string.IsNullOrWhiteSpace(model.Email))
        {
            var mevcut = await _userManager.FindByEmailAsync(model.Email.Trim());
            if (mevcut is not null)
            {
                ModelState.AddModelError(nameof(model.Email), "Bu e-posta adresi zaten kullanılıyor.");
                ViewBag.TumHizmetler = await _context.Hizmetler.AsNoTracking().OrderBy(h => h.Ad).ToListAsync();
                return View(model);
            }

            var yeniKullanici = new ApplicationUser
            {
                UserName = model.Email.Trim(),
                Email = model.Email.Trim(),
                AdSoyad = model.AdSoyad.Trim(),
                EmailConfirmed = true
            };

            var createSonuc = await _userManager.CreateAsync(yeniKullanici, model.Sifre!);
            if (!createSonuc.Succeeded)
            {
                foreach (var hata in createSonuc.Errors)
                    ModelState.AddModelError(string.Empty, hata.Description);
                ViewBag.TumHizmetler = await _context.Hizmetler.AsNoTracking().OrderBy(h => h.Ad).ToListAsync();
                return View(model);
            }

            await _userManager.AddToRoleAsync(yeniKullanici, "Veteriner");
            userId = yeniKullanici.Id;
        }

        var vet = new Veteriner
        {
            KlinikId = klinik.Id,
            ApplicationUserId = userId,
            AdSoyad = model.AdSoyad.Trim(),
            UzmanlikAlani = model.UzmanlikAlani.Trim()
        };

        _context.Veterinerler.Add(vet);
        await _context.SaveChangesAsync();

        var gecerliHizmetler = await _context.Hizmetler
            .Where(h => model.SeciliHizmetIdleri.Contains(h.Id))
            .Select(h => h.Id)
            .ToListAsync();

        foreach (var hizmetId in gecerliHizmetler)
        {
            _context.VeterinerHizmetler.Add(new VeterinerHizmet
            {
                VeterinerId = vet.Id,
                HizmetId = hizmetId
            });
        }
        await _context.SaveChangesAsync();

        TempData["Basari"] = $"{vet.AdSoyad} eklendi. Şimdi müsaitlik saatlerini tanımlayabilirsiniz.";
        return RedirectToAction(nameof(Musaitlikler), new { id = vet.Id });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var vet = await _context.Veterinerler
            .Include(v => v.ApplicationUser)
            .Include(v => v.VeterinerHizmetleri)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vet is null)
            return NotFound();

        ViewBag.TumHizmetler = await _context.Hizmetler.AsNoTracking().OrderBy(h => h.Ad).ToListAsync();
        return View(new VeterinerFormViewModel
        {
            Id = vet.Id,
            AdSoyad = vet.AdSoyad,
            UzmanlikAlani = vet.UzmanlikAlani,
            SeciliHizmetIdleri = vet.VeterinerHizmetleri.Select(vh => vh.HizmetId).ToList(),
            MevcutEmail = vet.ApplicationUser?.Email
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VeterinerFormViewModel model)
    {
        if (id != model.Id)
            return BadRequest();

        var vet = await _context.Veterinerler
            .Include(v => v.ApplicationUser)
            .Include(v => v.VeterinerHizmetleri)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vet is null)
            return NotFound();

        if (vet.ApplicationUserId is null && !string.IsNullOrWhiteSpace(model.Email) && string.IsNullOrWhiteSpace(model.Sifre))
            ModelState.AddModelError(nameof(model.Sifre), "Yeni giriş hesabı oluşturmak için şifre girilmelidir.");

        if (!ModelState.IsValid)
        {
            model.MevcutEmail = vet.ApplicationUser?.Email;
            ViewBag.TumHizmetler = await _context.Hizmetler.AsNoTracking().OrderBy(h => h.Ad).ToListAsync();
            return View(model);
        }

        if (vet.ApplicationUserId is null && !string.IsNullOrWhiteSpace(model.Email))
        {
            var mevcut = await _userManager.FindByEmailAsync(model.Email.Trim());
            if (mevcut is not null)
            {
                ModelState.AddModelError(nameof(model.Email), "Bu e-posta adresi zaten kullanılıyor.");
                ViewBag.TumHizmetler = await _context.Hizmetler.AsNoTracking().OrderBy(h => h.Ad).ToListAsync();
                return View(model);
            }

            var yeniKullanici = new ApplicationUser
            {
                UserName = model.Email.Trim(),
                Email = model.Email.Trim(),
                AdSoyad = model.AdSoyad.Trim(),
                EmailConfirmed = true
            };

            var createSonuc = await _userManager.CreateAsync(yeniKullanici, model.Sifre!);
            if (!createSonuc.Succeeded)
            {
                foreach (var hata in createSonuc.Errors)
                    ModelState.AddModelError(string.Empty, hata.Description);
                ViewBag.TumHizmetler = await _context.Hizmetler.AsNoTracking().OrderBy(h => h.Ad).ToListAsync();
                return View(model);
            }

            await _userManager.AddToRoleAsync(yeniKullanici, "Veteriner");
            vet.ApplicationUserId = yeniKullanici.Id;
        }

        vet.AdSoyad = model.AdSoyad.Trim();
        vet.UzmanlikAlani = model.UzmanlikAlani.Trim();

        _context.VeterinerHizmetler.RemoveRange(vet.VeterinerHizmetleri);
        var gecerliHizmetler = await _context.Hizmetler
            .Where(h => model.SeciliHizmetIdleri.Contains(h.Id))
            .Select(h => h.Id)
            .ToListAsync();

        foreach (var hizmetId in gecerliHizmetler)
        {
            _context.VeterinerHizmetler.Add(new VeterinerHizmet
            {
                VeterinerId = vet.Id,
                HizmetId = hizmetId
            });
        }

        await _context.SaveChangesAsync();
        TempData["Basari"] = $"{vet.AdSoyad} bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var vet = await _context.Veterinerler
            .AsNoTracking()
            .Include(v => v.Randevular)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vet is null)
            return NotFound();

        return View(vet);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var vet = await _context.Veterinerler
            .Include(v => v.Randevular)
            .Include(v => v.VeterinerHizmetleri)
            .Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vet is null)
            return NotFound();

        if (vet.Randevular.Count > 0)
        {
            TempData["Hata"] = "Randevu geçmişi bulunan veteriner silinemez.";
            return RedirectToAction(nameof(Index));
        }

        _context.VeterinerHizmetler.RemoveRange(vet.VeterinerHizmetleri);
        _context.VeterinerMusaitlikler.RemoveRange(vet.Musaitlikler);
        _context.Veterinerler.Remove(vet);
        await _context.SaveChangesAsync();

        TempData["Basari"] = "Veteriner kaydı silindi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Musaitlikler(int id)
    {
        var vet = await _context.Veterinerler
            .AsNoTracking()
            .Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vet is null)
            return NotFound();

        ViewBag.Veteriner = vet;
        return View(new MusaitlikEkleViewModel { VeterinerId = vet.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikEkle(MusaitlikEkleViewModel model)
    {
        var vet = await _context.Veterinerler
            .Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.Id == model.VeterinerId);

        if (vet is null)
            return NotFound();

        if (model.BitisSaati <= model.BaslangicSaati)
            ModelState.AddModelError(nameof(model.BitisSaati), "Bitiş saati, başlangıç saatinden sonra olmalıdır.");

        var cakisiyor = vet.Musaitlikler.Any(m =>
            m.Gun == model.Gun
            && model.BaslangicSaati < m.BitisSaati
            && model.BitisSaati > m.BaslangicSaati);

        if (cakisiyor)
            ModelState.AddModelError(string.Empty, "Seçilen gün ve saat aralığı mevcut bir müsaitlik kaydıyla çakışıyor.");

        if (!ModelState.IsValid)
        {
            ViewBag.Veteriner = vet;
            return View("Musaitlikler", model);
        }

        _context.VeterinerMusaitlikler.Add(new VeterinerMusaitlik
        {
            VeterinerId = vet.Id,
            Gun = model.Gun,
            BaslangicSaati = model.BaslangicSaati,
            BitisSaati = model.BitisSaati
        });
        await _context.SaveChangesAsync();

        TempData["Basari"] = "Müsaitlik aralığı eklendi.";
        return RedirectToAction(nameof(Musaitlikler), new { id = vet.Id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikSil(int musaitlikId)
    {
        var kayit = await _context.VeterinerMusaitlikler.FindAsync(musaitlikId);
        if (kayit is null)
            return NotFound();

        var vetId = kayit.VeterinerId;
        _context.VeterinerMusaitlikler.Remove(kayit);
        await _context.SaveChangesAsync();

        TempData["Basari"] = "Müsaitlik aralığı silindi.";
        return RedirectToAction(nameof(Musaitlikler), new { id = vetId });
    }
}