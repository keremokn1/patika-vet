// Uygulama ilk açıldığında gereken başlangıç verilerini oluşturur:
// roller, admin hesabı, klinik bilgisi, örnek hizmetler ve örnek veterinerler.
// Sunumda denemek için örnek üyeler/hayvanlar/randevular ayrı dosyada: Data/OrnekVeriler.cs
// Her metot önce "zaten var mı?" diye bakar; böylece uygulama her açıldığında tekrar eklemez.
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data
{
    public static class SeedData
    {
        // Ödevde istenen admin bilgileri
        private const string AdminEmail = "b251210354@sakarya.edu.tr";
        // Admin önceden bu adresle oluşturulmuştu; eski veritabanlarında hesap bu adresle duruyor
        private const string EskiAdminEmail = "b251210354@gmail.com";
        private const string VarsayilanSifre = "sau";

        public static async Task VerileriOlusturAsync(IServiceProvider servisler)
        {
            var db = servisler.GetRequiredService<UygulamaDbContext>();
            var kullaniciYoneticisi = servisler.GetRequiredService<UserManager<Kullanici>>();
            var rolYoneticisi = servisler.GetRequiredService<RoleManager<IdentityRole>>();

            // Bekleyen migration varsa uygular; veritabanı dosyası yoksa oluşturur
            await db.Database.MigrateAsync();

            await RolleriOlusturAsync(rolYoneticisi);
            await AdminAdresiniGuncelleAsync(kullaniciYoneticisi);   // HesapOlusturAsync'ten ÖNCE: yoksa ikinci bir admin açılırdı
            await HesapOlusturAsync(kullaniciYoneticisi, AdminEmail, "Site Yöneticisi", "Admin");
            await KlinigiOlusturAsync(db);
            await HizmetleriOlusturAsync(db);
            await VeterinerleriOlusturAsync(db, kullaniciYoneticisi);
            await OrnekVeriler.OlusturAsync(db, kullaniciYoneticisi);
        }

        private static async Task RolleriOlusturAsync(RoleManager<IdentityRole> rolYoneticisi)
        {
            string[] roller = { "Admin", "Veteriner", "Uye" };
            foreach (var rol in roller)
            {
                if (!await rolYoneticisi.RoleExistsAsync(rol))
                {
                    await rolYoneticisi.CreateAsync(new IdentityRole(rol));
                }
            }
        }

        // Veritabanında eski adresli admin varsa e-postasını ve kullanıcı adını yeni adrese çevirir.
        // Yeni hesap açmak yerine güncelliyoruz: şifre ("sau"), rol ve hesabın Id'si aynen kalır.
        private static async Task AdminAdresiniGuncelleAsync(UserManager<Kullanici> kullaniciYoneticisi)
        {
            if (await kullaniciYoneticisi.FindByEmailAsync(AdminEmail) != null) return;   // zaten güncel

            var eskiAdmin = await kullaniciYoneticisi.FindByEmailAsync(EskiAdminEmail);
            if (eskiAdmin == null) return;   // yeni veritabanı: admin birazdan yeni adresle oluşturulacak

            // Set...Async metotları büyük harfli arama sütunlarını (NormalizedEmail, NormalizedUserName) da günceller
            await kullaniciYoneticisi.SetEmailAsync(eskiAdmin, AdminEmail);
            await kullaniciYoneticisi.SetUserNameAsync(eskiAdmin, AdminEmail);
            eskiAdmin.EmailConfirmed = true;   // SetEmailAsync onayı sıfırlar; seed hesabı onaylı kalsın
            await kullaniciYoneticisi.UpdateAsync(eskiAdmin);
        }

        // Hesap yoksa oluşturur ve role ekler; varsa mevcut hesabı döndürür.
        // internal: OrnekVeriler de örnek üyeleri bununla açıyor (aynı projenin içinden erişilebilir).
        internal static async Task<Kullanici> HesapOlusturAsync(UserManager<Kullanici> kullaniciYoneticisi,
            string email, string adSoyad, string rol)
        {
            var kullanici = await kullaniciYoneticisi.FindByEmailAsync(email);
            if (kullanici != null) return kullanici;

            kullanici = new Kullanici { UserName = email, Email = email, AdSoyad = adSoyad, EmailConfirmed = true };
            var sonuc = await kullaniciYoneticisi.CreateAsync(kullanici, VarsayilanSifre);
            if (!sonuc.Succeeded)
            {
                // Başlangıç verisi oluşmazsa uygulama yanlış çalışır; hatayı hemen görelim
                var hatalar = string.Join(", ", sonuc.Errors.Select(e => e.Description));
                throw new Exception($"{email} hesabı oluşturulamadı: {hatalar}");
            }

            await kullaniciYoneticisi.AddToRoleAsync(kullanici, rol);
            return kullanici;
        }

        private static async Task KlinigiOlusturAsync(UygulamaDbContext db)
        {
            if (await db.Klinikler.AnyAsync()) return;

            db.Klinikler.Add(new Klinik
            {
                Ad = "Patika Veteriner Kliniği",
                Adres = "Esentepe Mah. Üniversite Cad. No: 12, Serdivan / Sakarya",
                Telefon = "0264 555 12 34",
                AcilisSaati = new TimeOnly(9, 0),
                KapanisSaati = new TimeOnly(19, 0)
            });
            await db.SaveChangesAsync();
        }

        private static async Task HizmetleriOlusturAsync(UygulamaDbContext db)
        {
            if (await db.Hizmetler.AnyAsync()) return;

            db.Hizmetler.AddRange(
                new Hizmet { Ad = "Genel Muayene", SureDakika = 30, Ucret = 500, Aciklama = "Genel sağlık kontrolü ve fiziksel muayene." },
                new Hizmet { Ad = "Aşı Uygulaması", SureDakika = 30, Ucret = 350, Aciklama = "Karma, kuduz ve diğer rutin aşılar." },
                new Hizmet { Ad = "Kısırlaştırma", SureDakika = 120, Ucret = 3500, Aciklama = "Kedi ve köpekler için kısırlaştırma operasyonu." },
                new Hizmet { Ad = "Diş Taşı Temizliği", SureDakika = 60, Ucret = 1500, Aciklama = "Ultrasonik diş taşı temizliği." },
                new Hizmet { Ad = "Dermatoloji Muayenesi", SureDakika = 45, Ucret = 750, Aciklama = "Deri ve tüy problemlerinin incelenmesi." },
                new Hizmet { Ad = "Egzotik Hayvan Muayenesi", SureDakika = 45, Ucret = 800, Aciklama = "Kuş, sürüngen ve kemirgenler için muayene." }
            );
            await db.SaveChangesAsync();
        }

        private static async Task VeterinerleriOlusturAsync(UygulamaDbContext db, UserManager<Kullanici> kullaniciYoneticisi)
        {
            if (await db.Veterinerler.AnyAsync()) return;

            var haftaIci = new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday };
            var saliPersembeCumartesi = new[] { DayOfWeek.Tuesday, DayOfWeek.Thursday, DayOfWeek.Saturday };

            await VeterinerEkleAsync(db, kullaniciYoneticisi, "Dr. Ayşe Demir", "ayse.demir@patikavet.com", "Küçük Hayvan",
                new[] { "Genel Muayene", "Aşı Uygulaması", "Dermatoloji Muayenesi" }, haftaIci, 9, 17);

            await VeterinerEkleAsync(db, kullaniciYoneticisi, "Dr. Mehmet Kaya", "mehmet.kaya@patikavet.com", "Cerrahi",
                new[] { "Genel Muayene", "Kısırlaştırma", "Diş Taşı Temizliği" }, haftaIci, 10, 18);

            await VeterinerEkleAsync(db, kullaniciYoneticisi, "Dr. Emre Arslan", "emre.arslan@patikavet.com", "Egzotik Hayvan",
                new[] { "Egzotik Hayvan Muayenesi", "Aşı Uygulaması" }, saliPersembeCumartesi, 10, 16);
        }

        // Tek bir hekimi; giriş hesabı, verdiği hizmetler ve çalışma saatleriyle birlikte ekler.
        private static async Task VeterinerEkleAsync(UygulamaDbContext db, UserManager<Kullanici> kullaniciYoneticisi,
            string adSoyad, string email, string uzmanlik, string[] hizmetAdlari, DayOfWeek[] gunler, int basSaat, int bitSaat)
        {
            var hesap = await HesapOlusturAsync(kullaniciYoneticisi, email, adSoyad, "Veteriner");
            var hizmetler = await db.Hizmetler.Where(h => hizmetAdlari.Contains(h.Ad)).ToListAsync();

            var veteriner = new Veteriner
            {
                AdSoyad = adSoyad,
                UzmanlikAlani = uzmanlik,
                KullaniciId = hesap.Id,
                Hizmetler = hizmetler
            };

            foreach (var gun in gunler)
            {
                veteriner.MusaitlikSaatleri.Add(new MusaitlikSaati
                {
                    Gun = gun,
                    Baslangic = new TimeOnly(basSaat, 0),
                    Bitis = new TimeOnly(bitSaat, 0)
                });
            }

            db.Veterinerler.Add(veteriner);
            await db.SaveChangesAsync();
        }
    }
}
