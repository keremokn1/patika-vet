// Hekim ve Admin için randevu yönetimi: onay bekleyenler, onayla / reddet, bugünkü randevular, muayene notu.
// "Kim hangi randevuyu görebilir" kuralı RandevuService içinde: Admin hepsini, Veteriner sadece kendisininkileri.
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers
{
    [Authorize(Roles = "Admin,Veteriner")]
    public class RandevuYonetimController : Controller
    {
        private readonly RandevuService _randevuServisi;
        private readonly UserManager<Kullanici> _kullaniciYoneticisi;

        public RandevuYonetimController(RandevuService randevuServisi, UserManager<Kullanici> kullaniciYoneticisi)
        {
            _randevuServisi = randevuServisi;
            _kullaniciYoneticisi = kullaniciYoneticisi;
        }

        private string KullaniciId => _kullaniciYoneticisi.GetUserId(User)!;

        // Bu controller'a sadece Admin ve Veteriner girebildiği için iki ihtimal var
        private string Rol => User.IsInRole("Admin") ? "Admin" : "Veteriner";

        // GET: /RandevuYonetim  → onay bekleyenler + muayene notu bekleyenler
        public async Task<IActionResult> Index()
        {
            ViewBag.NotBekleyenler = await _randevuServisi.NotBekleyenlerAsync(KullaniciId, Rol);
            var bekleyenler = await _randevuServisi.BekleyenlerAsync(KullaniciId, Rol);
            return View(bekleyenler);
        }

        // GET: /RandevuYonetim/Bugun  → bugünkü randevularım
        public async Task<IActionResult> Bugun()
        {
            var randevular = await _randevuServisi.BugunkulerAsync(KullaniciId, Rol);
            return View(randevular);
        }

        // POST: /RandevuYonetim/Onayla/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Onayla(int id, string? donus)
        {
            var randevu = await _randevuServisi.YonetimRandevuGetirAsync(id, KullaniciId, Rol);
            if (randevu == null) return NotFound();   // başka hekimin randevusu da buraya düşer

            var sonuc = await _randevuServisi.OnaylaAsync(randevu);
            TempData[sonuc.Basarili ? "Mesaj" : "Hata"] = sonuc.Mesaj;
            return Geri(donus);
        }

        // POST: /RandevuYonetim/Reddet/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Reddet(int id, string? donus)
        {
            var randevu = await _randevuServisi.YonetimRandevuGetirAsync(id, KullaniciId, Rol);
            if (randevu == null) return NotFound();

            var sonuc = await _randevuServisi.ReddetAsync(randevu);
            TempData[sonuc.Basarili ? "Mesaj" : "Hata"] = sonuc.Mesaj;
            return Geri(donus);
        }

        // GET: /RandevuYonetim/Tamamla/5  → muayene notu formu
        public async Task<IActionResult> Tamamla(int id)
        {
            var randevu = await _randevuServisi.YonetimRandevuGetirAsync(id, KullaniciId, Rol);
            if (randevu == null) return NotFound();

            if (!RandevuService.TamamlanabilirMi(randevu))
            {
                TempData["Hata"] = "Sadece onaylanmış ve saati gelmiş randevular tamamlanabilir.";
                return RedirectToAction(nameof(Index));
            }
            return View(new MuayeneNotuViewModel { RandevuId = randevu.Id, Randevu = randevu });
        }

        // POST: /RandevuYonetim/Tamamla/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Tamamla(int id, MuayeneNotuViewModel model)
        {
            var randevu = await _randevuServisi.YonetimRandevuGetirAsync(id, KullaniciId, Rol);
            if (randevu == null) return NotFound();

            if (!ModelState.IsValid)
            {
                model.Randevu = randevu;   // sayfanın üstündeki bilgi tekrar görünsün
                return View(model);
            }

            var sonuc = await _randevuServisi.TamamlaAsync(randevu, model.MuayeneNotu);
            TempData[sonuc.Basarili ? "Mesaj" : "Hata"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Index));
        }

        // Onay/red butonu hangi sayfadaysa oraya dönülsün: Bugün, Yönetim Paneli, Tüm Randevular veya bu liste
        private IActionResult Geri(string? donus)
        {
            if (donus == "Bugun") return RedirectToAction(nameof(Bugun));
            if (donus == "Panel") return RedirectToAction("Index", "Yonetim");
            if (donus == "TumRandevular") return RedirectToAction("Randevular", "Yonetim");
            return RedirectToAction(nameof(Index));
        }
    }
}
