// Acil uyarı iş kuralları: telefon ve durum kontrolü, aynı numaradan sık gönderimi engelleme,
// bekleyen uyarıların listesi ve "görüldü" işaretleme. API ve admin sayfası bu sınıfı kullanır.
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Services
{
    public class AcilUyariService
    {
        // Asistan formundaki seçeneklerle aynı olmalı (asistan.js → acilFormu)
        public static readonly string[] Durumlar = { "Zehirlenme", "Nefes darlığı", "Kanama", "Kaza / yaralanma", "Diğer" };

        // Aynı numara bu süre içinde ikinci kez uyarı gönderemez (yanlışlıkla çift tıklama, panik tekrarları)
        private const int TekrarSiniriDakika = 5;

        private readonly UygulamaDbContext _db;

        public AcilUyariService(UygulamaDbContext db)
        {
            _db = db;
        }

        // Yeni uyarı kaydeder. Tekrar = true ise neden 5 dakika kuralıdır; API bunu 400 değil 429 olarak döner.
        public async Task<(bool Basarili, bool Tekrar, string Mesaj, AcilUyari? Uyari)> OlusturAsync(
            string durum, string telefon, string? not)
        {
            if (!Durumlar.Contains(durum))
                return (false, false, "Lütfen listeden bir durum seçin.", null);

            var temizTelefon = TelefonuTemizle(telefon);
            if (temizTelefon == null)
                return (false, false, "Telefon numarası geçerli değil. Örnek: 0532 123 45 67", null);

            // Son 5 dakikada bu numaradan uyarı geldiyse ikinciyi kaydetmiyoruz; klinik zaten arayacak
            var sinir = DateTime.Now.AddMinutes(-TekrarSiniriDakika);
            var yakinZamandaVar = await _db.AcilUyarilar.AnyAsync(u => u.Telefon == temizTelefon && u.Olusturma > sinir);
            if (yakinZamandaVar)
                return (false, true, "Uyarınız zaten iletildi, sizi arayacağız.", null);

            var uyari = new AcilUyari
            {
                Durum = durum,
                Telefon = temizTelefon,
                Not = string.IsNullOrWhiteSpace(not) ? null : not.Trim(),
                Olusturma = DateTime.Now
            };
            _db.AcilUyarilar.Add(uyari);
            await _db.SaveChangesAsync();

            return (true, false, "Uyarınız kliniğe iletildi.", uyari);
        }

        // "0532 123 45 67", "(0532) 123-45-67", "5321234567" hepsi → "05321234567". Geçersizse null.
        // Kabul edilenler: cep (05xx) veya sabit hat (02xx, 03xx, 04xx alan kodları).
        private static string? TelefonuTemizle(string telefon)
        {
            var rakamlar = new string(telefon.Where(char.IsDigit).ToArray());

            // Başındaki 0 yazılmamışsa ekle; böylece aynı numara her zaman aynı biçimde saklanır
            if (rakamlar.Length == 10)
                rakamlar = "0" + rakamlar;

            if (rakamlar.Length != 11 || rakamlar[0] != '0')
                return null;

            // İkinci hane: 5 = cep, 2/3/4 = sabit hat
            if (!"5234".Contains(rakamlar[1]))
                return null;

            return rakamlar;
        }

        // Ekranda göstermek için: "05321234567" → "0532 111 11 11". Şerit (API DTO'su) ve admin sayfası bunu kullanır;
        // biçim değişecekse tek yer burası. Veritabanında rakamlar olduğu gibi kalır, tel: linki de onları kullanır.
        public static string TelefonuBicimle(string telefon)
        {
            // Kayıtlar TelefonuTemizle'den geçtiği için hep 11 hane; yine de beklenmedik bir değerde hata vermesin
            if (telefon.Length != 11)
                return telefon;

            return telefon.Substring(0, 4) + " " + telefon.Substring(4, 3) + " "
                 + telefon.Substring(7, 2) + " " + telefon.Substring(9, 2);
        }

        // Henüz kimsenin "Görüldü" demediği uyarılar, en yenisi en üstte (panel şeridi için)
        public async Task<List<AcilUyari>> BekleyenlerAsync()
        {
            return await _db.AcilUyarilar
                .Where(u => u.Gorulme == null)
                .OrderByDescending(u => u.Olusturma)
                .ToListAsync();
        }

        // Admin sayfası için tüm uyarılar; "kim gördü" adını göstermek için kullanıcı da yüklenir
        public async Task<List<AcilUyari>> TumuAsync()
        {
            return await _db.AcilUyarilar
                .Include(u => u.GorenKullanici)
                .OrderByDescending(u => u.Olusturma)
                .ToListAsync();
        }

        // Uyarıyı görüldü olarak işaretler. Kayıt yoksa false döner (API 404 verir).
        public async Task<(bool Basarili, string Mesaj)> GorulduYapAsync(int id, string kullaniciId)
        {
            var uyari = await _db.AcilUyarilar.FindAsync(id);
            if (uyari == null)
                return (false, "Uyarı bulunamadı.");

            // İki hekim aynı anda basarsa ilk göreni silmeyelim
            if (uyari.Gorulme == null)
            {
                uyari.Gorulme = DateTime.Now;
                uyari.GorenKullaniciId = kullaniciId;
                await _db.SaveChangesAsync();
            }

            return (true, "Uyarı görüldü olarak işaretlendi.");
        }
    }
}
