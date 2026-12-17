using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Models.Dto;

namespace VetKlinik.Services;

public class VeterinerRaporService
{
    private readonly ApplicationDbContext _context;
    private static readonly CultureInfo TrKultur = new("tr-TR");

    public VeterinerRaporService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<VeterinerDto>> VeterinerleriGetirAsync(string? uzmanlik = null, int? hizmetId = null)
    {
        IQueryable<Veteriner> sorgu = _context.Veterinerler
            .AsNoTracking()
            .Include(v => v.VeterinerHizmetleri).ThenInclude(vh => vh.Hizmet)
            .Include(v => v.Musaitlikler);

        if (hizmetId.HasValue)
            sorgu = sorgu.Where(v => v.VeterinerHizmetleri.Any(vh => vh.HizmetId == hizmetId.Value));

        var liste = await sorgu.OrderBy(v => v.AdSoyad).ToListAsync();

        if (!string.IsNullOrWhiteSpace(uzmanlik))
        {
            var aranan = uzmanlik.Trim().ToLower(TrKultur);
            liste = liste
                .Where(v => v.UzmanlikAlani.ToLower(TrKultur).Contains(aranan))
                .ToList();
        }

        return liste.Select(v => new VeterinerDto
        {
            Id = v.Id,
            AdSoyad = v.AdSoyad,
            UzmanlikAlani = v.UzmanlikAlani,
            Hizmetler = v.VeterinerHizmetleri
                .Where(vh => vh.Hizmet != null)
                .Select(vh => vh.Hizmet!.Ad)
                .OrderBy(ad => ad)
                .ToList(),
            Musaitlikler = v.Musaitlikler
                .OrderBy(m => m.Gun == DayOfWeek.Sunday ? 7 : (int)m.Gun)
                .ThenBy(m => m.BaslangicSaati)
                .Select(m => new MusaitlikDto
                {
                    Gun = Yardimcilar.GunAdi(m.Gun),
                    Baslangic = m.BaslangicSaati.ToString(@"hh\:mm"),
                    Bitis = m.BitisSaati.ToString(@"hh\:mm")
                })
                .ToList()
        }).ToList();
    }

    public async Task<List<HizmetRaporDto>> HizmetCiroRaporuGetirAsync(DateTime? baslangic = null, DateTime? bitis = null)
    {
        var hizmetler = await _context.Hizmetler
            .AsNoTracking()
            .Include(h => h.Randevular)
            .OrderBy(h => h.Ad)
            .ToListAsync();

        // SQLite decimal Sum/OrderBy ceviri kisiti nedeniyle gruplama bellekte yapilir
        var rapor = hizmetler.Select(h =>
        {
            IEnumerable<Randevu> randevular = h.Randevular;
            if (baslangic.HasValue)
                randevular = randevular.Where(r => r.BaslangicZamani >= baslangic.Value.Date);
            if (bitis.HasValue)
                randevular = randevular.Where(r => r.BaslangicZamani < bitis.Value.Date.AddDays(1));

            var liste = randevular.ToList();
            return new HizmetRaporDto
            {
                HizmetId = h.Id,
                HizmetAdi = h.Ad,
                ToplamRandevu = liste.Count,
                BekleyenSayisi = liste.Count(r => r.Durum == RandevuDurumu.Bekliyor),
                OnaylananSayisi = liste.Count(r => r.Durum == RandevuDurumu.Onaylandi),
                TamamlananSayisi = liste.Count(r => r.Durum == RandevuDurumu.Tamamlandi),
                ReddedilenSayisi = liste.Count(r => r.Durum == RandevuDurumu.Reddedildi),
                TamamlananCiro = liste.Where(r => r.Durum == RandevuDurumu.Tamamlandi).Sum(r => r.Ucret),
                BeklenenCiro = liste.Where(r => r.Durum == RandevuDurumu.Onaylandi).Sum(r => r.Ucret)
            };
        })
        .OrderByDescending(x => x.TamamlananCiro)
        .ThenByDescending(x => x.ToplamRandevu)
        .ToList();

        return rapor;
    }
}