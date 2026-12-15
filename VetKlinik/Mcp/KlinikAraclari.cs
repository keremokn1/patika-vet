// MCP araçları: Claude Desktop gibi bir yapay zekâ asistanı bu metotları "araç" olarak çağırır.
// Hiçbir iş kuralı burada yazılmaz; hepsi MVC ve REST API'nin kullandığı servisleri çağırır.
// Kullanıcı, McpAnahtarMiddleware'in anahtardan bulduğu kişidir; araçlar sadece onun verisini döndürür.
// Araçlar CallToolResult döndürür: işlem başarısızsa IsError = true olur, yapay zekâ bunu net anlar.
using System.ComponentModel;
using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Identity;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Mcp
{
    [McpServerToolType]
    public class KlinikAraclari
    {
        private static readonly CultureInfo Turkce = new CultureInfo("tr-TR");

        private readonly RandevuService _randevuServisi;
        private readonly AsiService _asiServisi;
        private readonly EvcilHayvanService _hayvanServisi;
        private readonly UserManager<Kullanici> _kullaniciYoneticisi;
        private readonly IHttpContextAccessor _httpBaglami;

        public KlinikAraclari(RandevuService randevuServisi, AsiService asiServisi, EvcilHayvanService hayvanServisi,
            UserManager<Kullanici> kullaniciYoneticisi, IHttpContextAccessor httpBaglami)
        {
            _randevuServisi = randevuServisi;
            _asiServisi = asiServisi;
            _hayvanServisi = hayvanServisi;
            _kullaniciYoneticisi = kullaniciYoneticisi;
            _httpBaglami = httpBaglami;
        }

        // Middleware anahtarı kontrol edip kullanıcıyı HttpContext.User'a koydu; buraya gelen istekte kullanıcı hep vardır
        private string KullaniciId => _kullaniciYoneticisi.GetUserId(_httpBaglami.HttpContext!.User)!;

        [McpServerTool(Name = "hizmetler", ReadOnly = true)]
        [Description("Kliniğin verdiği hizmetleri listeler: hizmet numarası (hizmetId), adı, süresi ve ücreti. " +
                     "Diğer araçlarda hizmetId gerektiğinde önce bunu çağır.")]
        public async Task<CallToolResult> Hizmetler()
        {
            var hizmetler = await _randevuServisi.HizmetlerAsync();
            var metin = new StringBuilder("Hizmetler:\n");
            foreach (var h in hizmetler)
                metin.AppendLine($"- hizmetId {h.Id}: {h.Ad}, {h.SureDakika} dk, {h.Ucret.ToString("N2", Turkce)} TL");
            return Basarili(metin.ToString());
        }

        [McpServerTool(Name = "hayvanlarim", ReadOnly = true)]
        [Description("Giriş yapan kullanıcının kayıtlı evcil hayvanlarını listeler (ad, tür, ırk). " +
                     "Diğer araçlar hayvanı bu listedeki adıyla ister.")]
        public async Task<CallToolResult> Hayvanlarim()
        {
            var hayvanlar = await _hayvanServisi.KullanicininHayvanlariAsync(KullaniciId);
            if (hayvanlar.Count == 0)
                return Basarili("Kayıtlı hayvanınız yok. Önce sitede Hayvanlarım sayfasından hayvan ekleyin.");

            var metin = new StringBuilder("Hayvanlarınız:\n");
            foreach (var h in hayvanlar)
                metin.AppendLine($"- {h.Ad} ({h.Tur}{(string.IsNullOrEmpty(h.Irk) ? "" : ", " + h.Irk)})");
            return Basarili(metin.ToString());
        }

        [McpServerTool(Name = "uygun_saatler", ReadOnly = true)]
        [Description("Seçilen gün ve hizmet için randevu alınabilecek boş saatleri, hekim hekim listeler. " +
                     "Her hekimin veterinerId'si de yazılır; randevu_olustur bu numarayı ister. " +
                     "Randevu belirli bir hayvan içinse hayvanAdi'ni de ver: o hayvanın başka randevusu olan saatler çıkarılır.")]
        public async Task<CallToolResult> UygunSaatler(
            [Description("Hizmet numarası (hizmetler aracından)")] int hizmetId,
            [Description("Gün, YYYY-AA-GG biçiminde. Örnek: 2026-12-14")] string tarih,
            [Description("İsteğe bağlı: randevunun alınacağı hayvanın adı. Örnek: Pamuk")] string? hayvanAdi = null)
        {
            if (!DateTime.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var gun))
                return Hata("Tarih anlaşılamadı. YYYY-AA-GG biçiminde yazın, örnek: 2026-12-14");

            // Hayvan verildiyse sitedeki randevu formu gibi o hayvanın dolu saatlerini de hesaba kat
            int? hayvanId = null;
            if (!string.IsNullOrWhiteSpace(hayvanAdi))
            {
                var hayvan = await _hayvanServisi.KullanicininHayvaniAdlaAsync(KullaniciId, hayvanAdi);
                if (hayvan == null)
                    return Hata(await HayvanBulunamadiAsync(hayvanAdi));
                hayvanId = hayvan.Id;
            }

            // Boş saat hesabı (mesai, çakışma, geçmiş saat, hayvanın kendi randevuları) tamamen RandevuService'te
            var saatler = await _randevuServisi.UygunSaatlerAsync(hizmetId, gun, hayvanId);
            if (saatler.Count == 0)
                return Basarili($"{gun.ToString("dd MMMM yyyy dddd", Turkce)} için bu hizmette boş saat yok. Başka bir gün deneyin.");

            var metin = new StringBuilder($"{gun.ToString("dd MMMM yyyy dddd", Turkce)} boş saatler:\n");
            foreach (var hekim in saatler.GroupBy(s => new { s.VeterinerId, s.VeterinerAdSoyad }))
            {
                var liste = string.Join(", ", hekim.Select(s => s.Baslangic.ToString("HH:mm")));
                metin.AppendLine($"- {hekim.Key.VeterinerAdSoyad} (veterinerId {hekim.Key.VeterinerId}): {liste}");
            }
            return Basarili(metin.ToString());
        }

        [McpServerTool(Name = "asi_takvimi", ReadOnly = true)]
        [Description("Kullanıcının adı verilen hayvanının yapılmış aşılarını ve yaklaşan/gecikmiş aşı dozlarını listeler.")]
        public async Task<CallToolResult> AsiTakvimi(
            [Description("Hayvanın adı (hayvanlarim aracındaki gibi). Örnek: Pamuk")] string hayvanAdi)
        {
            var hayvan = await _hayvanServisi.KullanicininHayvaniAdlaAsync(KullaniciId, hayvanAdi);
            if (hayvan == null)
                return Hata(await HayvanBulunamadiAsync(hayvanAdi));

            // Yaklaşan / gecikmiş hesabı sitedeki aşı takvimiyle aynı servis metodundan gelir
            var satirlar = await _asiServisi.TakvimAsync(hayvan);
            if (satirlar.Count == 0)
                return Basarili($"{hayvan.Ad} için kayıtlı aşı yok.");

            var metin = new StringBuilder($"{hayvan.Ad} aşı takvimi:\n");
            foreach (var s in satirlar.OrderBy(s => s.Tarih))
                metin.AppendLine($"- {s.Tarih.ToString("dd.MM.yyyy")} {s.AsiAdi}: {DurumMetni(s.Durum)}");
            return Basarili(metin.ToString());
        }

        [McpServerTool(Name = "randevu_olustur", ReadOnly = false, Destructive = false)]
        [Description("Kullanıcının hayvanı için randevu oluşturur. Randevu 'Bekliyor' durumunda kaydedilir, hekim onaylar. " +
                     "Saat dolu, mesai dışı veya geçmişse randevu alınmaz ve nedeni yazılır. Önce uygun_saatler ile boş saat bul.")]
        public async Task<CallToolResult> RandevuOlustur(
            [Description("Hayvanın adı. Örnek: Pamuk")] string hayvanAdi,
            [Description("Hizmet numarası (hizmetler aracından)")] int hizmetId,
            [Description("Hekim numarası (uygun_saatler aracından)")] int veterinerId,
            [Description("Randevu başlangıcı, YYYY-AA-GG SS:DD biçiminde. Örnek: 2026-12-14 10:30")] string tarihSaat)
        {
            if (!DateTime.TryParseExact(tarihSaat, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var baslangic))
                return Hata("Tarih ve saat anlaşılamadı. YYYY-AA-GG SS:DD biçiminde yazın, örnek: 2026-12-14 10:30");

            var hayvan = await _hayvanServisi.KullanicininHayvaniAdlaAsync(KullaniciId, hayvanAdi);
            if (hayvan == null)
                return Hata(await HayvanBulunamadiAsync(hayvanAdi));

            // Sahiplik, hekim-hizmet uyumu, mesai, çakışma ve geçmiş saat kontrollerinin hepsi bu metotta.
            // Sitedeki form ve POST /api/randevular da aynı metodu çağırır; mesaj aynen yapay zekâya gider.
            var sonuc = await _randevuServisi.RandevuOlusturAsync(KullaniciId, hayvan.Id, hizmetId, veterinerId, baslangic);
            return sonuc.Basarili ? Basarili(sonuc.Mesaj) : Hata("Randevu alınamadı: " + sonuc.Mesaj);
        }

        // Aracın cevabı: düz metin. IsError, yapay zekâya "işlem olmadı, başka bir şey dene" demenin standart yolu.
        private static CallToolResult Basarili(string metin)
        {
            return new CallToolResult { Content = [new TextContentBlock { Text = metin }], IsError = false };
        }

        private static CallToolResult Hata(string metin)
        {
            return new CallToolResult { Content = [new TextContentBlock { Text = metin }], IsError = true };
        }

        // Yapay zekâ yanlış ad yazdıysa doğru adları da söyleyelim ki tekrar deneyebilsin
        private async Task<string> HayvanBulunamadiAsync(string hayvanAdi)
        {
            var hayvanlar = await _hayvanServisi.KullanicininHayvanlariAsync(KullaniciId);
            if (hayvanlar.Count == 0)
                return "Kayıtlı hayvanınız yok.";
            return $"\"{hayvanAdi}\" adında bir hayvanınız yok. Hayvanlarınız: {string.Join(", ", hayvanlar.Select(h => h.Ad))}";
        }

        private static string DurumMetni(AsiDurumu durum)
        {
            if (durum == AsiDurumu.Gecmis) return "yapıldı";
            if (durum == AsiDurumu.Yaklasan) return "yaklaşan doz";
            return "GECİKMİŞ doz (tarihi geçti, yapılmadı)";
        }
    }
}
