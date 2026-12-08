// Yönetim raporları. Şimdilik "hizmet türüne göre randevu sayısı ve ciro"; Adım 12'deki rapor sayfası da bunu kullanacak.
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Models;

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
    }
}
