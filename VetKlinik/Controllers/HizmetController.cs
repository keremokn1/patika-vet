// Hizmetler: herkese açık liste + Admin için ekleme, düzenleme, silme (CRUD).
// Basit bir admin CRUD'u olduğu için servis yazmadan DbContext doğrudan kullanılıyor.
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers
{
    // Sınıfın tamamı Admin'e açık; sadece Liste sayfası [AllowAnonymous] ile herkese açılıyor
    [Authorize(Roles = "Admin")]
    public class HizmetController : Controller
    {
        private readonly UygulamaDbContext _db;

        public HizmetController(UygulamaDbContext db)
        {
            _db = db;
        }

        // GET: /Hizmet/Liste  → ziyaretçilerin gördüğü hizmet kartları
        [AllowAnonymous]
        public async Task<IActionResult> Liste()
        {
            var hizmetler = await _db.Hizmetler.OrderBy(h => h.Id).ToListAsync();
            return View(hizmetler);
        }

        // GET: /Hizmet  → yönetim tablosu
        public async Task<IActionResult> Index()
        {
            var hizmetler = await _db.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
            return View(hizmetler);
        }

        // GET: /Hizmet/Details/5
        public async Task<IActionResult> Details(int id)
        {
            // Include: bu hizmeti verebilen hekimleri de göstereceğiz
            var hizmet = await _db.Hizmetler
                .Include(h => h.Veterinerler)
                .FirstOrDefaultAsync(h => h.Id == id);
            if (hizmet == null) return NotFound();

            ViewBag.RandevuSayisi = await _db.Randevular.CountAsync(r => r.HizmetId == id);
            return View(hizmet);
        }

        // GET: /Hizmet/Create
        public IActionResult Create()
        {
            return View(new Hizmet { SureDakika = 30 });
        }

        // POST: /Hizmet/Create
        // [Bind]: formdan sadece bu alanlar alınır; başka alan gönderilse bile modele yazılmaz
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Ad,SureDakika,Ucret,Aciklama")] Hizmet hizmet)
        {
            if (!ModelState.IsValid) return View(hizmet);

            _db.Hizmetler.Add(hizmet);
            await _db.SaveChangesAsync();
            TempData["Mesaj"] = $"\"{hizmet.Ad}\" hizmeti eklendi.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Hizmet/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var hizmet = await _db.Hizmetler.FindAsync(id);
            if (hizmet == null) return NotFound();
            return View(hizmet);
        }

        // POST: /Hizmet/Edit/5
        // Not: ücret değişse bile eski randevular etkilenmez, çünkü randevu kendi ücret kopyasını tutar
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Ad,SureDakika,Ucret,Aciklama")] Hizmet hizmet)
        {
            if (id != hizmet.Id) return NotFound();
            if (!ModelState.IsValid) return View(hizmet);

            var varMi = await _db.Hizmetler.AnyAsync(h => h.Id == id);
            if (!varMi) return NotFound();

            _db.Hizmetler.Update(hizmet);
            await _db.SaveChangesAsync();
            TempData["Mesaj"] = $"\"{hizmet.Ad}\" hizmeti güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        // GET: /Hizmet/Delete/5  → onay sayfası
        public async Task<IActionResult> Delete(int id)
        {
            var hizmet = await _db.Hizmetler.FindAsync(id);
            if (hizmet == null) return NotFound();

            // Randevusu varsa view "silinemez" uyarısı gösterir ve Sil butonunu çıkarmaz
            ViewBag.RandevuSayisi = await _db.Randevular.CountAsync(r => r.HizmetId == id);
            return View(hizmet);
        }

        // POST: /Hizmet/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var hizmet = await _db.Hizmetler.FindAsync(id);
            if (hizmet == null) return NotFound();

            // Kontrolü burada da yapıyoruz: onay sayfası atlanıp doğrudan POST gönderilse bile korunsun.
            // (Veritabanında da Restrict ayarı var ama orada kullanıcı Türkçe mesaj yerine hata sayfası görürdü.)
            var randevusuVar = await _db.Randevular.AnyAsync(r => r.HizmetId == id);
            if (randevusuVar)
            {
                TempData["Hata"] = $"\"{hizmet.Ad}\" hizmetine bağlı randevular olduğu için silinemez. Önce bu randevuları kaldırın.";
                return RedirectToAction(nameof(Index));
            }

            _db.Hizmetler.Remove(hizmet);
            await _db.SaveChangesAsync();
            TempData["Mesaj"] = $"\"{hizmet.Ad}\" hizmeti silindi.";
            return RedirectToAction(nameof(Index));
        }
    }
}
