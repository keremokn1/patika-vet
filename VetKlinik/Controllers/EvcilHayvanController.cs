// Hayvanlarım sayfaları: üye kendi hayvanlarını ekler, görür, düzenler, siler.
// Admin bütün hayvanları görebilir ama değiştiremez. Sahiplik kontrolü EvcilHayvanService içinde.
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers
{
    // Listeleme ve detay Uye + Admin'e açık; ekleme/düzenleme/silme metotlarında ayrıca [Authorize(Roles = "Uye")] var
    [Authorize(Roles = "Uye,Admin")]
    public class EvcilHayvanController : Controller
    {
        private readonly EvcilHayvanService _hayvanServisi;
        private readonly AsiService _asiServisi;
        private readonly UserManager<Kullanici> _kullaniciYoneticisi;

        public EvcilHayvanController(EvcilHayvanService hayvanServisi, AsiService asiServisi, UserManager<Kullanici> kullaniciYoneticisi)
        {
            _hayvanServisi = hayvanServisi;
            _asiServisi = asiServisi;
            _kullaniciYoneticisi = kullaniciYoneticisi;
        }

        // Giriş yapan kullanıcının Id'si (giriş çerezinden okunur, veritabanına gitmez)
        private string KullaniciId => _kullaniciYoneticisi.GetUserId(User)!;

        // GET: /EvcilHayvan  → üye kendi hayvanlarını, admin hepsini görür
        public async Task<IActionResult> Index()
        {
            List<EvcilHayvan> hayvanlar;
            if (User.IsInRole("Admin"))
                hayvanlar = await _hayvanServisi.TumHayvanlarAsync();
            else
                hayvanlar = await _hayvanServisi.KullanicininHayvanlariAsync(KullaniciId);

            return View(hayvanlar);
        }

        // GET: /EvcilHayvan/Details/5  → başkasının hayvanıysa servis null döner, 404 veririz
        public async Task<IActionResult> Details(int id)
        {
            EvcilHayvan? hayvan;
            if (User.IsInRole("Admin"))
                hayvan = await _hayvanServisi.HayvanGetirAdminAsync(id);
            else
                hayvan = await _hayvanServisi.HayvanGetirAsync(id, KullaniciId);

            if (hayvan == null) return NotFound();

            // Hayvan yukarıda sahiplik kontrolüyle geldi; aşı takvimini artık güvenle getirebiliriz
            ViewBag.AsiTakvimi = await _asiServisi.TakvimAsync(hayvan);
            return View(hayvan);
        }

        // GET: /EvcilHayvan/Create
        [Authorize(Roles = "Uye")]
        public IActionResult Create()
        {
            return View(new EvcilHayvanFormViewModel());
        }

        // POST: /EvcilHayvan/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Uye")]
        public async Task<IActionResult> Create(EvcilHayvanFormViewModel model)
        {
            FormuKontrolEt(model);
            if (!ModelState.IsValid) return View(model);

            var hayvan = new EvcilHayvan
            {
                SahipId = KullaniciId   // sahip formdan değil, giriş yapan kullanıcıdan alınır
            };
            AlanlariKopyala(model, hayvan);
            await _hayvanServisi.EkleAsync(hayvan, model.Fotograf);

            TempData["Mesaj"] = $"{hayvan.Ad} eklendi.";
            return RedirectToAction(nameof(Details), new { id = hayvan.Id });
        }

        // GET: /EvcilHayvan/Edit/5
        [Authorize(Roles = "Uye")]
        public async Task<IActionResult> Edit(int id)
        {
            var hayvan = await _hayvanServisi.HayvanGetirAsync(id, KullaniciId);
            if (hayvan == null) return NotFound();

            var model = new EvcilHayvanFormViewModel
            {
                Id = hayvan.Id,
                Ad = hayvan.Ad,
                Tur = hayvan.Tur,
                Irk = hayvan.Irk,
                DogumTarihi = hayvan.DogumTarihi,
                Kilo = hayvan.Kilo,
                MevcutFotografYolu = hayvan.FotografYolu
            };
            return View(model);
        }

        // POST: /EvcilHayvan/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Uye")]
        public async Task<IActionResult> Edit(int id, EvcilHayvanFormViewModel model)
        {
            if (id != model.Id) return NotFound();

            // Form gönderilirken id elle değiştirilse bile sahiplik kontrolü burada yakalar
            var hayvan = await _hayvanServisi.HayvanGetirAsync(id, KullaniciId);
            if (hayvan == null) return NotFound();

            FormuKontrolEt(model);
            if (!ModelState.IsValid)
            {
                model.MevcutFotografYolu = hayvan.FotografYolu;
                return View(model);
            }

            AlanlariKopyala(model, hayvan);
            await _hayvanServisi.GuncelleAsync(hayvan, model.Fotograf);

            TempData["Mesaj"] = $"{hayvan.Ad} güncellendi.";
            return RedirectToAction(nameof(Details), new { id = hayvan.Id });
        }

        // GET: /EvcilHayvan/Delete/5  → onay sayfası
        [Authorize(Roles = "Uye")]
        public async Task<IActionResult> Delete(int id)
        {
            var hayvan = await _hayvanServisi.HayvanGetirAsync(id, KullaniciId);
            if (hayvan == null) return NotFound();

            ViewBag.RandevuSayisi = await _hayvanServisi.RandevuSayisiAsync(id);
            return View(hayvan);
        }

        // POST: /EvcilHayvan/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Uye")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var hayvan = await _hayvanServisi.HayvanGetirAsync(id, KullaniciId);
            if (hayvan == null) return NotFound();

            // Randevusu varsa servis silmez ve nedenini söyler
            var (basarili, mesaj) = await _hayvanServisi.SilAsync(hayvan);
            TempData[basarili ? "Mesaj" : "Hata"] = mesaj;
            return RedirectToAction(nameof(Index));
        }

        // ----- Yardımcı metotlar -----

        // DataAnnotations'ın yapamadığı kontroller: tür listede mi, doğum tarihi gelecekte mi, fotoğraf uygun mu
        private void FormuKontrolEt(EvcilHayvanFormViewModel model)
        {
            if (!EvcilHayvanFormViewModel.Turler.Contains(model.Tur))
                ModelState.AddModelError(nameof(model.Tur), "Listeden bir tür seçin.");

            if (model.DogumTarihi > DateTime.Today)
                ModelState.AddModelError(nameof(model.DogumTarihi), "Doğum tarihi bugünden sonra olamaz.");

            var fotografHatasi = _hayvanServisi.FotografKontrolEt(model.Fotograf);
            if (fotografHatasi != null)
                ModelState.AddModelError(nameof(model.Fotograf), fotografHatasi);
        }

        // Formdaki alanları entity'ye aktarır (SahipId ve FotografYolu'na dokunmaz)
        private static void AlanlariKopyala(EvcilHayvanFormViewModel model, EvcilHayvan hayvan)
        {
            hayvan.Ad = model.Ad.Trim();
            hayvan.Tur = model.Tur;
            hayvan.Irk = string.IsNullOrWhiteSpace(model.Irk) ? null : model.Irk.Trim();
            hayvan.DogumTarihi = model.DogumTarihi!.Value;   // [Required] olduğu için burada boş olamaz
            hayvan.Kilo = model.Kilo!.Value;
        }
    }
}
