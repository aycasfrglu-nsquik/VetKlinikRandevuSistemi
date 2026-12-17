using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VetKlinik.Data;
using VetKlinik.Models.Dto;
using VetKlinik.Services;

namespace VetKlinik.Mcp;

[McpServerToolType]
public class VetKlinikMcpTools
{
    private readonly RandevuService _randevuService;
    private readonly AsiService _asiService;
    private readonly ApplicationDbContext _context;
    private readonly IHttpContextAccessor _httpContextAccessor;

    private static readonly JsonSerializerOptions JsonAyar = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public VetKlinikMcpTools(
        RandevuService randevuService,
        AsiService asiService,
        ApplicationDbContext context,
        IHttpContextAccessor httpContextAccessor)
    {
        _randevuService = randevuService;
        _asiService = asiService;
        _context = context;
        _httpContextAccessor = httpContextAccessor;
    }

    [McpServerTool(Name = "hayvanlarim")]
    [Description("Giriş yapmış kullanıcının kendi evcil hayvanlarını (Admin ise tüm hayvanları) ID, ad, tür ve ırk bilgileriyle listeler.")]
    public async Task<string> Hayvanlarim()
    {
        var (userId, isAdmin) = KullaniciBilgisi();

        var sorgu = _context.EvcilHayvanlar.AsNoTracking();
        if (!isAdmin)
            sorgu = sorgu.Where(e => e.SahipId == userId);

        var hayvanlar = await sorgu
            .OrderBy(e => e.Ad)
            .Select(e => new { e.Id, e.Ad, e.Tur, e.Irk, e.Kilo })
            .ToListAsync();

        if (hayvanlar.Count == 0)
            return "Hesabınıza kayıtlı evcil hayvan bulunamadı.";

        return JsonSerializer.Serialize(hayvanlar, JsonAyar);
    }

    [McpServerTool(Name = "uygun_saatler")]
    [Description("Belirtilen hizmet ve tarih (YYYY-AA-GG) için uygun veteriner hekimleri ve boş randevu saatlerini listeler.")]
    public async Task<string> UygunSaatler(
        [Description("Hizmet ID numarası (ör: 1)")] int hizmetId,
        [Description("Tarih (YYYY-AA-GG formatında, ör: 2026-12-21)")] string tarih)
    {
        _ = KullaniciBilgisi();

        if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var secilenTarih))
            return "Hata: tarih parametresi YYYY-AA-GG formatında olmalıdır (ör: 2026-12-21).";

        var sonuc = await _randevuService.UygunSaatleriGetirAsync(hizmetId, secilenTarih);
        if (!sonuc.Basarili)
            return $"Hata: {sonuc.Mesaj}";

        if (sonuc.Veri is null || sonuc.Veri.Count == 0)
            return $"{tarih} tarihinde seçilen hizmet için uygun hekim veya boş saat bulunamadı.";

        return JsonSerializer.Serialize(sonuc.Veri, JsonAyar);
    }

    [McpServerTool(Name = "asi_takvimi")]
    [Description("Giriş yapmış kullanıcının belirttiği evcil hayvanın geçmiş ve yaklaşan aşılarını döndürür.")]
    public async Task<string> AsiTakvimi(
        [Description("Evcil hayvanın adı (ör: Pamuk)")] string hayvanAdi)
    {
        var (userId, isAdmin) = KullaniciBilgisi();

        if (string.IsNullOrWhiteSpace(hayvanAdi))
            return "Hata: hayvanAdi boş bırakılamaz.";

        var liste = await _asiService.HayvanAdinaGoreAsiTakvimiAsync(hayvanAdi, userId, isAdmin);
        if (liste.Count == 0)
            return $"Hesabınızda '{hayvanAdi}' adlı bir evcil hayvan bulunamadı.";

        return JsonSerializer.Serialize(liste, JsonAyar);
    }

    [McpServerTool(Name = "randevu_olustur")]
    [Description("Evcil hayvan için 'Bekliyor' durumunda yeni bir randevu oluşturur. Çakışma veya çalışma saati dışında kalma durumu varsa nedenini açıklar.")]
    public async Task<string> RandevuOlustur(
        [Description("Evcil hayvan ID numarası")] int evcilHayvanId,
        [Description("Hizmet ID numarası")] int hizmetId,
        [Description("Veteriner hekim ID numarası")] int veterinerId,
        [Description("Tarih ve saat (YYYY-AA-GG HH:mm formatında, ör: 2026-12-21 14:00)")] string tarihSaat)
    {
        var (userId, isAdmin) = KullaniciBilgisi();

        string[] formatlar = ["yyyy-MM-dd HH:mm", "yyyy-MM-ddTHH:mm", "yyyy-MM-dd HH:mm:ss", "yyyy-MM-ddTHH:mm:ss"];
        if (!DateTime.TryParseExact(tarihSaat.Trim(), formatlar, CultureInfo.InvariantCulture, DateTimeStyles.None, out var baslangic))
            return "Hata: tarihSaat 'YYYY-AA-GG HH:mm' formatında olmalıdır (ör: 2026-12-21 14:00).";

        var istek = new RandevuOlusturIstegi
        {
            EvcilHayvanId = evcilHayvanId,
            HizmetId = hizmetId,
            VeterinerId = veterinerId,
            BaslangicZamani = baslangic
        };

        var sonuc = await _randevuService.RandevuOlusturAsync(istek, userId, isAdmin);
        if (!sonuc.Basarili)
            return $"Randevu oluşturulamadı: {sonuc.Mesaj}";

        return JsonSerializer.Serialize(new
        {
            mesaj = sonuc.Mesaj,
            randevu = sonuc.Veri
        }, JsonAyar);
    }

    private (string UserId, bool IsAdmin) KullaniciBilgisi()
    {
        var user = _httpContextAccessor.HttpContext?.User;
        var userId = user?.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
            throw new UnauthorizedAccessException("MCP araçlarını kullanmak için geçerli bir erişim anahtarı gereklidir.");

        return (userId, user!.IsInRole("Admin"));
    }
}