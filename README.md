# VetKlinik - Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci Numarası / Adı Soyadı:** b241200021 - Ayça Nur Seferoğlu
- **Ders / Ders Grubu:** Web Programlama (2026-2027 Güz)
- **GitHub Bağlantısı:** https://github.com/aycasfrglu-nsquik/VetKlinikRandevuSistemi

---

## Proje Tanıtımı

**VetKlinik**, Sakarya Pati Veteriner Kliniği için geliştirilmiş rol tabanlı bir ASP.NET Core MVC web uygulaması, REST API ve Streamable HTTP tabanlı MCP (Model Context Protocol) sunucusu projesidir.

Sistem üç farklı kullanıcı rolü (`Admin`, `Veteriner`, `Uye`) ile çalışır; evcil hayvan kayıtları, fotoğraf yükleme, aşı takvimi takibi, veteriner müsaitlik ve hizmet süresine göre çakışma kontrollü randevu oluşturma ile hizmet/ciro raporlama süreçlerini tek çatı altında toplar.

### Öne Çıkan Özellikler

- **Kimlik Doğrulama ve Rol Tabanlı Yetkilendirme (ASP.NET Core Identity):** `Admin`, `Veteriner` ve `Uye` rolleri.
- **Randevu ve Çakışma Kontrolü:** Hizmet süresi ve veteriner çalışma saatlerine göre uygun saat hesaplama ve çakışan randevuları engelleme.
- **Evcil Hayvan ve Aşı Takibi:** Fotoğraf yükleme destekli evcil hayvan kartları ve aşı geçmişi/sonraki doz takibi.
- **Yönetim Paneli ve Raporlama:** Klinik ayarları, hizmet/veteriner yönetimi ve hizmet bazlı ciro özet raporu.
- **Özel Arayüz Teması:** Açık pembe ve pastel tonlarda, SVG çiçek desenli responsive Bootstrap 5 tasarımı.
- **REST API:** DTO ve LINQ tabanlı, HTTP durum kodlarıyla doğrulanmış JSON uç noktaları.
- **MCP Sunucusu:** `AspNetUserTokens` üzerinde SHA-256 özetli kişisel Bearer anahtarlarıyla korunan 4 araçlı Streamable HTTP sunucusu.

### Kullanılan Teknolojiler

- ASP.NET Core MVC (.NET 10 LTS)
- Entity Framework Core & SQLite
- ASP.NET Core Identity
- REST API (JSON / DTO / LINQ)
- Model Context Protocol (`ModelContextProtocol.AspNetCore`)
- Bootstrap 5, Özel CSS & SVG Desenleri (`Quicksand` & `Nunito`)

---

## Kurulum ve Çalıştırma

```bash
cd VetKlinik
dotnet run
```

Uygulama açılışta veritabanı migration'larını ve başlangıç verilerini (`DbSeeder.cs`) otomatik olarak oluşturur. Varsayılan adres: `http://localhost:5110`

### Hazır Test Hesapları

| Rol | E-posta | Şifre |
| --- | --- | --- |
| Admin | `b241200021@sakarya.edu.tr` | `sau` |
| Veteriner | `dr.ahmet@vetklinik.com` | `sau` |
| Veteriner | `dr.elif@vetklinik.com` | `sau` |
| Üye | `uye@vetklinik.com` | `sau` |

> **Not:** `sau` şifresi yalnızca değerlendirme ve hazır test hesapları içindir. **Kayıt Ol** sayfasından yeni üye olan kullanıcılar istediği şifreyi belirleyebilir.

### Örnek Evcil Hayvanlar

- **Daisy** — Köpek · Golden · 20 kg (1 kayıt: İç Parazit)
- **Hera** — Kedi · Tekir · 2 kg (2 kayıt: Karma Aşı, Kuduz Aşısı; örnek randevular)
- **Shiny** — Kuş · Muhabbet Kuşu · 0.1 kg (1 kayıt: Parazit Koruması)

---

## Veritabanı Modeli ve ER Diyagramı

Veritabanı SQLite üzerinde Entity Framework Core (Code First) ile oluşturulmuştur. Başlıca ilişkiler:

- Bir **Klinik**, birden fazla **Hizmet** ve **Veteriner** barındırır (`1:N`).
- **Veteriner** ve **Hizmet** tabloları arasında **VeterinerHizmet** ara tablosu ile çoka-çok ilişki (`N:M`) kurulmuştur.
- Her **Veteriner** için haftalık çalışma gün ve saatleri **VeterinerMusaitlik** tablosunda tutulur (`1:N`).
- Bir kullanıcı (`ApplicationUser`), birden fazla **EvcilHayvan** kaydının sahibi olabilir (`1:N`) ve bir **Veteriner** profiliyle eşleşebilir (`1:0..1`).
- Her **EvcilHayvan**, birden fazla **AsiKaydi** ve **Randevu** kaydına sahiptir (`1:N`).
- Her **Randevu**, ilgili **EvcilHayvan**, **Veteriner** ve **Hizmet** kayıtlarına bağlanır; randevu anındaki süre ve ücret bilgisi geçmiş veri tutarlılığı için randevu satırında saklanır.
- Kişisel MCP erişim anahtarlarının SHA-256 özetleri ASP.NET Core Identity'nin `AspNetUserTokens` tablosunda tutulur.

```mermaid
erDiagram
    Klinik ||--o{ Hizmet : sunar
    Klinik ||--o{ Veteriner : calistirir
    ApplicationUser ||--o| Veteriner : eslesir
    ApplicationUser ||--o{ EvcilHayvan : sahiptir
    ApplicationUser ||--o{ AspNetUserTokens : token_tutar
    Veteriner ||--o{ VeterinerHizmet : verebilir
    Hizmet ||--o{ VeterinerHizmet : kapsaminda
    Veteriner ||--o{ VeterinerMusaitlik : musaitlik
    EvcilHayvan ||--o{ AsiKaydi : asi_gecmisi
    EvcilHayvan ||--o{ Randevu : randevu_alir
    Veteriner ||--o{ Randevu : bakar
    Hizmet ||--o{ Randevu : secilen_hizmet

    Klinik {
        int Id PK
        string Ad
        string Adres
        string Telefon
        timespan AcilisSaati
        timespan KapanisSaati
    }

    Hizmet {
        int Id PK
        int KlinikId FK
        string Ad
        string Aciklama
        int SureDakika
        decimal Ucret
    }

    ApplicationUser {
        string Id PK
        string UserName
        string Email
        string AdSoyad
    }

    Veteriner {
        int Id PK
        int KlinikId FK
        string ApplicationUserId FK
        string AdSoyad
        string UzmanlikAlani
    }

    VeterinerHizmet {
        int VeterinerId PK,FK
        int HizmetId PK,FK
    }

    VeterinerMusaitlik {
        int Id PK
        int VeterinerId FK
        int Gun
        timespan BaslangicSaati
        timespan BitisSaati
    }

    EvcilHayvan {
        int Id PK
        string SahipId FK
        string Ad
        string Tur
        string Irk
        datetime DogumTarihi
        double Kilo
    }

    AsiKaydi {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        datetime YapildigiTarih
        datetime SonrakiDozTarihi
        string Notlar
    }

    Randevu {
        int Id PK
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
        datetime BaslangicZamani
        int SureDakika
        decimal Ucret
        int Durum
        string MuayeneNotu
    }

    AspNetUserTokens {
        string UserId PK,FK
        string LoginProvider PK
        string Name PK
        string Value
    }
```

---

## REST API Uç Noktaları ve Örnek İstek/Cevap

| Metot | Uç Nokta | Yetki | Açıklama |
| --- | --- | --- | --- |
| `GET` | `/api/veterinerler` | Herkese açık | Veteriner listesi, verdikleri hizmetler ve çalışma saatleri |
| `GET` | `/api/randevular/uygun-saatler?hizmetId=1&tarih=2026-12-21` | Herkese açık | Seçilen hizmet ve tarih için uygun saat listesi |
| `GET` | `/api/randevular` | Giriş gerekli | Kullanıcının rolüne göre randevu listesi |
| `GET` | `/api/hayvanlar/1/asilar` | Giriş gerekli | İlgili evcil hayvanın aşı kayıtları |
| `GET` | `/api/raporlar/hizmet-ozeti` | Admin | Hizmet ve ciro özet raporu (yetkisiz erişimde `403`) |

### Örnek İstek 1 — Veteriner Listesi

```http
GET http://localhost:5110/api/veterinerler
```

**Yanıt (`HTTP/1.1 200 OK`):**

```json
[
  {
    "id": 1,
    "adSoyad": "Dr. Ahmet Demir",
    "uzmanlikAlani": "Küçük Hayvan ve Cerrahi",
    "hizmetler": ["Aşı Uygulaması", "Diş Temizliği", "Genel Muayene", "Kısırlaştırma"],
    "musaitlikler": [
      { "gun": "Pazartesi", "baslangic": "09:00", "bitis": "17:00" },
      { "gun": "Salı", "baslangic": "09:00", "bitis": "17:00" },
      { "gun": "Çarşamba", "baslangic": "09:00", "bitis": "17:00" },
      { "gun": "Perşembe", "baslangic": "09:00", "bitis": "17:00" },
      { "gun": "Cuma", "baslangic": "09:00", "bitis": "17:00" }
    ]
  },
  {
    "id": 2,
    "adSoyad": "Dr. Elif Kaya",
    "uzmanlikAlani": "Dermatoloji ve Egzotik Hayvan",
    "hizmetler": ["Aşı Uygulaması", "Genel Muayene", "Tıraş ve Bakım"],
    "musaitlikler": [
      { "gun": "Pazartesi", "baslangic": "10:00", "bitis": "18:00" },
      { "gun": "Salı", "baslangic": "10:00", "bitis": "18:00" },
      { "gun": "Çarşamba", "baslangic": "10:00", "bitis": "18:00" },
      { "gun": "Perşembe", "baslangic": "10:00", "bitis": "18:00" },
      { "gun": "Cuma", "baslangic": "10:00", "bitis": "18:00" },
      { "gun": "Cumartesi", "baslangic": "10:00", "bitis": "16:00" }
    ]
  }
]
```

### Örnek İstek 2 — Uygun Saatler

```http
GET http://localhost:5110/api/randevular/uygun-saatler?hizmetId=1&tarih=2026-12-21
```

**Yanıt (`HTTP/1.1 200 OK`):**

```json
[
  {
    "veterinerId": 1,
    "veterinerAdSoyad": "Dr. Ahmet Demir",
    "uzmanlikAlani": "Küçük Hayvan ve Cerrahi",
    "hizmetId": 1,
    "hizmetAdi": "Genel Muayene",
    "sureDakika": 30,
    "ucret": 500,
    "uygunSaatler": ["09:00","09:30","10:00","10:30","11:00","11:30","12:00","12:30","13:00","13:30","14:00","14:30","15:00","15:30","16:00","16:30"]
  },
  {
    "veterinerId": 2,
    "veterinerAdSoyad": "Dr. Elif Kaya",
    "uzmanlikAlani": "Dermatoloji ve Egzotik Hayvan",
    "hizmetId": 1,
    "hizmetAdi": "Genel Muayene",
    "sureDakika": 30,
    "ucret": 500,
    "uygunSaatler": ["10:00","10:30","11:00","11:30","12:00","12:30","13:00","13:30","14:00","14:30","15:00","15:30","16:00","16:30","17:00","17:30"]
  }
]
```

**Hatalı tarih formatı örneği (`HTTP/1.1 400 Bad Request`):**

```json
{
  "mesaj": "Tarih YYYY-AA-GG formatında olmalıdır."
}
```

---

## MCP Sunucusu ve Araçları

- **Uç nokta:** `POST http://localhost:5110/mcp` (Streamable HTTP)
- **Kimlik doğrulama:** `Authorization: Bearer <kisisel_mcp_anahtari>` (uygulama içindeki **MCP Anahtarı** sayfasından üretilir; anahtarsız istekler `401 Unauthorized` döner)

| Araç Adı | Parametreler | Açıklama |
| --- | --- | --- |
| `hayvanlarim` | *(Parametresiz)* | Giriş yapan üyenin evcil hayvanlarını ve ID'lerini listeler. |
| `uygun_saatler` | `hizmetId`, `tarih` (ör. `1`, `"2026-12-21"`) | Seçilen hizmet ve tarih için veterinerlerin uygun saatlerini getirir. |
| `asi_takvimi` | `hayvanAdi` (ör. `"Hera"`) | Belirtilen evcil hayvanın aşı kayıtlarını ve sonraki doz tarihlerini döner. |
| `randevu_olustur` | `evcilHayvanId`, `hizmetId`, `veterinerId`, `tarihSaat` (ör. `"2026-12-21 15:00"`) | Çakışma kontrolü yaparak `"Bekliyor"` durumunda yeni randevu oluşturur. |

### MCP Inspector ile Test

```bash
npx @modelcontextprotocol/inspector
```

Transport olarak **Streamable HTTP**, URL olarak `http://localhost:5110/mcp` ve özel başlık olarak `Authorization: Bearer vk_...` değerini ekleyerek 4 aracı test edebilirsiniz.

---

## Ekran Görüntüleri

### Ana Sayfa
![Ana Sayfa](docs/ana-sayfa.png)

### Evcil Hayvanlar
![Evcil Hayvanlar](docs/evcil-hayvanlar.png)

### Admin Paneli
![Admin Paneli](docs/admin-paneli.png)

### MCP Inspector Araç Çağrısı
![MCP Inspector](docs/mcp-inspector.png)