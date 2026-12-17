using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Models.Dto;

namespace VetKlinik.Services;

public class RandevuService
{
    private readonly ApplicationDbContext _context;

    public RandevuService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<int?> VeterinerIdGetirAsync(string userId)
    {
        return await _context.Veterinerler
            .Where(v => v.ApplicationUserId == userId)
            .Select(v => (int?)v.Id)
            .FirstOrDefaultAsync();
    }

    public async Task<IslemSonucu<List<UygunHekimSlotlariDto>>> UygunSaatleriGetirAsync(int hizmetId, DateOnly tarih)
    {
        var hizmet = await _context.Hizmetler.AsNoTracking().FirstOrDefaultAsync(h => h.Id == hizmetId);
        if (hizmet is null)
            return IslemSonucu<List<UygunHekimSlotlariDto>>.Hata("Seçilen hizmet bulunamadı.", 404);

        var bugun = DateOnly.FromDateTime(DateTime.Today);
        if (tarih < bugun)
            return IslemSonucu<List<UygunHekimSlotlariDto>>.Hata("Geçmiş bir tarih için uygun saat sorgulanamaz.", 400);

        var gun = tarih.DayOfWeek;
        var gunBaslangic = tarih.ToDateTime(TimeOnly.MinValue);
        var gunBitis = gunBaslangic.AddDays(1);

        var veterinerler = await _context.Veterinerler
            .AsNoTracking()
            .Where(v => v.VeterinerHizmetleri.Any(vh => vh.HizmetId == hizmetId))
            .Include(v => v.Musaitlikler.Where(m => m.Gun == gun))
            .ToListAsync();

        var vetIdler = veterinerler.Select(v => v.Id).ToList();
        var mevcutRandevular = await _context.Randevular
            .AsNoTracking()
            .Where(r => vetIdler.Contains(r.VeterinerId)
                && r.Durum != RandevuDurumu.Reddedildi
                && r.BaslangicZamani >= gunBaslangic.AddDays(-1)
                && r.BaslangicZamani < gunBitis)
            .ToListAsync();

        var adimDakika = hizmet.SureDakika <= 15 ? 15 : 30;
        var simdi = DateTime.Now;
        var sonuc = new List<UygunHekimSlotlariDto>();

        foreach (var vet in veterinerler)
        {
            var vetRandevular = mevcutRandevular.Where(r => r.VeterinerId == vet.Id).ToList();
            var slotSet = new SortedSet<TimeSpan>();

            foreach (var aralik in vet.Musaitlikler.OrderBy(m => m.BaslangicSaati))
            {
                for (var saat = aralik.BaslangicSaati;
                     saat.Add(TimeSpan.FromMinutes(hizmet.SureDakika)) <= aralik.BitisSaati;
                     saat = saat.Add(TimeSpan.FromMinutes(adimDakika)))
                {
                    var slotBaslangic = gunBaslangic.Add(saat);
                    var slotBitis = slotBaslangic.AddMinutes(hizmet.SureDakika);

                    if (slotBaslangic <= simdi)
                        continue;

                    var cakisiyorMu = vetRandevular.Any(r =>
                        slotBaslangic < r.BaslangicZamani.AddMinutes(r.SureDakika)
                        && slotBitis > r.BaslangicZamani);

                    if (!cakisiyorMu)
                        slotSet.Add(saat);
                }
            }

            if (slotSet.Count > 0)
            {
                sonuc.Add(new UygunHekimSlotlariDto
                {
                    VeterinerId = vet.Id,
                    VeterinerAdSoyad = vet.AdSoyad,
                    UzmanlikAlani = vet.UzmanlikAlani,
                    HizmetId = hizmet.Id,
                    HizmetAdi = hizmet.Ad,
                    SureDakika = hizmet.SureDakika,
                    Ucret = hizmet.Ucret,
                    UygunSaatler = slotSet.Select(s => $"{s.Hours:D2}:{s.Minutes:D2}").ToList()
                });
            }
        }

        return IslemSonucu<List<UygunHekimSlotlariDto>>.Tamam(sonuc);
    }

    public async Task<IslemSonucu<RandevuDto>> RandevuOlusturAsync(RandevuOlusturIstegi istek, string userId, bool isAdmin)
    {
        var hayvan = await _context.EvcilHayvanlar
            .Include(e => e.Sahip)
            .FirstOrDefaultAsync(e => e.Id == istek.EvcilHayvanId);

        if (hayvan is null)
            return IslemSonucu<RandevuDto>.Hata("Evcil hayvan bulunamadı.", 404);

        if (!isAdmin && hayvan.SahipId != userId)
            return IslemSonucu<RandevuDto>.Hata("Yalnızca kendi evcil hayvanınız için randevu oluşturabilirsiniz.", 403);

        var hizmet = await _context.Hizmetler.FirstOrDefaultAsync(h => h.Id == istek.HizmetId);
        if (hizmet is null)
            return IslemSonucu<RandevuDto>.Hata("Seçilen hizmet bulunamadı.", 404);

        var veteriner = await _context.Veterinerler
            .Include(v => v.VeterinerHizmetleri)
            .Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.Id == istek.VeterinerId);

        if (veteriner is null)
            return IslemSonucu<RandevuDto>.Hata("Seçilen veteriner hekim bulunamadı.", 404);

        if (!veteriner.VeterinerHizmetleri.Any(vh => vh.HizmetId == hizmet.Id))
            return IslemSonucu<RandevuDto>.Hata($"{veteriner.AdSoyad} '{hizmet.Ad}' hizmetini vermemektedir.", 400);

        var baslangic = new DateTime(
            istek.BaslangicZamani.Year,
            istek.BaslangicZamani.Month,
            istek.BaslangicZamani.Day,
            istek.BaslangicZamani.Hour,
            istek.BaslangicZamani.Minute, 0);
        var bitis = baslangic.AddMinutes(hizmet.SureDakika);

        if (baslangic <= DateTime.Now)
            return IslemSonucu<RandevuDto>.Hata("Geçmiş bir tarih veya saat için randevu oluşturulamaz.", 400);

        if (baslangic.Date != bitis.Date)
            return IslemSonucu<RandevuDto>.Hata("Randevu aynı gün içinde tamamlanmalıdır.", 400);

        var gunMusaitlikleri = veteriner.Musaitlikler
            .Where(m => m.Gun == baslangic.DayOfWeek)
            .OrderBy(m => m.BaslangicSaati)
            .ToList();

        if (gunMusaitlikleri.Count == 0)
            return IslemSonucu<RandevuDto>.Hata($"{veteriner.AdSoyad}, {Yardimcilar.GunAdi(baslangic.DayOfWeek)} günü çalışmamaktadır.", 400);

        var icindeMi = gunMusaitlikleri.Any(m =>
            m.BaslangicSaati <= baslangic.TimeOfDay && m.BitisSaati >= bitis.TimeOfDay);

        if (!icindeMi)
        {
            var saatMetni = string.Join(", ", gunMusaitlikleri.Select(m => $"{m.BaslangicSaati:hh\\:mm}-{m.BitisSaati:hh\\:mm}"));
            return IslemSonucu<RandevuDto>.Hata(
                $"Seçilen saat aralığı ({baslangic:HH:mm}-{bitis:HH:mm}), {veteriner.AdSoyad} adlı hekimin çalışma saatleri ({saatMetni}) dışındadır.",
                400);
        }

        var gunBas = baslangic.Date.AddDays(-1);
        var gunSon = baslangic.Date.AddDays(1);

        var vetRandevular = await _context.Randevular
            .AsNoTracking()
            .Where(r => r.VeterinerId == veteriner.Id
                && r.Durum != RandevuDurumu.Reddedildi
                && r.BaslangicZamani >= gunBas
                && r.BaslangicZamani < gunSon)
            .ToListAsync();

        var vetCakisma = vetRandevular.FirstOrDefault(r =>
            baslangic < r.BaslangicZamani.AddMinutes(r.SureDakika)
            && bitis > r.BaslangicZamani);

        if (vetCakisma is not null)
        {
            return IslemSonucu<RandevuDto>.Hata(
                $"Seçilen saat ({baslangic:HH:mm}-{bitis:HH:mm}) uygun değil: {veteriner.AdSoyad} adlı hekimin {vetCakisma.BaslangicZamani:HH:mm}-{vetCakisma.BaslangicZamani.AddMinutes(vetCakisma.SureDakika):HH:mm} saatleri arasında başka bir randevusu var.",
                409);
        }

        var hayvanRandevular = await _context.Randevular
            .AsNoTracking()
            .Where(r => r.EvcilHayvanId == hayvan.Id
                && r.Durum != RandevuDurumu.Reddedildi
                && r.BaslangicZamani >= gunBas
                && r.BaslangicZamani < gunSon)
            .ToListAsync();

        var hayvanCakisma = hayvanRandevular.FirstOrDefault(r =>
            baslangic < r.BaslangicZamani.AddMinutes(r.SureDakika)
            && bitis > r.BaslangicZamani);

        if (hayvanCakisma is not null)
        {
            return IslemSonucu<RandevuDto>.Hata(
                $"{hayvan.Ad} için {hayvanCakisma.BaslangicZamani:HH:mm}-{hayvanCakisma.BaslangicZamani.AddMinutes(hayvanCakisma.SureDakika):HH:mm} saatleri arasında zaten aktif bir randevu bulunmaktadır.",
                409);
        }

        var randevu = new Randevu
        {
            EvcilHayvanId = hayvan.Id,
            VeterinerId = veteriner.Id,
            HizmetId = hizmet.Id,
            BaslangicZamani = baslangic,
            SureDakika = hizmet.SureDakika,
            Ucret = hizmet.Ucret,
            Durum = RandevuDurumu.Bekliyor
        };

        _context.Randevular.Add(randevu);
        await _context.SaveChangesAsync();

        randevu.EvcilHayvan = hayvan;
        randevu.Veteriner = veteriner;
        randevu.Hizmet = hizmet;

        return IslemSonucu<RandevuDto>.Tamam(DtoDonustur(randevu), "Randevunuz 'Bekliyor' durumunda oluşturuldu.", 201);
    }

    public async Task<IslemSonucu<RandevuDto>> DurumGuncelleAsync(
        int randevuId,
        RandevuDurumu yeniDurum,
        bool isAdmin,
        int? veterinerId)
    {
        var randevu = await _context.Randevular
            .Include(r => r.EvcilHayvan).ThenInclude(e => e!.Sahip)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .FirstOrDefaultAsync(r => r.Id == randevuId);

        if (randevu is null)
            return IslemSonucu<RandevuDto>.Hata("Randevu bulunamadı.", 404);

        if (!isAdmin && randevu.VeterinerId != veterinerId)
            return IslemSonucu<RandevuDto>.Hata("Bu randevuyu güncelleme yetkiniz yok.", 403);

        if (randevu.Durum == RandevuDurumu.Tamamlandi)
            return IslemSonucu<RandevuDto>.Hata("Tamamlanmış randevunun durumu değiştirilemez.", 400);

        if (randevu.Durum == RandevuDurumu.Reddedildi && yeniDurum != RandevuDurumu.Reddedildi)
            return IslemSonucu<RandevuDto>.Hata("Reddedilmiş randevu tekrar aktif edilemez.", 400);

        randevu.Durum = yeniDurum;
        await _context.SaveChangesAsync();

        return IslemSonucu<RandevuDto>.Tamam(DtoDonustur(randevu), $"Randevu durumu '{Yardimcilar.DurumAdi(yeniDurum)}' olarak güncellendi.");
    }

    public async Task<IslemSonucu<RandevuDto>> MuayeneNotuEkleAsync(
        int randevuId,
        string muayeneNotu,
        bool isAdmin,
        int? veterinerId)
    {
        if (string.IsNullOrWhiteSpace(muayeneNotu))
            return IslemSonucu<RandevuDto>.Hata("Muayene notu boş bırakılamaz.", 400);

        var randevu = await _context.Randevular
            .Include(r => r.EvcilHayvan).ThenInclude(e => e!.Sahip)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .FirstOrDefaultAsync(r => r.Id == randevuId);

        if (randevu is null)
            return IslemSonucu<RandevuDto>.Hata("Randevu bulunamadı.", 404);

        if (!isAdmin && randevu.VeterinerId != veterinerId)
            return IslemSonucu<RandevuDto>.Hata("Bu randevuya muayene notu girme yetkiniz yok.", 403);

        if (randevu.Durum == RandevuDurumu.Reddedildi)
            return IslemSonucu<RandevuDto>.Hata("Reddedilmiş randevuya muayene notu girilemez.", 400);

        randevu.MuayeneNotu = muayeneNotu.Trim();
        randevu.Durum = RandevuDurumu.Tamamlandi;
        await _context.SaveChangesAsync();

        return IslemSonucu<RandevuDto>.Tamam(DtoDonustur(randevu), "Muayene notu kaydedildi ve randevu tamamlandı.");
    }

    public async Task<List<RandevuDto>> RandevulariGetirAsync(string userId, bool isAdmin, int? veterinerId)
    {
        IQueryable<Randevu> sorgu = _context.Randevular
            .AsNoTracking()
            .Include(r => r.EvcilHayvan).ThenInclude(e => e!.Sahip)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet);

        if (isAdmin)
        {
            // Tum randevular
        }
        else if (veterinerId.HasValue)
        {
            sorgu = sorgu.Where(r => r.VeterinerId == veterinerId.Value);
        }
        else
        {
            sorgu = sorgu.Where(r => r.EvcilHayvan!.SahipId == userId);
        }

        var liste = await sorgu
            .OrderByDescending(r => r.BaslangicZamani)
            .ToListAsync();

        return liste.Select(DtoDonustur).ToList();
    }

    public async Task<IslemSonucu<RandevuDto>> RandevuDetayGetirAsync(int randevuId, string userId, bool isAdmin, int? veterinerId)
    {
        var randevu = await _context.Randevular
            .AsNoTracking()
            .Include(r => r.EvcilHayvan).ThenInclude(e => e!.Sahip)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .FirstOrDefaultAsync(r => r.Id == randevuId);

        if (randevu is null)
            return IslemSonucu<RandevuDto>.Hata("Randevu bulunamadı.", 404);

        var yetkili = isAdmin
            || randevu.EvcilHayvan?.SahipId == userId
            || (veterinerId.HasValue && randevu.VeterinerId == veterinerId.Value);

        if (!yetkili)
            return IslemSonucu<RandevuDto>.Hata("Bu randevuyu görüntüleme yetkiniz yok.", 403);

        return IslemSonucu<RandevuDto>.Tamam(DtoDonustur(randevu));
    }

    private static RandevuDto DtoDonustur(Randevu r) => new()
    {
        Id = r.Id,
        EvcilHayvanId = r.EvcilHayvanId,
        HayvanAdi = r.EvcilHayvan?.Ad ?? "-",
        SahipAdSoyad = r.EvcilHayvan?.Sahip?.AdSoyad ?? "-",
        VeterinerId = r.VeterinerId,
        VeterinerAdSoyad = r.Veteriner?.AdSoyad ?? "-",
        HizmetId = r.HizmetId,
        HizmetAdi = r.Hizmet?.Ad ?? "-",
        BaslangicZamani = r.BaslangicZamani,
        BitisZamani = r.BaslangicZamani.AddMinutes(r.SureDakika),
        SureDakika = r.SureDakika,
        Ucret = r.Ucret,
        Durum = r.Durum,
        DurumAdi = Yardimcilar.DurumAdi(r.Durum),
        MuayeneNotu = r.MuayeneNotu
    };
}