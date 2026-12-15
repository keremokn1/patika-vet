# PATİKA / VET — Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| | |
|---|---|
| **Proje Başlığı** | PATİKA VET|
| **Öğrenci No** | B251210354|
| **Ad Soyad** | KEREM OKAN|
| **Ders Grubu** | 1/A|
| **GitHub Bağlantısı** | github.com/keremokn1/patika-vet|

## Proje Hakkında

PATİKA / VET, bir veteriner kliniği için geliştirilen web tabanlı bir randevu ve hasta takip sistemidir.
Hayvan sahipleri üye olup evcil hayvanlarını sisteme ekleyebilir, aşı takvimlerini takip edebilir ve uygun hekim ile saati seçerek online randevu alabilir.
Veterinerler kendi randevularını onaylayıp reddedebilir ve muayene sonrası not girebilir. Yönetici ise hizmetleri, hekimleri ve çalışma saatlerini yönetir, raporları inceler.
Veriler ayrıca bir REST API üzerinden sunulur. Bir MCP sunucusu sayesinde kullanıcılar Claude Desktop gibi kendi yapay zekâ asistanlarından randevu ve aşı bilgilerine ulaşabilir.
Sitede bir de **Patika** adında senaryolu bir asistan sayfası vardır: hazır butonlarla aynı REST API'yi çağırıp cevabı gösterir (ücretli yapay zekâ API'si kullanılmaz).

## Kullanılan Teknolojiler

| Konu | Seçim |
|---|---|
| Framework | ASP.NET Core MVC, .NET 10 |
| Veritabanı | SQLite (tek dosya, parola gerektirmez) |
| ORM | Entity Framework Core — Code First + Migration |
| Kimlik | ASP.NET Core Identity (roller: Admin, Veteriner, Uye) |
| API | ASP.NET Core Web API (`[ApiController]`, DTO'lar) |
| MCP | `ModelContextProtocol.AspNetCore` (resmî C# SDK), Streamable HTTP |
| Arayüz | Razor, Bootstrap 5, HTML5, CSS3, JavaScript, jQuery, jQuery Validation |
| Animasyon | GSAP + ScrollTrigger, Lenis, CSS `@view-transition` |

Bütün kütüphaneler ve yazı tipleri `wwwroot/lib/` ve `wwwroot/fonts/` altında yerel kopyalardır. CDN kullanılmaz, uygulama internetsiz de çalışır.

## Kurulum ve Çalıştırma

Gerekenler: [.NET 10 SDK](https://dotnet.microsoft.com/download)

```bash
git clone https://github.com/keremokn1/patika-vet.git
cd patika-vet/VetKlinik
dotnet run
```

- Uygulama açılırken veritabanı (`vetklinik.db`) migration'larla otomatik oluşturulur ve örnek veriler eklenir (`Data/SeedData.cs`). İstenirse elle de oluşturulabilir: `dotnet tool install --global dotnet-ef` → `dotnet ef database update`.
- Adres: `http://localhost:5107`

### Hazır hesaplar

| Rol | E-posta | Şifre |
|---|---|---|
| Admin | `b251210354@sakarya.edu.tr` | `sau` |
| Veteriner | `ayse.demir@patikavet.com` (ayrıca `mehmet.kaya@`, `emre.arslan@`) | `sau` |
| Üye (örnek) | `zeynep@ornek.com` — hayvanları: Pamuk (kedi), Limon (muhabbet kuşu) | `sau` |
| Üye (örnek) | `can@ornek.com` — hayvanları: Karamel, Zeytin (köpek) | `sau` |
| Üye | Kayıt sayfasından yeni hesap açılır (otomatik `Uye` rolü alır) | — |

Örnek üyeler, hayvanlar, aşılar (geçmiş / yaklaşan / gecikmiş) ve randevular (tamamlanmış, onay bekleyen, onaylı, reddedilmiş, iptal) `Data/OrnekVeriler.cs` ile eklenir. Tarihler veritabanının oluşturulduğu güne göre hesaplanır; temiz ve güncel örnek veri için uygulamayı durdurup `vetklinik.db` dosyalarını silmek ve yeniden `dotnet run` yapmak yeterlidir.

`sau` şifresi çalışsın diye Identity şifre kuralları `Program.cs` içinde gevşetilmiştir (en az 3 karakter, rakam/büyük harf/özel karakter zorunlu değil).

## Roller

| Rol | Yapabildikleri |
|---|---|
| **Admin** | Hizmet, klinik bilgisi ve veteriner yönetimi (CRUD), müsaitlik saatleri, bütün randevuları onaylama/reddetme, yönetim paneli, hizmet raporu, acil uyarılar |
| **Veteriner** | Sadece kendi randevularını görür, onaylar/reddeder, "Tamamlandı" yapıp muayene notu girer; randevusu olan hayvanların aşı kayıtlarını görür/ekler |
| **Uye** | Kendi hayvanları (fotoğraflı), aşı kayıtları, randevu alma ve iptal, MCP anahtarı |

Üye adres çubuğunda ID değiştirerek başkasının verisini göremez: sorgular servis katmanında `Id` ile birlikte sahiplik (`SahipId`) kontrolüyle yapılır, başkasının kaydı için 404 döner. MVC, API ve MCP aynı servisleri kullandığı için bu koruma üçünde de geçerlidir.

## Mimari

```
Tarayıcı ──▶ MVC Controller + Razor View ─┐
jQuery   ──▶ API Controller (/api, JSON) ─┼──▶ Services/ (iş kuralları) ──▶ UygulamaDbContext ──▶ SQLite
Yapay zekâ ▶ MCP araçları (/mcp)         ─┘
```

Randevu çakışması, uygun saat hesabı, aşı takvimi ve sahiplik kontrolü gibi iş kuralları yalnızca `Services/` içindedir (`RandevuService`, `AsiService`, `EvcilHayvanService`, `RaporService`, `AcilUyariService`). MVC, API ve MCP bu servisleri çağırır.

**Randevu çakışma kuralı** (`RandevuService.UygunMuAsync`): hekim hizmeti verebiliyor mu → randevu hekimin o günkü çalışma aralığının tamamen içinde mi → hekimin iptal/ret olmayan başka bir randevusuyla çakışıyor mu (`yeniBaslangic < eskiBitis && yeniBitis > eskiBaslangic`) → geçmiş bir saat mi. Uygun değilse nedeni Türkçe mesajla döner.

## Veritabanı Modeli

```mermaid
erDiagram
    Kullanici ||--o{ EvcilHayvan : "sahibidir"
    Kullanici ||--o| Veteriner : "giriş hesabı"
    Veteriner }o--o{ Hizmet : "verebildiği hizmetler"
    Veteriner ||--o{ MusaitlikSaati : "çalışır"
    EvcilHayvan ||--o{ AsiKaydi : "aşıları"
    EvcilHayvan ||--o{ Randevu : "alır"
    Veteriner ||--o{ Randevu : "bakar"
    Hizmet ||--o{ Randevu : "türü"
    Kullanici ||--o{ AcilUyari : "görür"

    Kullanici { string Id PK  string AdSoyad  string Email  string McpAnahtari }
    Klinik { int Id PK  string Ad  string Adres  string Telefon  TimeOnly AcilisSaati  TimeOnly KapanisSaati }
    Hizmet { int Id PK  string Ad  int SureDakika  decimal Ucret  string Aciklama }
    Veteriner { int Id PK  string AdSoyad  string UzmanlikAlani  string KullaniciId FK }
    MusaitlikSaati { int Id PK  int VeterinerId FK  DayOfWeek Gun  TimeOnly Baslangic  TimeOnly Bitis }
    EvcilHayvan { int Id PK  string Ad  string Tur  string Irk  DateTime DogumTarihi  decimal Kilo  string FotografYolu  string SahipId FK }
    AsiKaydi { int Id PK  int EvcilHayvanId FK  string AsiAdi  DateTime YapilmaTarihi  DateTime SonrakiDozTarihi }
    Randevu { int Id PK  int EvcilHayvanId FK  int VeterinerId FK  int HizmetId FK  DateTime Baslangic  DateTime Bitis  decimal Ucret  RandevuDurumu Durum  string MuayeneNotu }
    AcilUyari { int Id PK  string Durum  string Telefon  string Not  DateTime Olusturma  DateTime Gorulme  string GorenKullaniciId FK }
```

| Tablo | Açıklama |
|---|---|
| `Kullanici` | Identity kullanıcısı (`IdentityUser`'dan türer). Ek alanlar: ad soyad ve MCP anahtarı (veritabanında anahtarın kendisi değil özeti tutulur). |
| `Klinik` | Tek kayıt: kliniğin adı, adresi, telefonu ve çalışma saatleri. |
| `Hizmet` | Muayene, aşı, kısırlaştırma gibi hizmetler; süre (dakika) ve ücret. |
| `Veteriner` | Hekim bilgisi ve giriş hesabı. Hizmetlerle çoka-çok ilişkili (EF Core'un otomatik ara tablosu). |
| `MusaitlikSaati` | Hekimin haftanın hangi günü hangi saatler arasında çalıştığı. |
| `EvcilHayvan` | Üyenin hayvanı; tür, ırk, doğum tarihi, kilo, isteğe bağlı fotoğraf. |
| `AsiKaydi` | Yapılan aşı ve bir sonraki doz tarihi (yaklaşan / gecikmiş aşılar buradan hesaplanır). |
| `Randevu` | Hayvan + hekim + hizmet + saat. `Bitis = Baslangic + Hizmet.SureDakika`; `Ucret` randevu anındaki hizmet ücretinin kopyasıdır. Durum: `Bekliyor, Onaylandi, Reddedildi, Tamamlandi, IptalEdildi`. |
| `AcilUyari` | Asistan sayfasından gelen "beni arayın" acil uyarıları; personel gördüğünde işaretlenir. |

## Ekran Görüntüleri

> Görseller `docs/ekran/` klasöründedir.

| Sayfa | Görüntü |
|---|---|
| Ana sayfa | ![Ana sayfa](docs/ekran/ana-sayfa.png) |
| Randevu al | ![Randevu al](docs/ekran/randevu-al.png) |
| Hayvanlarım | ![Hayvanlarım](docs/ekran/hayvanlarim.png) |
| Yönetim paneli | ![Yönetim paneli](docs/ekran/yonetim-paneli.png) |
| Raporlar | ![Raporlar](docs/ekran/raporlar.png) |

## REST API

Bütün uçlar entity değil DTO döndürür. Yetki gereken uçlar sitedeki oturum çerezini kullanır.

| Metot | Uç | Yetki | Açıklama |
|---|---|---|---|
| GET | `/api/veterinerler` | Herkes | Bütün hekimler |
| GET | `/api/veterinerler/uygun?hizmetId=1&tarih=2026-12-17` | Herkes | O gün o hizmeti veren ve boş saati olan hekimler (LINQ) |
| GET | `/api/hizmetler` | Herkes | Hizmet listesi |
| GET | `/api/hayvanlar` | Giriş | Kullanıcının hayvanları |
| GET | `/api/hayvanlar/{id}/asilar` | Giriş | Aşı geçmişi + yaklaşan aşılar (sahiplik kontrollü, başkasınınki 404) |
| GET | `/api/randevular/{id}` | Uye | Kullanıcının tek randevusu |
| POST | `/api/randevular` | Uye | Randevu oluşturur: 201 Created veya çakışma nedeniyle 400 |
| GET | `/api/raporlar/hizmetler` | Admin | Hizmet türüne göre randevu sayısı ve ciro (LINQ `GroupBy`) |
| POST | `/api/acil-uyarilar` | Herkes | Asistan sayfasından acil uyarı gönderir |
| GET | `/api/acil-uyarilar/bekleyen` | Admin, Veteriner | Görülmemiş acil uyarılar |
| POST | `/api/acil-uyarilar/{id}/goruldu` | Admin, Veteriner | Uyarıyı görüldü yapar |

**Örnek — uygun hekimler**

```http
GET /api/veterinerler/uygun?hizmetId=1&tarih=2026-12-17
```
```json
[
  { "veterinerId": 1, "adSoyad": "Dr. Ayşe Demir", "saatler": ["09:00", "09:30", "10:00", "..."] },
  { "veterinerId": 2, "adSoyad": "Dr. Mehmet Kaya", "saatler": ["10:00", "10:30", "11:00", "..."] }
]
```

**Örnek — kurala uymayan randevu (400)**

```http
POST /api/randevular
Content-Type: application/json

{ "evcilHayvanId": 1, "hizmetId": 1, "veterinerId": 1, "baslangic": "2026-12-01T10:00:00" }
```
```json
{ "mesaj": "Geçmiş bir saate randevu alınamaz." }
```

Randevu alma sayfası, hekim ve saat listesini jQuery `$.getJSON` ile bu API'den çeker.

## MCP Sunucusu

Adres: `/mcp` (Streamable HTTP, stateless). Her kullanıcı **Profil › MCP Anahtarım** sayfasında kişisel bir anahtar üretir. İstekler `Authorization: Bearer <anahtar>` başlığıyla gelir; `McpAnahtarMiddleware` kullanıcıyı bulur, bulamazsa 401 döner. Araçlar sadece o kullanıcının verisini döndürür ve sitedeki servislerin aynısını kullanır.

| Araç | Tür | Açıklama |
|---|---|---|
| `hizmetler` | Okuma | Hizmetler: numara, ad, süre, ücret |
| `hayvanlarim` | Okuma | Kullanıcının kayıtlı hayvanları |
| `uygun_saatler(hizmetId, tarih, hayvanAdi?)` | Okuma | O gün boş hekim ve saatler |
| `asi_takvimi(hayvanAdi)` | Okuma | Yapılmış, yaklaşan ve gecikmiş aşılar |
| `randevu_olustur(hayvanAdi, hizmetId, veterinerId, tarihSaat)` | **Yazma** | `Bekliyor` durumunda randevu oluşturur; çakışma varsa nedenini açıklar |

**Test (MCP Inspector):** `npx @modelcontextprotocol/inspector` → Transport: *Streamable HTTP* → URL: `http://localhost:5107/mcp` → Header: `Authorization: Bearer <anahtar>` → Connect → Tools → List Tools.

![MCP Inspector](docs/ekran/mcp-inspector.png)

## Tasarım İlhamı

Ana sayfanın düzeni ve görsel hissi, Dribbble'daki "Tenderline Vet" konseptinden (Juan Pablo Devis) esinlenmiştir. Yalnızca düzen ve his alınmıştır; marka adı, metinler ve Patika asistan karakteri bu projeye aittir.

## Yapay Zekâ Kullanımı

Bu projede (ödevde izin verildiği şekilde) yapay zekâ desteği kullanıldı: kod, Claude Code ile adım adım geliştirildi. Her adımda uygulama tarafımdan çalıştırılıp test edildi, kod okunup anlaşıldıktan sonra commit'lendi. Mimari ve tasarım kararları, kodun derste işlenen seviyede ve sunumda açıklanabilir olmasını gözeterek verildi.
