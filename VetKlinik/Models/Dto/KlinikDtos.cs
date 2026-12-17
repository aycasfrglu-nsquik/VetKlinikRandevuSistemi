using VetKlinik.Models;

namespace VetKlinik.Models.Dto;

public class IslemSonucu<T>
{
    public bool Basarili { get; set; }
    public string Mesaj { get; set; } = string.Empty;
    public int DurumKodu { get; set; } = 200;
    public T? Veri { get; set; }

    public static IslemSonucu<T> Tamam(T veri, string mesaj = "", int durumKodu = 200)
        => new() { Basarili = true, Veri = veri, Mesaj = mesaj, DurumKodu = durumKodu };

    public static IslemSonucu<T> Hata(string mesaj, int durumKodu = 400)
        => new() { Basarili = false, Mesaj = mesaj, DurumKodu = durumKodu };
}

public class MusaitlikDto
{
    public string Gun { get; set; } = string.Empty;
    public string Baslangic { get; set; } = string.Empty;
    public string Bitis { get; set; } = string.Empty;
}

public class VeterinerDto
{
    public int Id { get; set; }
    public string AdSoyad { get; set; } = string.Empty;
    public string UzmanlikAlani { get; set; } = string.Empty;
    public List<string> Hizmetler { get; set; } = new();
    public List<MusaitlikDto> Musaitlikler { get; set; } = new();
}

public class UygunHekimSlotlariDto
{
    public int VeterinerId { get; set; }
    public string VeterinerAdSoyad { get; set; } = string.Empty;
    public string UzmanlikAlani { get; set; } = string.Empty;
    public int HizmetId { get; set; }
    public string HizmetAdi { get; set; } = string.Empty;
    public int SureDakika { get; set; }
    public decimal Ucret { get; set; }
    public List<string> UygunSaatler { get; set; } = new();
}

public class AsiKaydiDto
{
    public int Id { get; set; }
    public string AsiAdi { get; set; } = string.Empty;
    public DateTime YapildigiTarih { get; set; }
    public DateTime? SonrakiDozTarihi { get; set; }
    public string? Notlar { get; set; }
}

public class HayvanAsiTakvimiDto
{
    public int EvcilHayvanId { get; set; }
    public string HayvanAdi { get; set; } = string.Empty;
    public string Tur { get; set; } = string.Empty;
    public string Irk { get; set; } = string.Empty;
    public List<AsiKaydiDto> GecmisAsilar { get; set; } = new();
    public List<AsiKaydiDto> YaklasanAsilar { get; set; } = new();
}

public class RandevuOlusturIstegi
{
    public int EvcilHayvanId { get; set; }
    public int VeterinerId { get; set; }
    public int HizmetId { get; set; }
    public DateTime BaslangicZamani { get; set; }
}

public class RandevuDto
{
    public int Id { get; set; }
    public int EvcilHayvanId { get; set; }
    public string HayvanAdi { get; set; } = string.Empty;
    public string SahipAdSoyad { get; set; } = string.Empty;
    public int VeterinerId { get; set; }
    public string VeterinerAdSoyad { get; set; } = string.Empty;
    public int HizmetId { get; set; }
    public string HizmetAdi { get; set; } = string.Empty;
    public DateTime BaslangicZamani { get; set; }
    public DateTime BitisZamani { get; set; }
    public int SureDakika { get; set; }
    public decimal Ucret { get; set; }
    public RandevuDurumu Durum { get; set; }
    public string DurumAdi { get; set; } = string.Empty;
    public string? MuayeneNotu { get; set; }
}

public class HizmetRaporDto
{
    public int HizmetId { get; set; }
    public string HizmetAdi { get; set; } = string.Empty;
    public int ToplamRandevu { get; set; }
    public int BekleyenSayisi { get; set; }
    public int OnaylananSayisi { get; set; }
    public int TamamlananSayisi { get; set; }
    public int ReddedilenSayisi { get; set; }
    public decimal TamamlananCiro { get; set; }
    public decimal BeklenenCiro { get; set; }
}