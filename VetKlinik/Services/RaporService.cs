// Yönetim raporları: hizmet türüne göre randevu sayısı ve ciro (09 / RAPORLAR, API) ve yönetim panelinin istatistik kartları.
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Services
{
    public class RaporService
    {
        private readonly UygulamaDbContext _db;

        public RaporService(UygulamaDbContext db)
        {
            _db = db;
        }

        // Her hizmet listelenir; hiç randevusu olmayan hizmet 0 randevu, 0 ciro ile görünür.
        // Reddedilen ve iptal edilen randevular sayılmaz. Ciro sadece "Tamamlandı" randevulardan gelir.
        public async Task<List<HizmetRaporDto>> HizmetRaporuAsync()
        {
            var hizmetler = await _db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();

            // SQLite, decimal (Ucret) toplamını veritabanında hesaplayamıyor; bu yüzden randevuları
            // ToListAsync ile belleğe alıyoruz, gruplama ve toplamayı C# tarafında yapıyoruz.
            var randevular = await _db.Randevular
                .Where(r => r.Durum != RandevuDurumu.Reddedildi && r.Durum != RandevuDurumu.IptalEdildi)
                .ToListAsync();

            // ToLookup = GroupBy'ın sözlük gibi kullanılan hali: randevuları hizmet id'sine göre gruplar.
            // Farkı: gruplar[5] gibi olmayan bir anahtar istenince hata değil BOŞ liste döner →
            // randevusu olmayan hizmet otomatik olarak 0 sayı ve 0 ciro alır.
            var gruplar = randevular.ToLookup(r => r.HizmetId);

            return hizmetler
                .Select(h => new HizmetRaporDto
                {
                    HizmetAdi = h.Ad,
                    RandevuSayisi = gruplar[h.Id].Count(),
                    TamamlananCiro = gruplar[h.Id].Where(r => r.Durum == RandevuDurumu.Tamamlandi).Sum(r => r.Ucret)
                })
                .OrderByDescending(d => d.RandevuSayisi)
                .ToList();
        }

        // 08 / YÖNETİM PANELİ'nin 4 kartı. Bekleyen randevu tablosunu controller RandevuService'ten ayrıca doldurur.
        public async Task<YonetimPaneliViewModel> PanelOzetiAsync()
        {
            var bugun = DateTime.Today;
            var yarin = bugun.AddDays(1);

            var model = new YonetimPaneliViewModel
            {
                BekleyenSayisi = await _db.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Bekliyor),
                // "Bugünkü randevu" sayısına reddedilen ve iptal edilenler girmez; o saatlerde kimse gelmeyecek
                BugunkuSayisi = await _db.Randevular.CountAsync(r => r.Baslangic >= bugun && r.Baslangic < yarin
                    && r.Durum != RandevuDurumu.Reddedildi && r.Durum != RandevuDurumu.IptalEdildi),
                HekimSayisi = await _db.Veterinerler.CountAsync(),
                BuAyTamamlananCiro = await BuAyTamamlananCiroAsync()
            };
            return model;
        }

        // Rapor sayfasıyla aynı kural: ciroya sadece "Tamamlandı" randevular girer.
        private async Task<decimal> BuAyTamamlananCiroAsync()
        {
            var ayBasi = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            var sonrakiAyBasi = ayBasi.AddMonths(1);

            // SQLite decimal toplayamadığı için (bkz. HizmetRaporuAsync) ücretleri listeye alıp C#'ta topluyoruz
            var ucretler = await _db.Randevular
                .Where(r => r.Durum == RandevuDurumu.Tamamlandi && r.Baslangic >= ayBasi && r.Baslangic < sonrakiAyBasi)
                .Select(r => r.Ucret)
                .ToListAsync();
            return ucretler.Sum();
        }
    }
}
