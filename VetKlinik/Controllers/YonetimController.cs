// Admin'in yönetim bölümü: 08 / YÖNETİM PANELİ (özet kartlar + bekleyenler), tüm randevular (duruma göre filtre)
// ve 09 / RAPORLAR. Hesaplar RaporService ve RandevuService'te; burada sadece sayfalar hazırlanır.
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers
{
    [Authorize(Roles = "Admin")]
    public class YonetimController : Controller
    {
        private readonly RaporService _raporServisi;
        private readonly RandevuService _randevuServisi;
        private readonly UserManager<Kullanici> _kullaniciYoneticisi;

        public YonetimController(RaporService raporServisi, RandevuService randevuServisi, UserManager<Kullanici> kullaniciYoneticisi)
        {
            _raporServisi = raporServisi;
            _randevuServisi = randevuServisi;
            _kullaniciYoneticisi = kullaniciYoneticisi;
        }

        private string KullaniciId => _kullaniciYoneticisi.GetUserId(User)!;

        // GET: /Yonetim  → 4 istatistik kartı + onay bekleyen randevular
        public async Task<IActionResult> Index()
        {
            var model = await _raporServisi.PanelOzetiAsync();
            model.Bekleyenler = await _randevuServisi.BekleyenlerAsync(KullaniciId, "Admin");
            return View(model);
        }

        // GET: /Yonetim/Randevular?durum=Onaylandi  → durum boşsa bütün randevular
        public async Task<IActionResult> Randevular(RandevuDurumu? durum)
        {
            var randevular = await _randevuServisi.TumRandevularAsync(KullaniciId, "Admin", durum);
            ViewBag.SeciliDurum = durum;
            return View(randevular);
        }

        // GET: /Yonetim/Raporlar  → sayfa boş gelir; tabloyu site.js, /api/raporlar/hizmetler ucundan jQuery ile doldurur
        public IActionResult Raporlar()
        {
            return View();
        }
    }
}
