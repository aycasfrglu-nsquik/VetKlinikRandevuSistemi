using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        var context = services.GetRequiredService<ApplicationDbContext>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        await context.Database.MigrateAsync();

        string[] roller = ["Admin", "Veteriner", "Uye"];
        foreach (var rol in roller)
        {
            if (!await roleManager.RoleExistsAsync(rol))
            {
                await roleManager.CreateAsync(new IdentityRole(rol));
            }
        }

        // 
        const string adminEmail = "b241200021@sakarya.edu.tr";
        await KullaniciOlusturAsync(userManager, adminEmail, "Sistem Yöneticisi", "sau", "Admin");

        var ahmetUser = await KullaniciOlusturAsync(userManager, "dr.ahmet@vetklinik.com", "Dr. Ahmet Demir", "sau", "Veteriner");
        var elifUser = await KullaniciOlusturAsync(userManager, "dr.elif@vetklinik.com", "Dr. Elif Kaya", "sau", "Veteriner");
        var uyeUser = await KullaniciOlusturAsync(userManager, "uye@vetklinik.com", "Deniz Yılmaz", "sau", "Uye");

        if (await context.Klinikler.AnyAsync())
            return;

        var klinik = new Klinik
        {
            Ad = "Sakarya Pati Veteriner Kliniği",
            Adres = "Serdivan, Sakarya",
            Telefon = "0264 555 01 02",
            AcilisSaati = new TimeSpan(9, 0, 0),
            KapanisSaati = new TimeSpan(18, 0, 0)
        };
        context.Klinikler.Add(klinik);
        await context.SaveChangesAsync();

        var muayene = new Hizmet { KlinikId = klinik.Id, Ad = "Genel Muayene", Aciklama = "Detaylı fiziksel kontrol", SureDakika = 30, Ucret = 500m };
        var asi = new Hizmet { KlinikId = klinik.Id, Ad = "Aşı Uygulaması", Aciklama = "Karma, kuduz ve rutin aşılar", SureDakika = 15, Ucret = 400m };
        var dis = new Hizmet { KlinikId = klinik.Id, Ad = "Diş Temizliği", Aciklama = "Ultrasonik diş taşı temizliği", SureDakika = 45, Ucret = 1200m };
        var kisirlastirma = new Hizmet { KlinikId = klinik.Id, Ad = "Kısırlaştırma", Aciklama = "Operasyon ve takip", SureDakika = 90, Ucret = 3500m };
        var bakim = new Hizmet { KlinikId = klinik.Id, Ad = "Tıraş ve Bakım", Aciklama = "Tüy, tırnak ve kulak bakımı", SureDakika = 60, Ucret = 800m };

        context.Hizmetler.AddRange(muayene, asi, dis, kisirlastirma, bakim);
        await context.SaveChangesAsync();

        var drAhmet = new Veteriner { KlinikId = klinik.Id, ApplicationUserId = ahmetUser.Id, AdSoyad = "Dr. Ahmet Demir", UzmanlikAlani = "Küçük Hayvan ve Cerrahi" };
        var drElif = new Veteriner { KlinikId = klinik.Id, ApplicationUserId = elifUser.Id, AdSoyad = "Dr. Elif Kaya", UzmanlikAlani = "Dermatoloji ve Egzotik Hayvan" };
        context.Veterinerler.AddRange(drAhmet, drElif);
        await context.SaveChangesAsync();

        context.VeterinerHizmetler.AddRange(
            new VeterinerHizmet { VeterinerId = drAhmet.Id, HizmetId = muayene.Id },
            new VeterinerHizmet { VeterinerId = drAhmet.Id, HizmetId = asi.Id },
            new VeterinerHizmet { VeterinerId = drAhmet.Id, HizmetId = dis.Id },
            new VeterinerHizmet { VeterinerId = drAhmet.Id, HizmetId = kisirlastirma.Id },
            new VeterinerHizmet { VeterinerId = drElif.Id, HizmetId = muayene.Id },
            new VeterinerHizmet { VeterinerId = drElif.Id, HizmetId = asi.Id },
            new VeterinerHizmet { VeterinerId = drElif.Id, HizmetId = bakim.Id }
        );

        DayOfWeek[] haftaIci = [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday];
        foreach (var gun in haftaIci)
        {
            context.VeterinerMusaitlikler.Add(new VeterinerMusaitlik
            {
                VeterinerId = drAhmet.Id,
                Gun = gun,
                BaslangicSaati = new TimeSpan(9, 0, 0),
                BitisSaati = new TimeSpan(17, 0, 0)
            });
            context.VeterinerMusaitlikler.Add(new VeterinerMusaitlik
            {
                VeterinerId = drElif.Id,
                Gun = gun,
                BaslangicSaati = new TimeSpan(10, 0, 0),
                BitisSaati = new TimeSpan(18, 0, 0)
            });
        }
        context.VeterinerMusaitlikler.Add(new VeterinerMusaitlik
        {
            VeterinerId = drElif.Id,
            Gun = DayOfWeek.Saturday,
            BaslangicSaati = new TimeSpan(10, 0, 0),
            BitisSaati = new TimeSpan(16, 0, 0)
        });

        var pamuk = new EvcilHayvan
        {
            SahipId = uyeUser.Id,
            Ad = "Pamuk",
            Tur = "Kedi",
            Irk = "British Shorthair",
            DogumTarihi = new DateTime(2024, 3, 10),
            Kilo = 4.2
        };
        var tarcin = new EvcilHayvan
        {
            SahipId = uyeUser.Id,
            Ad = "Tarçın",
            Tur = "Köpek",
            Irk = "Golden Retriever",
            DogumTarihi = new DateTime(2022, 7, 15),
            Kilo = 28.5
        };
        context.EvcilHayvanlar.AddRange(pamuk, tarcin);
        await context.SaveChangesAsync();

        var bugun = DateTime.Today;
        context.AsiKayitlari.AddRange(
            new AsiKaydi { EvcilHayvanId = pamuk.Id, AsiAdi = "Karma Aşı", YapildigiTarih = bugun.AddDays(-300), SonrakiDozTarihi = bugun.AddDays(20), Notlar = "Yıllık tekrar" },
            new AsiKaydi { EvcilHayvanId = pamuk.Id, AsiAdi = "Kuduz Aşısı", YapildigiTarih = bugun.AddDays(-180), SonrakiDozTarihi = bugun.AddDays(185) },
            new AsiKaydi { EvcilHayvanId = tarcin.Id, AsiAdi = "İç Parazit", YapildigiTarih = bugun.AddDays(-60), SonrakiDozTarihi = bugun.AddDays(30) }
        );

        var sonrakiHaftaIci = bugun.AddDays(1);
        while (sonrakiHaftaIci.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
        {
            sonrakiHaftaIci = sonrakiHaftaIci.AddDays(1);
        }

        context.Randevular.AddRange(
            new Randevu
            {
                EvcilHayvanId = pamuk.Id,
                VeterinerId = drAhmet.Id,
                HizmetId = muayene.Id,
                BaslangicZamani = bugun.AddDays(-10).AddHours(11),
                SureDakika = muayene.SureDakika,
                Ucret = muayene.Ucret,
                Durum = RandevuDurumu.Tamamlandi,
                MuayeneNotu = "Genel durumu sağlıklı, kilo takibi önerildi."
            },
            new Randevu
            {
                EvcilHayvanId = pamuk.Id,
                VeterinerId = drAhmet.Id,
                HizmetId = muayene.Id,
                BaslangicZamani = sonrakiHaftaIci.AddHours(10),
                SureDakika = muayene.SureDakika,
                Ucret = muayene.Ucret,
                Durum = RandevuDurumu.Bekliyor
            }
        );

        await context.SaveChangesAsync();
    }

    private static async Task<ApplicationUser> KullaniciOlusturAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string adSoyad,
        string sifre,
        string rol)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is not null)
            return user;

        user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            AdSoyad = adSoyad,
            EmailConfirmed = true
        };

        var result = await userManager.CreateAsync(user, sifre);
        if (!result.Succeeded)
        {
            var hatalar = string.Join("; ", result.Errors.Select(e => e.Description));
            throw new InvalidOperationException($"Kullanıcı oluşturulamadı ({email}): {hatalar}");
        }

        await userManager.AddToRoleAsync(user, rol);
        return user;
    }
}