using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;

namespace VetKlinik.Models.ViewModels;

public class EvcilHayvanFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Evcil hayvan adı zorunludur.")]
    [StringLength(80)]
    [Display(Name = "Ad")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür zorunludur.")]
    [StringLength(50)]
    [Display(Name = "Tür")]
    public string Tur { get; set; } = string.Empty;

    [Required(ErrorMessage = "Irk zorunludur.")]
    [StringLength(80)]
    [Display(Name = "Irk")]
    public string Irk { get; set; } = string.Empty;

    [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Doğum Tarihi")]
    public DateTime DogumTarihi { get; set; } = DateTime.Today.AddYears(-1);

    [Range(0.1, 200, ErrorMessage = "Kilo 0.1 ile 200 kg arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public double Kilo { get; set; }

    public string? MevcutFotografYolu { get; set; }

    [Display(Name = "Fotoğraf (İsteğe bağlı, maks. 2 MB)")]
    public IFormFile? FotografDosyasi { get; set; }
}

public class AsiKaydiFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    [Display(Name = "Evcil Hayvan")]
    public int EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(120)]
    [Display(Name = "Aşı Adı")]
    public string AsiAdi { get; set; } = string.Empty;

    [Required(ErrorMessage = "Yapıldığı tarih zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Yapıldığı Tarih")]
    public DateTime YapildigiTarih { get; set; } = DateTime.Today;

    [DataType(DataType.Date)]
    [Display(Name = "Sonraki Doz Tarihi")]
    public DateTime? SonrakiDozTarihi { get; set; }

    [StringLength(400)]
    [Display(Name = "Notlar")]
    public string? Notlar { get; set; }
}

public class RandevuOlusturViewModel
{
    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    [Display(Name = "Evcil Hayvan")]
    public int EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "Hizmet seçimi zorunludur.")]
    [Display(Name = "Hizmet")]
    public int HizmetId { get; set; }

    [Required(ErrorMessage = "Veteriner hekim seçimi zorunludur.")]
    [Display(Name = "Veteriner Hekim")]
    public int VeterinerId { get; set; }

    [Required(ErrorMessage = "Tarih zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Tarih")]
    public DateTime Tarih { get; set; } = DateTime.Today.AddDays(1);

    [Required(ErrorMessage = "Saat seçimi zorunludur.")]
    [RegularExpression(@"^\d{2}:\d{2}$", ErrorMessage = "Saat SS:DD formatında olmalıdır.")]
    [Display(Name = "Saat")]
    public string Saat { get; set; } = string.Empty;
}

public class RandevuDuzenleViewModel
{
    public int Id { get; set; }

    [Display(Name = "Evcil Hayvan")]
    public string HayvanAdi { get; set; } = string.Empty;

    [Required(ErrorMessage = "Hizmet seçimi zorunludur.")]
    [Display(Name = "Hizmet")]
    public int HizmetId { get; set; }

    [Required(ErrorMessage = "Veteriner hekim seçimi zorunludur.")]
    [Display(Name = "Veteriner Hekim")]
    public int VeterinerId { get; set; }

    [Required(ErrorMessage = "Tarih zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Tarih")]
    public DateTime Tarih { get; set; }

    [Required(ErrorMessage = "Saat zorunludur.")]
    [RegularExpression(@"^\d{2}:\d{2}$", ErrorMessage = "Saat SS:DD formatında olmalıdır.")]
    [Display(Name = "Saat")]
    public string Saat { get; set; } = string.Empty;
}