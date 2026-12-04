// Aşı kayıtlarıyla ilgili iş kuralları: kim hangi hayvanın aşısını görebilir, aşı takvimi (geçmiş / yaklaşan / gecikmiş),
// ekleme / güncelleme / silme. Erişim kontrolü burada olduğu için MVC, API ve MCP aynı korumayı kullanır.
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Services
{
    public class AsiService
    {
        private readonly UygulamaDbContext _db;

        public AsiService(UygulamaDbContext db)
        {
            _db = db;
        }

        // ERİŞİM KURALI (her sorgu buradan geçer):
        // Admin → bütün hayvanlar, Veteriner → kendisinde randevusu olan hayvanlar, Üye → sadece kendi hayvanları.
        // IQueryable döndürüyoruz: sorgu henüz çalışmaz, çağıran metot üstüne Where/OrderBy ekleyip tek sorguda çalıştırır.
        private IQueryable<EvcilHayvan> ErisilebilirHayvanlar(string kullaniciId, string rol)
        {
            if (rol == "Admin")
                return _db.EvcilHayvanlar;

            if (rol == "Veteriner")
            {
                // Reddedilen veya iptal edilen randevu hekime o hayvanın kaydını açmaz
                return _db.EvcilHayvanlar.Where(h => h.Randevular.Any(r =>
                    r.Veteriner!.KullaniciId == kullaniciId
                    && r.Durum != RandevuDurumu.Reddedildi
                    && r.Durum != RandevuDurumu.IptalEdildi));
            }

            return _db.EvcilHayvanlar.Where(h => h.SahipId == kullaniciId);
        }

        // Aşı ekleme formundaki "hayvan seç" listesi
        public async Task<List<EvcilHayvan>> HayvanlarAsync(string kullaniciId, string rol)
        {
            return await ErisilebilirHayvanlar(kullaniciId, rol)
                .OrderBy(h => h.Ad)
                .ToListAsync();
        }

        // ID DEĞİŞTİRME KORUMASI: erişemediği bir hayvanın id'si yazılırsa null döner → controller 404 verir
        public async Task<EvcilHayvan?> HayvanGetirAsync(int hayvanId, string kullaniciId, string rol)
        {
            return await ErisilebilirHayvanlar(kullaniciId, rol)
                .FirstOrDefaultAsync(h => h.Id == hayvanId);
        }

        // Aşı Kayıtları sayfası: kullanıcının erişebildiği hayvanların bütün aşıları, en yenisi üstte
        public async Task<List<AsiKaydi>> KayitlarAsync(string kullaniciId, string rol)
        {
            var hayvanIdleri = ErisilebilirHayvanlar(kullaniciId, rol).Select(h => h.Id);

            return await _db.AsiKayitlari
                .Include(a => a.EvcilHayvan)
                .Where(a => hayvanIdleri.Contains(a.EvcilHayvanId))
                .OrderByDescending(a => a.YapilmaTarihi)
                .ToListAsync();
        }

        // Tek bir aşı kaydı (düzenle / sil için). Erişemediği hayvanın kaydıysa null döner.
        public async Task<AsiKaydi?> KayitGetirAsync(int id, string kullaniciId, string rol)
        {
            var hayvanIdleri = ErisilebilirHayvanlar(kullaniciId, rol).Select(h => h.Id);

            return await _db.AsiKayitlari
                .Include(a => a.EvcilHayvan)
                .FirstOrDefaultAsync(a => a.Id == id && hayvanIdleri.Contains(a.EvcilHayvanId));
        }

        // AŞI TAKVİMİ: yapılmış her aşı "geçmiş" satırıdır. Sonraki doz tarihi varsa ve o aşı daha sonra
        // tekrar yapılmamışsa, sonraki doz da bir satır olur: tarihi gelmediyse "yaklaşan", geçtiyse "gecikmiş".
        // Parametre id değil EvcilHayvan: hayvan önce HayvanGetirAsync ile (erişim kontrolüyle) getirilmiş olmalı.
        public async Task<List<AsiTakvimSatiri>> TakvimAsync(EvcilHayvan hayvan)
        {
            var kayitlar = await _db.AsiKayitlari
                .Where(a => a.EvcilHayvanId == hayvan.Id)
                .ToListAsync();

            var satirlar = new List<AsiTakvimSatiri>();
            foreach (var kayit in kayitlar)
            {
                satirlar.Add(new AsiTakvimSatiri(kayit.Id, kayit.AsiAdi, kayit.YapilmaTarihi, AsiDurumu.Gecmis));

                if (kayit.SonrakiDozTarihi == null) continue;   // tek dozluk aşı
                if (TekrarYapildiMi(kayit, kayitlar)) continue;  // sonraki doz zaten yapılmış

                var tarih = kayit.SonrakiDozTarihi.Value;
                var durum = tarih.Date >= DateTime.Today ? AsiDurumu.Yaklasan : AsiDurumu.Gecikmis;
                satirlar.Add(new AsiTakvimSatiri(kayit.Id, kayit.AsiAdi, tarih, durum));
            }

            // Zaman çizgisinde en ileri tarih en üstte
            return satirlar.OrderByDescending(s => s.Tarih).ToList();
        }

        // Aynı isimli aşı bu kayıttan sonra tekrar yapılmış mı? ("Kuduz" ile "kuduz" aynı sayılır)
        private static bool TekrarYapildiMi(AsiKaydi kayit, List<AsiKaydi> kayitlar)
        {
            return kayitlar.Any(k =>
                k.YapilmaTarihi > kayit.YapilmaTarihi
                && string.Equals(k.AsiAdi.Trim(), kayit.AsiAdi.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        public async Task EkleAsync(AsiKaydi kayit)
        {
            _db.AsiKayitlari.Add(kayit);
            await _db.SaveChangesAsync();
        }

        // Kayıt KayitGetirAsync ile (erişim kontrolüyle) getirilmiş olmalı; alanları controller doldurur
        public async Task GuncelleAsync()
        {
            await _db.SaveChangesAsync();
        }

        public async Task SilAsync(AsiKaydi kayit)
        {
            _db.AsiKayitlari.Remove(kayit);
            await _db.SaveChangesAsync();
        }
    }
}
