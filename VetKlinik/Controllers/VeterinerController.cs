// Hekimler: herkese açık "Hekimlerimiz" sayfası + Admin için ekleme, düzenleme, silme (CRUD)
// ve hekimin haftalık çalışma saatlerini (müsaitlik) ekleme / silme.
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers
{
    // Sınıfın tamamı Admin'e açık; sadece Hekimler sayfası [AllowAnonymous] ile herkese açılıyor
    [Authorize(Roles = "Admin")]
    public class VeterinerController : Controller
    {
        private readonly UygulamaDbContext _db;
        private readonly UserManager<Kullanici> _kullaniciYoneticisi;

        public VeterinerController(UygulamaDbContext db, UserManager<Kullanici> kullaniciYoneticisi)
        {
            _db = db;
            _kullaniciYoneticisi = kullaniciYoneticisi;
        }

        // GET: /Veteriner/Hekimler  → ziyaretçilerin gördüğü kemer çerçeveli hekim kartları
        [AllowAnonymous]
        public async Task<IActionResult> Hekimler()
        {
            var hekimler = await _db.Veterinerler
                .Include(v => v.Hizmetler)
                .Include(v => v.MusaitlikSaatleri)
                .OrderBy(v => v.Id)
                .ToListAsync();
            return View(hekimler);
        }

        // GET: /Veteriner  → yönetim tablosu
        public async Task<IActionResult> Index()
        {
            var hekimler = await _db.Veterinerler
                .Include(v => v.Kullanici)
                .Include(v => v.Hizmetler)
                .OrderBy(v => v.AdSoyad)
                .ToListAsync();
            return View(hekimler);
        }

        // GET: /Veteriner/Details/5  → bilgiler + müsaitlik saatleri (ekleme formu da bu sayfada)
        public async Task<IActionResult> Details(int id)
        {
            var hekim = await _db.Veterinerler
                .Include(v => v.Kullanici)
                .Include(v => v.Hizmetler)
                .Include(v => v.MusaitlikSaatleri)
                .FirstOrDefaultAsync(v => v.Id == id);
            if (hekim == null) return NotFound();
            return View(hekim);
        }

        // GET: /Veteriner/Create
        public async Task<IActionResult> Create()
        {
            var model = new VeterinerFormViewModel();
            model.TumHizmetler = await TumHizmetleriGetirAsync();
            return View(model);
        }

        // POST: /Veteriner/Create  → önce giriş hesabı açılır, sonra hekim kaydı ona bağlanır
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(VeterinerFormViewModel model)
        {
            // Şifre sadece eklemede zorunlu olduğu için bu kontrolü attribute yerine burada yapıyoruz
            if (string.IsNullOrWhiteSpace(model.Sifre))
                ModelState.AddModelError(nameof(model.Sifre), "Giriş şifresi zorunludur.");
            UzmanligiKontrolEt(model);

            Kullanici? hesap = null;
            if (ModelState.IsValid)
                hesap = await HesapAcAsync(model);

            // Hesap açılamadıysa (ör. e-posta zaten kayıtlı) hatalar ModelState'e eklendi, form geri gösterilir
            if (hesap == null)
            {
                model.TumHizmetler = await TumHizmetleriGetirAsync();
                return View(model);
            }

            var hekim = new Veteriner
            {
                AdSoyad = model.AdSoyad,
                UzmanlikAlani = model.UzmanlikAlani,
                KullaniciId = hesap.Id,
                Hizmetler = await SecilenHizmetleriGetirAsync(model.SecilenHizmetIdleri)
            };
            _db.Veterinerler.Add(hekim);
            await _db.SaveChangesAsync();

            TempData["Mesaj"] = $"{hekim.AdSoyad} eklendi. Şimdi çalışma saatlerini girebilirsiniz.";
            return RedirectToAction(nameof(Details), new { id = hekim.Id });
        }

        // GET: /Veteriner/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var hekim = await _db.Veterinerler
                .Include(v => v.Kullanici)
                .Include(v => v.Hizmetler)
                .FirstOrDefaultAsync(v => v.Id == id);
            if (hekim == null) return NotFound();

            var model = new VeterinerFormViewModel
            {
                Id = hekim.Id,
                AdSoyad = hekim.AdSoyad,
                UzmanlikAlani = hekim.UzmanlikAlani,
                Email = hekim.Kullanici?.Email ?? "",
                SecilenHizmetIdleri = hekim.Hizmetler.Select(h => h.Id).ToList(),
                TumHizmetler = await TumHizmetleriGetirAsync()
            };
            return View(model);
        }

        // POST: /Veteriner/Edit/5  → ad, uzmanlık ve hizmetler güncellenir (e-posta ve şifre değişmez)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, VeterinerFormViewModel model)
        {
            if (id != model.Id) return NotFound();
            UzmanligiKontrolEt(model);
            if (!ModelState.IsValid)
            {
                model.TumHizmetler = await TumHizmetleriGetirAsync();
                return View(model);
            }

            var hekim = await _db.Veterinerler
                .Include(v => v.Kullanici)
                .Include(v => v.Hizmetler)
                .FirstOrDefaultAsync(v => v.Id == id);
            if (hekim == null) return NotFound();

            hekim.AdSoyad = model.AdSoyad;
            hekim.UzmanlikAlani = model.UzmanlikAlani;
            // Çoka-çok listeyi baştan kuruyoruz: EF Core ara tablodaki eski satırları silip yenilerini ekler
            hekim.Hizmetler.Clear();
            hekim.Hizmetler.AddRange(await SecilenHizmetleriGetirAsync(model.SecilenHizmetIdleri));
            // Menüde doğru isim görünsün diye giriş hesabındaki ad soyadı da güncelliyoruz
            if (hekim.Kullanici != null) hekim.Kullanici.AdSoyad = model.AdSoyad;

            await _db.SaveChangesAsync();
            TempData["Mesaj"] = $"{hekim.AdSoyad} güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Veteriner/Delete/5  → onay sayfası
        public async Task<IActionResult> Delete(int id)
        {
            var hekim = await _db.Veterinerler.FindAsync(id);
            if (hekim == null) return NotFound();

            // Randevusu varsa view "silinemez" uyarısı gösterir ve Sil butonunu çıkarmaz
            ViewBag.RandevuSayisi = await _db.Randevular.CountAsync(r => r.VeterinerId == id);
            return View(hekim);
        }

        // POST: /Veteriner/Delete/5  → hekim kaydı ve giriş hesabı silinir (müsaitlik saatleri de onunla gider)
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var hekim = await _db.Veterinerler.FindAsync(id);
            if (hekim == null) return NotFound();

            // Onay sayfası atlanıp doğrudan POST gönderilse bile geçmiş randevular korunsun
            var randevusuVar = await _db.Randevular.AnyAsync(r => r.VeterinerId == id);
            if (randevusuVar)
            {
                TempData["Hata"] = $"{hekim.AdSoyad} adına kayıtlı randevular olduğu için silinemez.";
                return RedirectToAction(nameof(Index));
            }

            _db.Veterinerler.Remove(hekim);
            await _db.SaveChangesAsync();

            // Hekim gidince giriş hesabı da açık kalmasın
            if (hekim.KullaniciId != null)
            {
                var hesap = await _kullaniciYoneticisi.FindByIdAsync(hekim.KullaniciId);
                if (hesap != null) await _kullaniciYoneticisi.DeleteAsync(hesap);
            }

            TempData["Mesaj"] = $"{hekim.AdSoyad} silindi.";
            return RedirectToAction(nameof(Index));
        }

        // POST: /Veteriner/MusaitlikEkle  → detay sayfasındaki küçük formdan gelir
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MusaitlikEkle([Bind("VeterinerId,Gun,Baslangic,Bitis")] MusaitlikSaati saat)
        {
            var hekimVarMi = await _db.Veterinerler.AnyAsync(v => v.Id == saat.VeterinerId);
            if (!hekimVarMi) return NotFound();

            // Sunucu tarafı kontrol: tarayıcıdaki form atlatılsa bile ters aralık kaydedilmesin.
            // Eşitliği de engelliyoruz, çünkü 10:00-10:00 aralığına hiçbir randevu sığmaz.
            if (saat.Bitis <= saat.Baslangic)
            {
                TempData["Hata"] = "Bitiş saati başlangıç saatinden sonra olmalıdır.";
                return RedirectToAction(nameof(Details), new { id = saat.VeterinerId });
            }

            // Aynı gün için üst üste binen iki aralık olmasın; yoksa randevu formunda aynı saat iki kez listelenir.
            // Randevu çakışmasındaki formülün aynısı: yeniBaslangic < eskiBitis && yeniBitis > eskiBaslangic
            var oGunkuAraliklar = await _db.MusaitlikSaatleri
                .Where(m => m.VeterinerId == saat.VeterinerId && m.Gun == saat.Gun)
                .ToListAsync();
            var cakisan = oGunkuAraliklar.FirstOrDefault(m => saat.Baslangic < m.Bitis && saat.Bitis > m.Baslangic);
            if (cakisan != null)
            {
                TempData["Hata"] = $"{saat.GunAdi} günü {cakisan.Baslangic:HH\\:mm}-{cakisan.Bitis:HH\\:mm} aralığıyla çakışıyor. Önce o aralığı silin.";
                return RedirectToAction(nameof(Details), new { id = saat.VeterinerId });
            }

            _db.MusaitlikSaatleri.Add(saat);
            await _db.SaveChangesAsync();
            TempData["Mesaj"] = $"{saat.GunAdi} {saat.Baslangic:HH\\:mm}-{saat.Bitis:HH\\:mm} çalışma saati eklendi.";
            return RedirectToAction(nameof(Details), new { id = saat.VeterinerId });
        }

        // POST: /Veteriner/MusaitlikSil/7
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MusaitlikSil(int id)
        {
            var saat = await _db.MusaitlikSaatleri.FindAsync(id);
            if (saat == null) return NotFound();

            _db.MusaitlikSaatleri.Remove(saat);
            await _db.SaveChangesAsync();
            TempData["Mesaj"] = "Çalışma saati silindi.";
            return RedirectToAction(nameof(Details), new { id = saat.VeterinerId });
        }

        // ----- Yardımcı metotlar -----

        // Checkbox listesini çizmek için
        private async Task<List<Hizmet>> TumHizmetleriGetirAsync()
        {
            return await _db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
        }

        // Formdan gelen id'lere karşılık gelen hizmet kayıtları
        private async Task<List<Hizmet>> SecilenHizmetleriGetirAsync(List<int> idler)
        {
            return await _db.Hizmetler.Where(h => idler.Contains(h.Id)).ToListAsync();
        }

        // Açılır liste atlatılıp listede olmayan bir uzmanlık gönderilirse reddet
        private void UzmanligiKontrolEt(VeterinerFormViewModel model)
        {
            if (!VeterinerFormViewModel.UzmanlikAlanlari.Contains(model.UzmanlikAlani))
                ModelState.AddModelError(nameof(model.UzmanlikAlani), "Listeden bir uzmanlık alanı seçin.");
        }

        // Hekim için "Veteriner" rollü giriş hesabı açar. Açamazsa nedenini ModelState'e yazar ve null döner.
        private async Task<Kullanici?> HesapAcAsync(VeterinerFormViewModel model)
        {
            var hesap = new Kullanici
            {
                UserName = model.Email,
                Email = model.Email,
                AdSoyad = model.AdSoyad,
                EmailConfirmed = true
            };

            var sonuc = await _kullaniciYoneticisi.CreateAsync(hesap, model.Sifre!);
            if (!sonuc.Succeeded)
            {
                ModelState.AddModelError(nameof(model.Email), "Bu e-posta ile hesap açılamadı. Adres başka bir hesapta kullanılıyor olabilir.");
                return null;
            }

            await _kullaniciYoneticisi.AddToRoleAsync(hesap, "Veteriner");
            return hesap;
        }
    }
}
