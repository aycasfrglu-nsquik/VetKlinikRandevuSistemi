using System.ComponentModel.DataAnnotations;
using VetKlinik.Models.Dto;

namespace VetKlinik.Models.ViewModels;

public class KlinikDuzenleViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(120)]
    [Display(Name = "Klinik Adı")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Adres zorunludur.")]
    [StringLength(250)]
    [Display(Name = "Adres")]
    public string Adres { get; set; } = string.Empty;

    [Required(ErrorMessage = "Telefon zorunludur.")]
    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [StringLength(25)]
    [Display(Name = "Telefon")]
    public string Telefon { get; set; } = string.Empty;

    [Required(ErrorMessage = "Açılış saati zorunludur.")]
    [Display(Name = "Açılış Saati")]
    public TimeSpan AcilisSaati { get; set; }

    [Required(ErrorMessage = "Kapanış saati zorunludur.")]
    [Display(Name = "Kapanış Saati")]
    public TimeSpan KapanisSaati { get; set; }
}

public class HizmetFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Hizmet Adı")]
    public string Ad { get; set; } = string.Empty;

    [StringLength(400)]
    [Display(Name = "Açıklama")]
    public string? Aciklama { get; set; }

    [Range(5, 480, ErrorMessage = "Süre 5 ile 480 dakika arasında olmalıdır.")]
    [Display(Name = "Süre (Dakika)")]
    public int SureDakika { get; set; } = 30;

    [Range(0, 100000, ErrorMessage = "Ücret 0 veya daha büyük olmalıdır.")]
    [Display(Name = "Ücret (TL)")]
    public decimal Ucret { get; set; } = 500;
}

public class VeterinerFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100)]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
    [StringLength(150)]
    [Display(Name = "Uzmanlık Alanı")]
    public string UzmanlikAlani { get; set; } = string.Empty;

    [Display(Name = "Verebildiği Hizmetler")]
    public List<int> SeciliHizmetIdleri { get; set; } = new();

    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [Display(Name = "Giriş E-postası (İsteğe bağlı)")]
    public string? Email { get; set; }

    [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az 3 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Giriş Şifresi (E-posta girildiyse)")]
    public string? Sifre { get; set; }

    public string? MevcutEmail { get; set; }
}

public class MusaitlikEkleViewModel
{
    public int VeterinerId { get; set; }

    [Required]
    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; } = DayOfWeek.Monday;

    [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
    [Display(Name = "Başlangıç Saati")]
    public TimeSpan BaslangicSaati { get; set; } = new(9, 0, 0);

    [Required(ErrorMessage = "Bitiş saati zorunludur.")]
    [Display(Name = "Bitiş Saati")]
    public TimeSpan BitisSaati { get; set; } = new(17, 0, 0);
}

public class AdminPanelViewModel
{
    public string KlinikAdi { get; set; } = "-";
    public int ToplamHizmet { get; set; }
    public int ToplamVeteriner { get; set; }
    public int ToplamHayvan { get; set; }
    public int ToplamRandevu { get; set; }
    public int BekleyenRandevu { get; set; }
    public int OnaylananRandevu { get; set; }
    public int TamamlananRandevu { get; set; }
    public decimal ToplamCiro { get; set; }
    public decimal BeklenenCiro { get; set; }
    public List<RandevuDto> BekleyenRandevular { get; set; } = new();
    public List<HizmetRaporDto> HizmetRaporu { get; set; } = new();
}

public class HomeIndexViewModel
{
    public Klinik? Klinik { get; set; }
    public List<Hizmet> Hizmetler { get; set; } = new();
    public List<VeterinerDto> Veterinerler { get; set; } = new();
}