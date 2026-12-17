using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Models.Dto;
using VetKlinik.Models.ViewModels;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

[Authorize]
public class RandevuController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RandevuService _randevuService;

    public RandevuController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        RandevuService randevuService)
    {
        _context = context;
        _userManager = userManager;
        _randevuService = randevuService;
    }

    public async Task<IActionResult> Index()
    {
        var userId = _userManager.GetUserId(User)!;
        var isAdmin = User.IsInRole("Admin");
        var vetId = await _randevuService.VeterinerIdGetirAsync(userId);

        var randevular = await _randevuService.RandevulariGetirAsync(userId, isAdmin, vetId);
        return View(randevular);
    }

    public async Task<IActionResult> Details(int id)
    {
        var userId = _userManager.GetUserId(User)!;
        var isAdmin = User.IsInRole("Admin");
        var vetId = await _randevuService.VeterinerIdGetirAsync(userId);

        var sonuc = await _randevuService.RandevuDetayGetirAsync(id, userId, isAdmin, vetId);
        if (!sonuc.Basarili)
            return sonuc.DurumKodu == 404 ? NotFound() : Forbid();

        return View(sonuc.Veri);
    }

    [HttpGet]
    public async Task<IActionResult> UygunSaatler(int hizmetId, string tarih)
    {
        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", out var secilenTarih))
            return BadRequest(new { mesaj = "Tarih YYYY-AA-GG formatında olmalıdır." });

        var sonuc = await _randevuService.UygunSaatleriGetirAsync(hizmetId, secilenTarih);
        if (!sonuc.Basarili)
            return StatusCode(sonuc.DurumKodu, new { mesaj = sonuc.Mesaj });

        return Ok(sonuc.Veri);
    }

    [Authorize(Roles = "Uye,Admin")]
    public async Task<IActionResult> Create()
    {
        await FormListeleriniDoldurAsync();
        return View(new RandevuOlusturViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Uye,Admin")]
    public async Task<IActionResult> Create(RandevuOlusturViewModel model)
    {
        if (!TimeSpan.TryParse(model.Saat, out var saat))
            ModelState.AddModelError(nameof(model.Saat), "Geçerli bir saat seçiniz (ör. 10:30).");

        if (ModelState.IsValid)
        {
            var userId = _userManager.GetUserId(User)!;
            var isAdmin = User.IsInRole("Admin");

            var istek = new RandevuOlusturIstegi
            {
                EvcilHayvanId = model.EvcilHayvanId,
                VeterinerId = model.VeterinerId,
                HizmetId = model.HizmetId,
                BaslangicZamani = model.Tarih.Date.Add(saat)
            };

            var sonuc = await _randevuService.RandevuOlusturAsync(istek, userId, isAdmin);
            if (sonuc.Basarili)
            {
                TempData["Basari"] = sonuc.Mesaj;
                return RedirectToAction(nameof(Index));
            }

            if (sonuc.DurumKodu == 403)
                return Forbid();

            ModelState.AddModelError(string.Empty, sonuc.Mesaj);
        }

        await FormListeleriniDoldurAsync(model.EvcilHayvanId, model.HizmetId, model.VeterinerId);
        return View(model);
    }

    [Authorize(Roles = "Uye,Admin")]
    public async Task<IActionResult> Edit(int id)
    {
        var randevu = await _context.Randevular
            .Include(r => r.EvcilHayvan)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (randevu is null)
            return NotFound();

        var userId = _userManager.GetUserId(User)!;
        var isAdmin = User.IsInRole("Admin");
        if (!isAdmin && randevu.EvcilHayvan!.SahipId != userId)
            return Forbid();

        if (!isAdmin && randevu.Durum != RandevuDurumu.Bekliyor)
        {
            TempData["Hata"] = "Yalnızca 'Bekliyor' durumundaki randevular düzenlenebilir.";
            return RedirectToAction(nameof(Index));
        }

        await HizmetVeVeterinerListesiDoldurAsync(randevu.HizmetId, randevu.VeterinerId);
        return View(new RandevuDuzenleViewModel
        {
            Id = randevu.Id,
            HayvanAdi = randevu.EvcilHayvan!.Ad,
            HizmetId = randevu.HizmetId,
            VeterinerId = randevu.VeterinerId,
            Tarih = randevu.BaslangicZamani.Date,
            Saat = randevu.BaslangicZamani.ToString("HH:mm")
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Uye,Admin")]
    public async Task<IActionResult> Edit(int id, RandevuDuzenleViewModel model)
    {
        if (id != model.Id)
            return BadRequest();

        var randevu = await _context.Randevular
            .Include(r => r.EvcilHayvan)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (randevu is null)
            return NotFound();

        var userId = _userManager.GetUserId(User)!;
        var isAdmin = User.IsInRole("Admin");
        if (!isAdmin && randevu.EvcilHayvan!.SahipId != userId)
            return Forbid();

        if (!isAdmin && randevu.Durum != RandevuDurumu.Bekliyor)
        {
            TempData["Hata"] = "Yalnızca 'Bekliyor' durumundaki randevular düzenlenebilir.";
            return RedirectToAction(nameof(Index));
        }

        if (!TimeSpan.TryParse(model.Saat, out var saat))
            ModelState.AddModelError(nameof(model.Saat), "Geçerli bir saat giriniz.");

        if (ModelState.IsValid)
        {
            var hizmet = await _context.Hizmetler.FindAsync(model.HizmetId);
            var vet = await _context.Veterinerler
                .Include(v => v.VeterinerHizmetleri)
                .Include(v => v.Musaitlikler)
                .FirstOrDefaultAsync(v => v.Id == model.VeterinerId);

            if (hizmet is null || vet is null)
            {
                ModelState.AddModelError(string.Empty, "Seçilen hizmet veya veteriner bulunamadı.");
            }
            else if (!vet.VeterinerHizmetleri.Any(vh => vh.HizmetId == hizmet.Id))
            {
                ModelState.AddModelError(string.Empty, $"{vet.AdSoyad} '{hizmet.Ad}' hizmetini vermemektedir.");
            }
            else
            {
                var yeniBaslangic = model.Tarih.Date.Add(saat);
                var yeniBitis = yeniBaslangic.AddMinutes(hizmet.SureDakika);

                if (yeniBaslangic <= DateTime.Now)
                {
                    ModelState.AddModelError(string.Empty, "Geçmiş bir tarih veya saat seçilemez.");
                }
                else if (yeniBaslangic.Date != yeniBitis.Date)
                {
                    ModelState.AddModelError(string.Empty, "Randevu aynı gün içinde tamamlanmalıdır.");
                }
                else
                {
                    var musaitMi = vet.Musaitlikler.Any(m =>
                        m.Gun == yeniBaslangic.DayOfWeek
                        && m.BaslangicSaati <= yeniBaslangic.TimeOfDay
                        && m.BitisSaati >= yeniBitis.TimeOfDay);

                    if (!musaitMi)
                    {
                        ModelState.AddModelError(string.Empty, $"{vet.AdSoyad} seçilen gün ve saatte müsait değildir.");
                    }
                    else
                    {
                        var gunBas = yeniBaslangic.Date.AddDays(-1);
                        var gunSon = yeniBaslangic.Date.AddDays(1);

                        var vetCakisma = (await _context.Randevular.AsNoTracking()
                            .Where(r => r.Id != randevu.Id && r.VeterinerId == vet.Id && r.Durum != RandevuDurumu.Reddedildi
                                && r.BaslangicZamani >= gunBas && r.BaslangicZamani < gunSon)
                            .ToListAsync())
                            .Any(r => yeniBaslangic < r.BaslangicZamani.AddMinutes(r.SureDakika) && yeniBitis > r.BaslangicZamani);

                        var hayvanCakisma = (await _context.Randevular.AsNoTracking()
                            .Where(r => r.Id != randevu.Id && r.EvcilHayvanId == randevu.EvcilHayvanId && r.Durum != RandevuDurumu.Reddedildi
                                && r.BaslangicZamani >= gunBas && r.BaslangicZamani < gunSon)
                            .ToListAsync())
                            .Any(r => yeniBaslangic < r.BaslangicZamani.AddMinutes(r.SureDakika) && yeniBitis > r.BaslangicZamani);

                        if (vetCakisma)
                        {
                            ModelState.AddModelError(string.Empty, $"{vet.AdSoyad} adlı hekimin seçilen saatte başka bir randevusu var.");
                        }
                        else if (hayvanCakisma)
                        {
                            ModelState.AddModelError(string.Empty, $"{randevu.EvcilHayvan!.Ad} için seçilen saatte başka bir aktif randevu var.");
                        }
                        else
                        {
                            randevu.HizmetId = hizmet.Id;
                            randevu.VeterinerId = vet.Id;
                            randevu.BaslangicZamani = yeniBaslangic;
                            randevu.SureDakika = hizmet.SureDakika;
                            randevu.Ucret = hizmet.Ucret;
                            await _context.SaveChangesAsync();

                            TempData["Basari"] = "Randevu güncellendi.";
                            return RedirectToAction(nameof(Index));
                        }
                    }
                }
            }
        }

        model.HayvanAdi = randevu.EvcilHayvan!.Ad;
        await HizmetVeVeterinerListesiDoldurAsync(model.HizmetId, model.VeterinerId);
        return View(model);
    }

    [Authorize(Roles = "Uye,Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var userId = _userManager.GetUserId(User)!;
        var isAdmin = User.IsInRole("Admin");
        var sonuc = await _randevuService.RandevuDetayGetirAsync(id, userId, isAdmin, null);
        if (!sonuc.Basarili)
            return sonuc.DurumKodu == 404 ? NotFound() : Forbid();

        if (!isAdmin && sonuc.Veri!.Durum != RandevuDurumu.Bekliyor)
        {
            TempData["Hata"] = "Yalnızca 'Bekliyor' durumundaki randevular silinebilir.";
            return RedirectToAction(nameof(Index));
        }

        return View(sonuc.Veri);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Uye,Admin")]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var randevu = await _context.Randevular
            .Include(r => r.EvcilHayvan)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (randevu is null)
            return NotFound();

        var userId = _userManager.GetUserId(User)!;
        var isAdmin = User.IsInRole("Admin");
        if (!isAdmin && randevu.EvcilHayvan!.SahipId != userId)
            return Forbid();

        if (!isAdmin && randevu.Durum != RandevuDurumu.Bekliyor)
        {
            TempData["Hata"] = "Yalnızca 'Bekliyor' durumundaki randevular silinebilir.";
            return RedirectToAction(nameof(Index));
        }

        _context.Randevular.Remove(randevu);
        await _context.SaveChangesAsync();

        TempData["Basari"] = "Randevu silindi.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Veteriner")]
    public async Task<IActionResult> DurumGuncelle(int id, RandevuDurumu durum)
    {
        var userId = _userManager.GetUserId(User)!;
        var isAdmin = User.IsInRole("Admin");
        var vetId = await _randevuService.VeterinerIdGetirAsync(userId);

        var sonuc = await _randevuService.DurumGuncelleAsync(id, durum, isAdmin, vetId);
        if (!sonuc.Basarili)
        {
            if (sonuc.DurumKodu == 403)
                return Forbid();
            TempData["Hata"] = sonuc.Mesaj;
        }
        else
        {
            TempData["Basari"] = sonuc.Mesaj;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Veteriner")]
    public async Task<IActionResult> MuayeneNotu(int id, string muayeneNotu)
    {
        var userId = _userManager.GetUserId(User)!;
        var isAdmin = User.IsInRole("Admin");
        var vetId = await _randevuService.VeterinerIdGetirAsync(userId);

        var sonuc = await _randevuService.MuayeneNotuEkleAsync(id, muayeneNotu, isAdmin, vetId);
        if (!sonuc.Basarili)
        {
            if (sonuc.DurumKodu == 403)
                return Forbid();
            TempData["Hata"] = sonuc.Mesaj;
        }
        else
        {
            TempData["Basari"] = sonuc.Mesaj;
        }

        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task FormListeleriniDoldurAsync(int? hayvanId = null, int? hizmetId = null, int? vetId = null)
    {
        var userId = _userManager.GetUserId(User)!;
        var isAdmin = User.IsInRole("Admin");

        var hayvanSorgu = _context.EvcilHayvanlar.AsNoTracking().Include(e => e.Sahip).AsQueryable();
        if (!isAdmin)
            hayvanSorgu = hayvanSorgu.Where(e => e.SahipId == userId);

        var hayvanlar = await hayvanSorgu.OrderBy(e => e.Ad).ToListAsync();
        ViewBag.HayvanSayisi = hayvanlar.Count;
        ViewBag.Hayvanlar = new SelectList(
            hayvanlar.Select(h => new { h.Id, Etiket = isAdmin ? $"{h.Ad} ({h.Sahip?.AdSoyad})" : $"{h.Ad} ({h.Tur})" }),
            "Id", "Etiket", hayvanId);

        await HizmetVeVeterinerListesiDoldurAsync(hizmetId, vetId);
    }

    private async Task HizmetVeVeterinerListesiDoldurAsync(int? hizmetId = null, int? vetId = null)
    {
        var hizmetler = await _context.Hizmetler.AsNoTracking().OrderBy(h => h.Ad).ToListAsync();
        var veterinerler = await _context.Veterinerler.AsNoTracking().OrderBy(v => v.AdSoyad).ToListAsync();

        ViewBag.Hizmetler = new SelectList(
            hizmetler.Select(h => new { h.Id, Etiket = $"{h.Ad} ({h.SureDakika} dk - {h.Ucret:N0} TL)" }),
            "Id", "Etiket", hizmetId);
        ViewBag.Veterinerler = new SelectList(
            veterinerler.Select(v => new { v.Id, Etiket = $"{v.AdSoyad} - {v.UzmanlikAlani}" }),
            "Id", "Etiket", vetId);
    }
}