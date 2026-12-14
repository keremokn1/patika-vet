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
        // evcilHayvanId isteğe bağlı: boş saat listesinde henüz hayvan seçilmemiş olabilir, o zaman 5. kural atlanır.
        // Randevu oluşturulurken (MVC, API, MCP hepsi RandevuOlusturAsync'i çağırır) hayvan her zaman verilir.
        public async Task<(bool Uygun, string Mesaj)> UygunMuAsync(int veterinerId, int hizmetId, DateTime baslangic,
            int? evcilHayvanId = null)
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

            // Kural 5: Aynı hayvanın o saatte (başka bir hekimde) randevusu var mı? Bir hayvan aynı anda iki yerde olamaz.
            if (evcilHayvanId != null)
            {
                var hayvaninRandevusu = await HayvaninCakisanRandevusuAsync(evcilHayvanId.Value, baslangic, bitis);
                if (hayvaninRandevusu != null)
                    return (false, $"{hayvaninRandevusu.EvcilHayvan!.Ad}'in bu saatte başka bir randevusu var.");
            }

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

        // Kural 5'in ayrıntısı: Kural 3'teki ÇAKIŞMA FORMÜLÜNÜN AYNISI, bu sefer hekime göre değil hayvana göre.
        //   yeniBaslangic < eskiBitis  &&  yeniBitis > eskiBaslangic
        // Reddedilen ve iptal edilen randevular yine hesaba katılmaz.
        private async Task<Randevu?> HayvaninCakisanRandevusuAsync(int evcilHayvanId, DateTime yeniBaslangic, DateTime yeniBitis)
        {
            return await _db.Randevular
                .Include(r => r.EvcilHayvan)   // mesajda hayvanın adı gerekiyor
                .Where(r => r.EvcilHayvanId == evcilHayvanId
                    && r.Durum != RandevuDurumu.Reddedildi
                    && r.Durum != RandevuDurumu.IptalEdildi)
                .FirstOrDefaultAsync(r => yeniBaslangic < r.Bitis && yeniBitis > r.Baslangic);
        }

        // UYGUN SAATLER: Hizmeti veren her hekimin o günkü çalışma aralığı 30 dakikalık adımlarla gezilir,
        // UygunMuAsync'in "uygun" dediği saatler listeye eklenir. Böylece kurallar ikinci kez yazılmaz.
        // evcilHayvanId verilirse hayvanın başka randevusu olan saatler de (kural 5) listeye girmez.
        // Hayvanın sahiplik kontrolü çağıran tarafta yapılmış olmalı.
        public async Task<List<UygunSaat>> UygunSaatlerAsync(int hizmetId, DateTime tarih, int? evcilHayvanId = null)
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
                        var kontrol = await UygunMuAsync(hekim.Id, hizmetId, saat, evcilHayvanId);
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

            var kontrol = await UygunMuAsync(veterinerId, hizmetId, baslangic, hayvan.Id);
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

        // ===== HEKİM / ADMİN TARAFI (onay, red, muayene notu) =====

        // ERİŞİM KURALI: Admin bütün randevuları, Veteriner sadece kendisine alınmış randevuları görür.
        // Bütün yönetim sorguları buradan başladığı için hekim, adres çubuğuna başka hekimin randevu id'sini
        // yazsa bile kayıt bulunmaz (null → 404). Böylece başkasının randevusunu onaylayamaz.
        private IQueryable<Randevu> ErisilebilirRandevular(string kullaniciId, string rol)
        {
            var sorgu = _db.Randevular
                .Include(r => r.EvcilHayvan).ThenInclude(h => h!.Sahip)   // hekim, hayvanın sahibini de görsün
                .Include(r => r.Veteriner)
                .Include(r => r.Hizmet)
                .AsQueryable();

            if (rol == "Admin")
                return sorgu;

            return sorgu.Where(r => r.Veteriner!.KullaniciId == kullaniciId);
        }

        // Onay bekleyen randevular (en yakın tarih üstte)
        public async Task<List<Randevu>> BekleyenlerAsync(string kullaniciId, string rol)
        {
            return await ErisilebilirRandevular(kullaniciId, rol)
                .Where(r => r.Durum == RandevuDurumu.Bekliyor)
                .OrderBy(r => r.Baslangic)
                .ToListAsync();
        }

        // Tüm randevular (en yeni tarih üstte). durum verilirse sadece o durumdakiler; null ise hepsi.
        // ErisilebilirRandevular'dan başladığı için hekim çağırsa yine sadece kendi randevularını alır.
        public async Task<List<Randevu>> TumRandevularAsync(string kullaniciId, string rol, RandevuDurumu? durum)
        {
            var sorgu = ErisilebilirRandevular(kullaniciId, rol);
            if (durum != null)
                sorgu = sorgu.Where(r => r.Durum == durum);

            return await sorgu.OrderByDescending(r => r.Baslangic).ToListAsync();
        }

        // Onaylanmış, saati gelmiş ama henüz muayene notu girilmemiş randevular
        public async Task<List<Randevu>> NotBekleyenlerAsync(string kullaniciId, string rol)
        {
            var simdi = DateTime.Now;
            return await ErisilebilirRandevular(kullaniciId, rol)
                .Where(r => r.Durum == RandevuDurumu.Onaylandi && r.Baslangic <= simdi)
                .OrderBy(r => r.Baslangic)
                .ToListAsync();
        }

        // "Bugünkü randevularım": bugün 00:00 ile yarın 00:00 arası; reddedilen ve iptal edilenler gösterilmez
        public async Task<List<Randevu>> BugunkulerAsync(string kullaniciId, string rol)
        {
            var bugun = DateTime.Today;
            var yarin = bugun.AddDays(1);
            return await ErisilebilirRandevular(kullaniciId, rol)
                .Where(r => r.Baslangic >= bugun && r.Baslangic < yarin)
                .Where(r => r.Durum != RandevuDurumu.Reddedildi && r.Durum != RandevuDurumu.IptalEdildi)
                .OrderBy(r => r.Baslangic)
                .ToListAsync();
        }

        // ID DEĞİŞTİRME KORUMASI (hekim/admin için): erişemediği randevuysa null döner → controller 404 verir
        public async Task<Randevu?> YonetimRandevuGetirAsync(int id, string kullaniciId, string rol)
        {
            return await ErisilebilirRandevular(kullaniciId, rol)
                .FirstOrDefaultAsync(r => r.Id == id);
        }

        // Sadece "Bekliyor" durumundaki randevu onaylanır veya reddedilir.
        // Randevu YonetimRandevuGetirAsync ile (erişim kontrolüyle) getirilmiş olmalı.
        public async Task<(bool Basarili, string Mesaj)> OnaylaAsync(Randevu randevu)
        {
            if (randevu.Durum != RandevuDurumu.Bekliyor)
                return (false, "Sadece onay bekleyen randevular onaylanabilir.");
            // Butonu gizlemek yetmez: eski bir sayfadan veya elle gönderilen POST da burada durur
            if (!OnaylanabilirMi(randevu))
                return (false, "Saati geçmiş bir randevu onaylanamaz. Reddedebilirsiniz.");

            randevu.Durum = RandevuDurumu.Onaylandi;
            await _db.SaveChangesAsync();
            return (true, $"{randevu.EvcilHayvan?.Ad} – {randevu.Baslangic:dd.MM.yyyy HH:mm} randevusu onaylandı.");
        }

        public async Task<(bool Basarili, string Mesaj)> ReddetAsync(Randevu randevu)
        {
            if (randevu.Durum != RandevuDurumu.Bekliyor)
                return (false, "Sadece onay bekleyen randevular reddedilebilir.");

            // Reddedilen randevu çakışma kontrolüne girmez, o saat tekrar boşalır (bkz. CakisanRandevuAsync)
            randevu.Durum = RandevuDurumu.Reddedildi;
            await _db.SaveChangesAsync();
            return (true, $"{randevu.EvcilHayvan?.Ad} – {randevu.Baslangic:dd.MM.yyyy HH:mm} randevusu reddedildi.");
        }

        // Muayene yapıldıktan sonra: onaylanmış ve saati gelmiş randevu "Tamamlandı" olur, muayene notu kaydedilir
        public async Task<(bool Basarili, string Mesaj)> TamamlaAsync(Randevu randevu, string muayeneNotu)
        {
            if (!TamamlanabilirMi(randevu))
                return (false, "Sadece onaylanmış ve saati gelmiş randevular tamamlanabilir.");

            randevu.Durum = RandevuDurumu.Tamamlandi;
            randevu.MuayeneNotu = muayeneNotu.Trim();
            await _db.SaveChangesAsync();
            return (true, $"{randevu.EvcilHayvan?.Ad} muayenesi tamamlandı, not kaydedildi.");
        }

        // Onay butonu da (view) servis de aynı şartı kullanır: bekliyor ve saati henüz gelmemiş
        public static bool OnaylanabilirMi(Randevu randevu)
        {
            return randevu.Durum == RandevuDurumu.Bekliyor && randevu.Baslangic > DateTime.Now;
        }

        // Hem servis hem view aynı şartı kullansın diye ayrı metot (view'da buton sadece bu true ise çıkar)
        public static bool TamamlanabilirMi(Randevu randevu)
        {
            return randevu.Durum == RandevuDurumu.Onaylandi && randevu.Baslangic <= DateTime.Now;
        }

        // Randevu formundaki hizmet listesi
        public async Task<List<Hizmet>> HizmetlerAsync()
        {
            return await _db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
        }
    }
}
