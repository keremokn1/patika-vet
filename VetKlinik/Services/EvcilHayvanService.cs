// Evcil hayvanlarla ilgili iş kuralları: listeleme, sahiplik kontrolü, ekleme/güncelleme/silme ve fotoğraf kaydetme.
// Sahiplik kontrolü burada olduğu için MVC, API ve MCP aynı korumayı kullanır.
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Services
{
    public class EvcilHayvanService
    {
        // Fotoğraf kuralları: sadece jpg/png ve en fazla 2 MB
        private static readonly string[] IzinliUzantilar = { ".jpg", ".jpeg", ".png" };
        private const long EnBuyukBoyut = 2 * 1024 * 1024;

        private readonly UygulamaDbContext _db;
        private readonly IWebHostEnvironment _ortam;   // wwwroot klasörünün diskteki yerini verir

        public EvcilHayvanService(UygulamaDbContext db, IWebHostEnvironment ortam)
        {
            _db = db;
            _ortam = ortam;
        }

        // Giriş yapan üyenin hayvanları
        public async Task<List<EvcilHayvan>> KullanicininHayvanlariAsync(string kullaniciId)
        {
            return await _db.EvcilHayvanlar
                .Where(h => h.SahipId == kullaniciId)
                .OrderBy(h => h.Ad)
                .ToListAsync();
        }

        // MCP araçları için: yapay zekâ hayvanı id ile değil adıyla söyler ("Pamuk'un aşıları").
        // Sadece bu kullanıcının hayvanları arasında aranır (sahiplik kontrolü), başkasının "Pamuk"u bulunmaz.
        // Büyük/küçük harf Türkçe kurala göre önemsiz: "pamuk", "PAMUK", "Işık"/"ışık" eşleşir. Bulamazsa null.
        public async Task<EvcilHayvan?> KullanicininHayvaniAdlaAsync(string kullaniciId, string ad)
        {
            var hayvanlar = await KullanicininHayvanlariAsync(kullaniciId);
            var turkce = new CultureInfo("tr-TR");
            return hayvanlar.FirstOrDefault(h =>
                string.Compare(h.Ad.Trim(), ad.Trim(), turkce, CompareOptions.IgnoreCase) == 0);
        }

        // Admin için bütün hayvanlar, sahipleriyle birlikte
        public async Task<List<EvcilHayvan>> TumHayvanlarAsync()
        {
            return await _db.EvcilHayvanlar
                .Include(h => h.Sahip)
                .OrderBy(h => h.Ad)
                .ToListAsync();
        }

        // ID DEĞİŞTİRME KORUMASI: id ile birlikte SahipId de aranır.
        // Üye adres çubuğuna başkasının hayvan id'sini yazarsa kayıt bulunmaz, null döner → controller 404 verir.
        public async Task<EvcilHayvan?> HayvanGetirAsync(int id, string kullaniciId)
        {
            return await _db.EvcilHayvanlar
                .FirstOrDefaultAsync(h => h.Id == id && h.SahipId == kullaniciId);
        }

        // Admin her hayvanı görebilir, bu yüzden sahiplik filtresi yok
        public async Task<EvcilHayvan?> HayvanGetirAdminAsync(int id)
        {
            return await _db.EvcilHayvanlar
                .Include(h => h.Sahip)
                .FirstOrDefaultAsync(h => h.Id == id);
        }

        public async Task<int> RandevuSayisiAsync(int hayvanId)
        {
            return await _db.Randevular.CountAsync(r => r.EvcilHayvanId == hayvanId);
        }

        public async Task EkleAsync(EvcilHayvan hayvan, IFormFile? fotograf)
        {
            if (fotograf != null)
                hayvan.FotografYolu = await FotografKaydetAsync(fotograf);

            _db.EvcilHayvanlar.Add(hayvan);
            await _db.SaveChangesAsync();
        }

        // Hayvan HayvanGetirAsync ile (sahiplik kontrolüyle) getirilmiş olmalı; alanları controller doldurur.
        public async Task GuncelleAsync(EvcilHayvan hayvan, IFormFile? yeniFotograf)
        {
            if (yeniFotograf != null)
            {
                // Yeni fotoğraf geldiyse eskisi diskte boşuna yer kaplamasın
                FotografSil(hayvan.FotografYolu);
                hayvan.FotografYolu = await FotografKaydetAsync(yeniFotograf);
            }
            await _db.SaveChangesAsync();
        }

        // Randevusu olan hayvan silinmez: yoksa randevular da silinir, hekimin geçmişi ve raporlar bozulur.
        public async Task<(bool Basarili, string Mesaj)> SilAsync(EvcilHayvan hayvan)
        {
            if (await RandevuSayisiAsync(hayvan.Id) > 0)
                return (false, $"{hayvan.Ad} adına randevu kaydı olduğu için silinemez.");

            // Aşı kayıtları hayvana bağlı olduğu için EF Core onları da siler (cascade)
            _db.EvcilHayvanlar.Remove(hayvan);
            await _db.SaveChangesAsync();
            FotografSil(hayvan.FotografYolu);
            return (true, $"{hayvan.Ad} silindi.");
        }

        // Fotoğraf uygunsa null, değilse kullanıcıya gösterilecek hata mesajını döndürür
        public string? FotografKontrolEt(IFormFile? fotograf)
        {
            if (fotograf == null) return null;   // fotoğraf zorunlu değil

            var uzanti = Path.GetExtension(fotograf.FileName).ToLowerInvariant();
            if (!IzinliUzantilar.Contains(uzanti))
                return "Sadece JPG veya PNG fotoğraf yükleyebilirsiniz.";
            if (fotograf.Length > EnBuyukBoyut)
                return "Fotoğraf en fazla 2 MB olabilir.";
            return null;
        }

        // Dosyayı wwwroot/uploads altına rastgele (Guid) bir isimle kaydeder.
        // Kullanıcının verdiği dosya adını kullanmıyoruz: aynı isimli iki dosya birbirini ezmesin,
        // "../" gibi tehlikeli isimlerle başka klasöre yazılamasın.
        private async Task<string> FotografKaydetAsync(IFormFile fotograf)
        {
            var klasor = Path.Combine(_ortam.WebRootPath, "uploads");
            Directory.CreateDirectory(klasor);   // klasör yoksa oluşturur, varsa bir şey yapmaz

            var dosyaAdi = Guid.NewGuid().ToString() + Path.GetExtension(fotograf.FileName).ToLowerInvariant();
            using (var akim = new FileStream(Path.Combine(klasor, dosyaAdi), FileMode.Create))
            {
                await fotograf.CopyToAsync(akim);
            }
            return "/uploads/" + dosyaAdi;   // veritabanına tarayıcıda kullanılacak yol yazılır
        }

        // Sadece kullanıcıların yüklediği /uploads/ dosyaları silinir. Örnek hayvanlar sitenin kendi /img/
        // fotoğraflarını kullanıyor; onlar silinirse ana sayfa da bozulurdu.
        private void FotografSil(string? yol)
        {
            if (string.IsNullOrEmpty(yol) || !yol.StartsWith("/uploads/")) return;
            var tamYol = Path.Combine(_ortam.WebRootPath, yol.TrimStart('/'));
            if (File.Exists(tamYol)) File.Delete(tamYol);
        }
    }
}
