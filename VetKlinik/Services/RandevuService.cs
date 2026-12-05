// Randevuyla ilgili bütün iş kuralları: uygunluk (çakışma) kontrolü, boş saatlerin listesi, randevu oluşturma ve iptal.
// MVC, API ve MCP bu sınıfı çağırır; kurallar sadece burada yazılıdır.
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Services
{
    public class RandevuService
    {
        // Uygun saatler bu aralıkla gezilir: 09:00, 09:30, 10:00 ...
        private const int AdimDakika = 30;

        private readonly UygulamaDbContext _db;

        public RandevuService(UygulamaDbContext db)
        {
            _db = db;
        }

        // RANDEVU UYGUN MU? Kurallar sırayla kontrol edilir; ilk takılan kuralın Türkçe nedeni döner.
        // Aynı mesaj MVC'de kullanıcıya, MCP'de yapay zekâya gösterilir.
        public async Task<(bool Uygun, string Mesaj)> UygunMuAsync(int veterinerId, int hizmetId, DateTime baslangic)
        {
            var hizmet = await _db.Hizmetler.FindAsync(hizmetId);
            if (hizmet == null)
                return (false, "Seçilen hizmet bulunamadı.");

            var veteriner = await _db.Veterinerler
                .Include(v => v.Hizmetler)
                .FirstOrDefaultAsync(v => v.Id == veterinerId);
            if (veteriner == null)
                return (false, "Seçilen hekim bulunamadı.");

            // Bitiş saati hizmetin süresinden hesaplanır
            var bitis = baslangic.AddMinutes(hizmet.SureDakika);

            // Kural 1: Hekim bu hizmeti verebiliyor mu?
            if (!veteriner.Hizmetler.Any(h => h.Id == hizmetId))
                return (false, $"{veteriner.AdSoyad} \"{hizmet.Ad}\" hizmetini vermiyor.");

            // Kural 2: Randevu, hekimin o günkü çalışma aralığının TAMAMEN içinde mi?
            if (!await CalismaSaatiIcindeMiAsync(veterinerId, baslangic, bitis))
                return (false, $"{veteriner.AdSoyad} {baslangic:dd.MM.yyyy HH:mm} – {bitis:HH:mm} arasında çalışmıyor.");

            // Kural 3: Hekimin başka bir randevusuyla çakışıyor mu?
            var cakisan = await CakisanRandevuAsync(veterinerId, baslangic, bitis);
            if (cakisan != null)
                return (false, $"{veteriner.AdSoyad} bu saatte dolu ({cakisan.Baslangic:HH:mm} – {cakisan.Bitis:HH:mm} arası başka bir randevusu var).");

            // Kural 4: Geçmiş bir saate randevu alınamaz
            if (baslangic <= DateTime.Now)
                return (false, "Geçmiş bir saate randevu alınamaz.");

            return (true, "Bu saat uygun.");
        }

        // Kural 2'nin ayrıntısı: hekimin o gün için tanımlı aralıklarından biri randevuyu tamamen kapsamalı.
        // Örnek: aralık 09:00-17:00 ise 16:30'da başlayan 60 dakikalık randevu (bitiş 17:30) uygun DEĞİL.
        private async Task<bool> CalismaSaatiIcindeMiAsync(int veterinerId, DateTime baslangic, DateTime bitis)
        {
            // Gece yarısını geçen randevu olmaz (aralıklar tek bir günün içinde)
            if (bitis.Date != baslangic.Date)
                return false;

            var aralikler = await _db.MusaitlikSaatleri
                .Where(m => m.VeterinerId == veterinerId && m.Gun == baslangic.DayOfWeek)
                .ToListAsync();

            var randevuBas = TimeOnly.FromDateTime(baslangic);
            var randevuBit = TimeOnly.FromDateTime(bitis);
            return aralikler.Any(a => randevuBas >= a.Baslangic && randevuBit <= a.Bitis);
        }

        // Kural 3'ün ayrıntısı: ÇAKIŞMA FORMÜLÜ
        //   yeniBaslangic < eskiBitis  &&  yeniBitis > eskiBaslangic
        // Yani yeni randevu, eskisi bitmeden başlıyor VE eskisi başladıktan sonra bitiyorsa iki randevu üst üste biniyor.
        // Uç uca randevular (biri 10:30'da bitip diğeri 10:30'da başlıyor) çakışma sayılmaz.
        // Reddedilen ve iptal edilen randevular saati boşaltır, hesaba katılmaz.
        private async Task<Randevu?> CakisanRandevuAsync(int veterinerId, DateTime yeniBaslangic, DateTime yeniBitis)
        {
            return await _db.Randevular
                .Where(r => r.VeterinerId == veterinerId
                    && r.Durum != RandevuDurumu.Reddedildi
                    && r.Durum != RandevuDurumu.IptalEdildi)
                .FirstOrDefaultAsync(r => yeniBaslangic < r.Bitis && yeniBitis > r.Baslangic);
        }

        // UYGUN SAATLER: Hizmeti veren her hekimin o günkü çalışma aralığı 30 dakikalık adımlarla gezilir,
        // UygunMuAsync'in "uygun" dediği saatler listeye eklenir. Böylece kurallar ikinci kez yazılmaz.
        public async Task<List<UygunSaat>> UygunSaatlerAsync(int hizmetId, DateTime tarih)
        {
            var gun = tarih.DayOfWeek;
            var hekimler = await _db.Veterinerler
                .Include(v => v.MusaitlikSaatleri)
                .Where(v => v.Hizmetler.Any(h => h.Id == hizmetId))
                .OrderBy(v => v.AdSoyad)
                .ToListAsync();

            var sonuc = new List<UygunSaat>();
            foreach (var hekim in hekimler)
            {
                foreach (var aralik in hekim.MusaitlikSaatleri.Where(m => m.Gun == gun).OrderBy(m => m.Baslangic))
                {
                    // TimeOnly yerine DateTime ile geziyoruz: TimeOnly 23:30'a 30 dk eklenince 00:00'a döner, döngü bitmezdi
                    var saat = tarih.Date + aralik.Baslangic.ToTimeSpan();
                    var son = tarih.Date + aralik.Bitis.ToTimeSpan();
                    while (saat < son)
                    {
                        var kontrol = await UygunMuAsync(hekim.Id, hizmetId, saat);
                        if (kontrol.Uygun)
                            sonuc.Add(new UygunSaat(hekim.Id, hekim.AdSoyad, saat));
                        saat = saat.AddMinutes(AdimDakika);
                    }
                }
            }
            return sonuc;
        }

        // RANDEVU OLUŞTUR: önce sahiplik, sonra uygunluk kontrolü. Randevu "Bekliyor" durumunda kaydedilir;
        // Bitis ve Ucret hizmetten hesaplanır (ücret o anki fiyatın kopyasıdır, sonra fiyat değişse de bu randevu etkilenmez).
        public async Task<(bool Basarili, string Mesaj, Randevu? Randevu)> RandevuOlusturAsync(
            string kullaniciId, int hayvanId, int hizmetId, int veterinerId, DateTime baslangic)
        {
            // Formdaki hayvan id'si elle değiştirilse bile başkasının hayvanına randevu alınamaz
            var hayvan = await _db.EvcilHayvanlar
                .FirstOrDefaultAsync(h => h.Id == hayvanId && h.SahipId == kullaniciId);
            if (hayvan == null)
                return (false, "Seçilen hayvan bulunamadı.", null);

            var kontrol = await UygunMuAsync(veterinerId, hizmetId, baslangic);
            if (!kontrol.Uygun)
                return (false, kontrol.Mesaj, null);

            var hizmet = (await _db.Hizmetler.FindAsync(hizmetId))!;   // UygunMuAsync var olduğunu kontrol etti
            var randevu = new Randevu
            {
                EvcilHayvanId = hayvan.Id,
                VeterinerId = veterinerId,
                HizmetId = hizmetId,
                Baslangic = baslangic,
                Bitis = baslangic.AddMinutes(hizmet.SureDakika),
                Ucret = hizmet.Ucret,
                Durum = RandevuDurumu.Bekliyor
            };
            _db.Randevular.Add(randevu);
            await _db.SaveChangesAsync();

            return (true, $"{hayvan.Ad} için {baslangic:dd.MM.yyyy HH:mm} randevusu alındı. Hekim onayı bekleniyor.", randevu);
        }

        // Üyenin bütün randevuları (bütün hayvanları için), en yakın tarih en üstte
        public async Task<List<Randevu>> KullanicininRandevulariAsync(string kullaniciId)
        {
            return await _db.Randevular
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Veteriner)
                .Include(r => r.Hizmet)
                .Where(r => r.EvcilHayvan!.SahipId == kullaniciId)
                .OrderByDescending(r => r.Baslangic)
                .ToListAsync();
        }

        // ID DEĞİŞTİRME KORUMASI: randevunun hayvanı bu kullanıcıya ait değilse null döner → controller 404 verir
        public async Task<Randevu?> RandevuGetirAsync(int id, string kullaniciId)
        {
            return await _db.Randevular
                .Include(r => r.EvcilHayvan)
                .FirstOrDefaultAsync(r => r.Id == id && r.EvcilHayvan!.SahipId == kullaniciId);
        }

        // Üye sadece henüz onaylanmamış (Bekliyor) ve saati gelmemiş randevusunu iptal edebilir.
        // Randevu RandevuGetirAsync ile (sahiplik kontrolüyle) getirilmiş olmalı.
        public async Task<(bool Basarili, string Mesaj)> IptalEtAsync(Randevu randevu)
        {
            if (randevu.Durum != RandevuDurumu.Bekliyor)
                return (false, "Sadece onay bekleyen randevular iptal edilebilir.");
            if (randevu.Baslangic <= DateTime.Now)
                return (false, "Saati geçmiş bir randevu iptal edilemez.");

            randevu.Durum = RandevuDurumu.IptalEdildi;
            await _db.SaveChangesAsync();
            return (true, $"{randevu.Baslangic:dd.MM.yyyy HH:mm} randevusu iptal edildi.");
        }

        // Randevu formundaki hizmet listesi
        public async Task<List<Hizmet>> HizmetlerAsync()
        {
            return await _db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
        }
    }
}
