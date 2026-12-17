using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Models.Dto;

namespace VetKlinik.Services;

public class AsiService
{
    private readonly ApplicationDbContext _context;
    private static readonly CultureInfo TrKultur = new("tr-TR");

    public AsiService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IslemSonucu<HayvanAsiTakvimiDto>> HayvanAsilariGetirAsync(
        int evcilHayvanId,
        string userId,
        bool isAdmin,
        int? veterinerId)
    {
        var hayvan = await _context.EvcilHayvanlar
            .AsNoTracking()
            .Include(e => e.AsiKayitlari)
            .FirstOrDefaultAsync(e => e.Id == evcilHayvanId);

        if (hayvan is null)
            return IslemSonucu<HayvanAsiTakvimiDto>.Hata("Evcil hayvan bulunamadı.", 404);

        var vetErisimi = veterinerId.HasValue && await _context.Randevular
            .AnyAsync(r => r.EvcilHayvanId == evcilHayvanId && r.VeterinerId == veterinerId.Value);

        if (!isAdmin && hayvan.SahipId != userId && !vetErisimi)
            return IslemSonucu<HayvanAsiTakvimiDto>.Hata("Bu evcil hayvanın aşı kayıtlarını görüntüleme yetkiniz yok.", 403);

        return IslemSonucu<HayvanAsiTakvimiDto>.Tamam(TakvimOlustur(hayvan));
    }

    public async Task<List<HayvanAsiTakvimiDto>> HayvanAdinaGoreAsiTakvimiAsync(
        string hayvanAdi,
        string userId,
        bool isAdmin)
    {
        IQueryable<EvcilHayvan> sorgu = _context.EvcilHayvanlar
            .AsNoTracking()
            .Include(e => e.AsiKayitlari);

        if (!isAdmin)
            sorgu = sorgu.Where(e => e.SahipId == userId);

        var hayvanlar = await sorgu.ToListAsync();
        var aranan = hayvanAdi.Trim().ToLower(TrKultur);

        return hayvanlar
            .Where(e => e.Ad.ToLower(TrKultur).Contains(aranan))
            .Select(TakvimOlustur)
            .ToList();
    }

    public async Task<IslemSonucu<AsiKaydiDto>> AsiEkleAsync(
        int evcilHayvanId,
        string asiAdi,
        DateTime yapildigiTarih,
        DateTime? sonrakiDozTarihi,
        string? notlar,
        string userId,
        bool isAdmin,
        int? veterinerId)
    {
        var hayvan = await _context.EvcilHayvanlar.FirstOrDefaultAsync(e => e.Id == evcilHayvanId);
        if (hayvan is null)
            return IslemSonucu<AsiKaydiDto>.Hata("Evcil hayvan bulunamadı.", 404);

        var vetErisimi = veterinerId.HasValue && await _context.Randevular
            .AnyAsync(r => r.EvcilHayvanId == evcilHayvanId && r.VeterinerId == veterinerId.Value);

        if (!isAdmin && hayvan.SahipId != userId && !vetErisimi)
            return IslemSonucu<AsiKaydiDto>.Hata("Bu evcil hayvana aşı kaydı ekleme yetkiniz yok.", 403);

        if (sonrakiDozTarihi.HasValue && sonrakiDozTarihi.Value.Date < yapildigiTarih.Date)
            return IslemSonucu<AsiKaydiDto>.Hata("Sonraki doz tarihi, yapıldığı tarihten önce olamaz.", 400);

        var kayit = new AsiKaydi
        {
            EvcilHayvanId = evcilHayvanId,
            AsiAdi = asiAdi.Trim(),
            YapildigiTarih = yapildigiTarih.Date,
            SonrakiDozTarihi = sonrakiDozTarihi?.Date,
            Notlar = string.IsNullOrWhiteSpace(notlar) ? null : notlar.Trim()
        };

        _context.AsiKayitlari.Add(kayit);
        await _context.SaveChangesAsync();

        return IslemSonucu<AsiKaydiDto>.Tamam(new AsiKaydiDto
        {
            Id = kayit.Id,
            AsiAdi = kayit.AsiAdi,
            YapildigiTarih = kayit.YapildigiTarih,
            SonrakiDozTarihi = kayit.SonrakiDozTarihi,
            Notlar = kayit.Notlar
        }, "Aşı kaydı eklendi.", 201);
    }

    private static HayvanAsiTakvimiDto TakvimOlustur(EvcilHayvan hayvan)
    {
        var bugun = DateTime.Today;
        var dtoList = hayvan.AsiKayitlari
            .Select(a => new AsiKaydiDto
            {
                Id = a.Id,
                AsiAdi = a.AsiAdi,
                YapildigiTarih = a.YapildigiTarih,
                SonrakiDozTarihi = a.SonrakiDozTarihi,
                Notlar = a.Notlar
            })
            .ToList();

        return new HayvanAsiTakvimiDto
        {
            EvcilHayvanId = hayvan.Id,
            HayvanAdi = hayvan.Ad,
            Tur = hayvan.Tur,
            Irk = hayvan.Irk,
            GecmisAsilar = dtoList
                .OrderByDescending(a => a.YapildigiTarih)
                .ToList(),
            YaklasanAsilar = dtoList
                .Where(a => a.SonrakiDozTarihi.HasValue && a.SonrakiDozTarihi.Value.Date >= bugun)
                .OrderBy(a => a.SonrakiDozTarihi)
                .ToList()
        };
    }
}