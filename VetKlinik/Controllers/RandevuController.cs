// Üyenin randevu sayfaları: "03 / Randevularım" listesi, iptal ve "06 / Randevu Al" formu.
// Uygunluk, çakışma ve sahiplik kuralları RandevuService içinde; controller sadece formu servise iletir.
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers
{
    [Authorize(Roles = "Uye")]
    public class RandevuController : Controller
    {
        private readonly RandevuService _randevuServisi;
        private readonly EvcilHayvanService _hayvanServisi;
        private readonly UserManager<Kullanici> _kullaniciYoneticisi;

        public RandevuController(RandevuService randevuServisi, EvcilHayvanService hayvanServisi,
            UserManager<Kullanici> kullaniciYoneticisi)
        {
            _randevuServisi = randevuServisi;
            _hayvanServisi = hayvanServisi;
            _kullaniciYoneticisi = kullaniciYoneticisi;
        }

        private string KullaniciId => _kullaniciYoneticisi.GetUserId(User)!;

        // GET: /Randevu  → Randevularım
        public async Task<IActionResult> Index()
        {
            var randevular = await _randevuServisi.KullanicininRandevulariAsync(KullaniciId);
            return View(randevular);
        }

        // GET: /Randevu/Al?evcilHayvanId=1&hizmetId=2&tarih=2026-12-10
        // Sayfanın üstündeki form GET ile buraya gelir; hizmet ve tarih seçildiyse boş saatler de hesaplanır.
        // Parametreler ayrı ayrı alınıyor: ViewModel alsaydık ilk açılışta [Required] hataları boşuna görünürdü.
        public async Task<IActionResult> Al(int? evcilHayvanId, int? hizmetId, DateTime? tarih)
        {
            var model = new RandevuAlViewModel
            {
                EvcilHayvanId = evcilHayvanId,
                HizmetId = hizmetId,
                Tarih = tarih ?? DateTime.Today.AddDays(1)
            };
            await SayfaVerileriniHazirla(model, saatleriAra: hizmetId != null && tarih != null);
            return View(model);
        }

        // POST: /Randevu/Al  → seçilen hekim ve saatle randevuyu oluşturur
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Al(RandevuAlViewModel model)
        {
            DateTime baslangic = DateTime.MinValue;
            int veterinerId = 0;

            if (ModelState.IsValid && !SecimiCoz(model, out veterinerId, out baslangic))
                ModelState.AddModelError(nameof(model.Secim), "Listeden bir saat seçin.");

            if (ModelState.IsValid)
            {
                // Saat listesi gösterildikten sonra başka biri aynı saati almış olabilir; servis her şeyi yeniden kontrol eder
                var sonuc = await _randevuServisi.RandevuOlusturAsync(
                    KullaniciId, model.EvcilHayvanId!.Value, model.HizmetId!.Value, veterinerId, baslangic);

                if (sonuc.Basarili)
                {
                    TempData["Mesaj"] = sonuc.Mesaj;
                    return RedirectToAction(nameof(Index));
                }
                ModelState.AddModelError(string.Empty, sonuc.Mesaj);
            }

            await SayfaVerileriniHazirla(model, saatleriAra: model.HizmetId != null && model.Tarih != null);
            return View(model);
        }

        // POST: /Randevu/Iptal/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Iptal(int id)
        {
            var randevu = await _randevuServisi.RandevuGetirAsync(id, KullaniciId);
            if (randevu == null) return NotFound();

            var sonuc = await _randevuServisi.IptalEtAsync(randevu);
            TempData[sonuc.Basarili ? "Mesaj" : "Hata"] = sonuc.Mesaj;
            return RedirectToAction(nameof(Index));
        }

        // ----- Yardımcı metotlar -----

        // Açılır listeler (kullanıcının hayvanları, hizmetler) ve istenirse o günün boş saatleri
        private async Task SayfaVerileriniHazirla(RandevuAlViewModel model, bool saatleriAra)
        {
            model.Hayvanlar = await _hayvanServisi.KullanicininHayvanlariAsync(KullaniciId);
            model.Hizmetler = await _randevuServisi.HizmetlerAsync();

            if (saatleriAra)
            {
                model.SaatlerArandi = true;
                model.UygunSaatler = await _randevuServisi.UygunSaatlerAsync(model.HizmetId!.Value, model.Tarih!.Value);
            }
        }

        // "3|10:30" değerini hekim id'si (3) ve tam başlangıç zamanına (seçilen gün + 10:30) çevirir.
        // Değer elle bozulmuşsa false döner.
        private static bool SecimiCoz(RandevuAlViewModel model, out int veterinerId, out DateTime baslangic)
        {
            veterinerId = 0;
            baslangic = DateTime.MinValue;

            var parcalar = model.Secim!.Split('|');
            if (parcalar.Length != 2) return false;
            if (!int.TryParse(parcalar[0], out veterinerId)) return false;
            if (!TimeOnly.TryParse(parcalar[1], out var saat)) return false;

            baslangic = model.Tarih!.Value.Date + saat.ToTimeSpan();
            return true;
        }
    }
}
