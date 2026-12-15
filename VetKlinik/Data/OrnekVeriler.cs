// Sunumda denemek için örnek üyeler, hayvanlar, aşılar ve randevular ekler (SeedData çağırır).
// Bütün tarihler veritabanının oluşturulduğu güne GÖRE hesaplanır ("bugünden 2 gün sonra" gibi):
// veritabanı hangi gün sıfırlanırsa sıfırlansın "yaklaşan aşı", "onay bekleyen randevu" örnekleri hep güncel olur.
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data
{
    public static class OrnekVeriler
    {
        // Seed'deki hekimlerin çalışma günleri (randevular bu günlere denk gelmeli)
        private static readonly DayOfWeek[] HaftaIci =
            { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday };
        private static readonly DayOfWeek[] SaliPersembe = { DayOfWeek.Tuesday, DayOfWeek.Thursday };

        public static async Task OlusturAsync(UygulamaDbContext db, UserManager<Kullanici> kullaniciYoneticisi)
        {
            // Örnek üye zaten varsa veriler daha önce eklenmiştir; ikinci kez eklemeyelim
            if (await kullaniciYoneticisi.FindByEmailAsync("zeynep@ornek.com") != null) return;

            var zeynep = await SeedData.HesapOlusturAsync(kullaniciYoneticisi, "zeynep@ornek.com", "Zeynep Yılmaz", "Uye");
            var can = await SeedData.HesapOlusturAsync(kullaniciYoneticisi, "can@ornek.com", "Can Öztürk", "Uye");

            // Fotoğraflar sitenin kendi /img/ klasöründen (uploads klasörü git'e girmediği için)
            var pamuk = Hayvan("Pamuk", "Kedi", "Tekir", 3, 4.2m, "/img/kedi.jpg", zeynep.Id);
            var limon = Hayvan("Limon", "Kuş", "Muhabbet kuşu", 1, 0.06m, null, zeynep.Id);
            var karamel = Hayvan("Karamel", "Köpek", "Golden Retriever", 5, 28.5m, "/img/kopek-sari.jpg", can.Id);
            var zeytin = Hayvan("Zeytin", "Köpek", "Kangal", 2, 41m, "/img/manzara-kopek.jpg", can.Id);

            // Aşılar: geçmiş, yaklaşan ve gecikmiş örnekleri olsun ki zaman çizgisindeki üç renk de görünsün
            pamuk.AsiKayitlari.Add(Asi("Karma", 11, 6));        // 6 gün sonra → yaklaşan
            pamuk.AsiKayitlari.Add(Asi("Kuduz", 14, -60));      // 60 gün önceydi → gecikmiş
            pamuk.AsiKayitlari.Add(Asi("İç parazit", 1, 60));
            karamel.AsiKayitlari.Add(Asi("Kuduz", 10, 60));
            karamel.AsiKayitlari.Add(Asi("Karma", 13, -30));    // gecikmiş
            zeytin.AsiKayitlari.Add(Asi("Karma", 1, 330));
            zeytin.AsiKayitlari.Add(Asi("Kuduz", 1, 335));

            db.EvcilHayvanlar.AddRange(pamuk, limon, karamel, zeytin);
            await db.SaveChangesAsync();   // randevular hayvan Id'lerini kullanacak

            await RandevulariEkleAsync(db, pamuk, limon, karamel, zeytin);
        }

        private static EvcilHayvan Hayvan(string ad, string tur, string irk, int yas, decimal kilo, string? foto, string sahipId)
        {
            return new EvcilHayvan
            {
                Ad = ad, Tur = tur, Irk = irk, Kilo = kilo, FotografYolu = foto, SahipId = sahipId,
                DogumTarihi = DateTime.Today.AddYears(-yas).AddMonths(-2)
            };
        }

        // kacAyOnce: aşı ne zaman yapıldı. sonrakiDozGun: sonraki doz bugünden kaç gün sonra (eksi = geçmiş, gecikmiş).
        private static AsiKaydi Asi(string ad, int kacAyOnce, int sonrakiDozGun)
        {
            return new AsiKaydi
            {
                AsiAdi = ad,
                YapilmaTarihi = DateTime.Today.AddMonths(-kacAyOnce),
                SonrakiDozTarihi = DateTime.Today.AddDays(sonrakiDozGun)
            };
        }

        private static async Task RandevulariEkleAsync(UygulamaDbContext db,
            EvcilHayvan pamuk, EvcilHayvan limon, EvcilHayvan karamel, EvcilHayvan zeytin)
        {
            var hekim = await db.Veterinerler.ToDictionaryAsync(v => v.AdSoyad);
            var hizmet = await db.Hizmetler.ToDictionaryAsync(h => h.Ad);
            if (!hekim.ContainsKey("Dr. Ayşe Demir") || !hekim.ContainsKey("Dr. Emre Arslan")) return;   // seed hekimleri silinmişse ekleme

            var ayse = hekim["Dr. Ayşe Demir"];
            var mehmet = hekim["Dr. Mehmet Kaya"];
            var emre = hekim["Dr. Emre Arslan"];

            // Geçmiş: tamamlanmış (rapordaki ciro için), not bekleyen, reddedilmiş, iptal edilmiş
            db.Randevular.AddRange(
                Randevu(pamuk, ayse, hizmet["Aşı Uygulaması"], CalisilanGun(-30, HaftaIci), 9, RandevuDurumu.Tamamlandi, "Karma aşısı yapıldı. Genel durumu iyi."),
                Randevu(karamel, mehmet, hizmet["Diş Taşı Temizliği"], CalisilanGun(-20, HaftaIci), 11, RandevuDurumu.Tamamlandi, "Diş taşları temizlendi, 6 ay sonra kontrol."),
                Randevu(zeytin, ayse, hizmet["Genel Muayene"], CalisilanGun(-20, HaftaIci), 14, RandevuDurumu.Tamamlandi, "Sağlıklı. Kilo takibi önerildi."),
                Randevu(limon, emre, hizmet["Egzotik Hayvan Muayenesi"], CalisilanGun(-10, SaliPersembe), 11, RandevuDurumu.Tamamlandi, "Tüy dökümü mevsimsel, vitamin önerildi."),
                Randevu(zeytin, mehmet, hizmet["Genel Muayene"], CalisilanGun(-7, HaftaIci), 14, RandevuDurumu.Reddedildi),
                Randevu(pamuk, ayse, hizmet["Genel Muayene"], CalisilanGun(-5, HaftaIci), 11, RandevuDurumu.IptalEdildi),
                Randevu(karamel, ayse, hizmet["Dermatoloji Muayenesi"], CalisilanGun(-3, HaftaIci), 10, RandevuDurumu.Onaylandi));   // hekim "Tamamla" diyebilir

            // Gelecek: onay bekleyenler (sunumda Onayla/Reddet denemek için) ve onaylanmış bir randevu
            db.Randevular.AddRange(
                Randevu(pamuk, ayse, hizmet["Genel Muayene"], CalisilanGun(1, HaftaIci), 10, RandevuDurumu.Bekliyor),
                Randevu(karamel, mehmet, hizmet["Kısırlaştırma"], CalisilanGun(2, HaftaIci), 13, RandevuDurumu.Bekliyor),
                Randevu(limon, emre, hizmet["Egzotik Hayvan Muayenesi"], CalisilanGun(1, SaliPersembe), 11, RandevuDurumu.Bekliyor),
                Randevu(zeytin, ayse, hizmet["Aşı Uygulaması"], CalisilanGun(3, HaftaIci), 15, RandevuDurumu.Onaylandi));

            await db.SaveChangesAsync();
        }

        // Bugünden gunSonra kadar ileri (eksiyse geri) gider; hekimin çalışmadığı bir güne denk gelirse
        // aynı yönde bir sonraki çalışma gününe kayar (ör. Cumartesi → Pazartesi). Hafta sonuna randevu düşmesin.
        private static DateTime CalisilanGun(int gunSonra, DayOfWeek[] calismaGunleri)
        {
            var gun = DateTime.Today.AddDays(gunSonra);
            int yon = gunSonra < 0 ? -1 : 1;
            while (!calismaGunleri.Contains(gun.DayOfWeek))
                gun = gun.AddDays(yon);
            return gun;
        }

        // Randevu servisindeki gibi: bitiş = başlangıç + hizmet süresi, ücret = hizmetin o anki ücreti
        private static Randevu Randevu(EvcilHayvan hayvan, Veteriner hekim, Hizmet hizmet, DateTime gun, int saat,
            RandevuDurumu durum, string? muayeneNotu = null)
        {
            var baslangic = gun.AddHours(saat);
            return new Randevu
            {
                EvcilHayvanId = hayvan.Id, VeterinerId = hekim.Id, HizmetId = hizmet.Id,
                Baslangic = baslangic, Bitis = baslangic.AddMinutes(hizmet.SureDakika),
                Ucret = hizmet.Ucret, Durum = durum, MuayeneNotu = muayeneNotu
            };
        }
    }
}
