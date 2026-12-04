// Aşı Kayıtları sayfaları (05): listeleme, ekleme, düzenleme, silme.
// Üye kendi hayvanlarına, Veteriner randevusu olan hayvanlara, Admin hepsine erişir. Erişim kontrolü AsiService içinde.
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers
{
    [Authorize(Roles = "Uye,Veteriner,Admin")]
    public class AsiKaydiController : Controller
    {
        private readonly AsiService _asiServisi;
        private readonly UserManager<Kullanici> _kullaniciYoneticisi;

        public AsiKaydiController(AsiService asiServisi, UserManager<Kullanici> kullaniciYoneticisi)
        {
            _asiServisi = asiServisi;
            _kullaniciYoneticisi = kullaniciYoneticisi;
        }

        private string KullaniciId => _kullaniciYoneticisi.GetUserId(User)!;

        // Servis erişim kuralını role göre seçer; bir kullanıcının tek rolü olduğu için ilk eşleşen yeterli
        private string Rol => User.IsInRole("Admin") ? "Admin" : User.IsInRole("Veteriner") ? "Veteriner" : "Uye";

        // GET: /AsiKaydi
        public async Task<IActionResult> Index()
        {
            var kayitlar = await _asiServisi.KayitlarAsync(KullaniciId, Rol);
            return View(kayitlar);
        }

        // GET: /AsiKaydi/Create?hayvanId=5  → hayvan detay sayfasından gelinirse o hayvan seçili gelir
        public async Task<IActionResult> Create(int? hayvanId)
        {
            var kayit = new AsiKaydi
            {
                EvcilHayvanId = hayvanId ?? 0,
                YapilmaTarihi = DateTime.Today
            };
            await HayvanListesiHazirla(kayit.EvcilHayvanId);
            return View(kayit);
        }

        // POST: /AsiKaydi/Create
        // [Bind]: formdan sadece bu alanlar alınır (Id gibi alanlar dışarıdan doldurulamaz)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("EvcilHayvanId,AsiAdi,YapilmaTarihi,SonrakiDozTarihi")] AsiKaydi kayit)
        {
            // Formdaki hayvan id'si elle değiştirilse bile erişemediği hayvana kayıt eklenemez
            var hayvan = await _asiServisi.HayvanGetirAsync(kayit.EvcilHayvanId, KullaniciId, Rol);
            if (hayvan == null)
                ModelState.AddModelError(nameof(kayit.EvcilHayvanId), "Listeden bir hayvan seçin.");

            if (!ModelState.IsValid)
            {
                await HayvanListesiHazirla(kayit.EvcilHayvanId);
                return View(kayit);
            }

            kayit.AsiAdi = kayit.AsiAdi.Trim();
            await _asiServisi.EkleAsync(kayit);

            TempData["Mesaj"] = $"{hayvan!.Ad} için {kayit.AsiAdi} aşısı eklendi.";
            return KayittanSonraYonlendir(kayit.EvcilHayvanId);
        }

        // GET: /AsiKaydi/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var kayit = await _asiServisi.KayitGetirAsync(id, KullaniciId, Rol);
            if (kayit == null) return NotFound();
            return View(kayit);
        }

        // POST: /AsiKaydi/Edit/5  → hayvan değiştirilemez, sadece aşı adı ve tarihler güncellenir
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,AsiAdi,YapilmaTarihi,SonrakiDozTarihi")] AsiKaydi form)
        {
            if (id != form.Id) return NotFound();

            var kayit = await _asiServisi.KayitGetirAsync(id, KullaniciId, Rol);
            if (kayit == null) return NotFound();

            if (!ModelState.IsValid)
            {
                form.EvcilHayvan = kayit.EvcilHayvan;   // sayfada hayvan adı yazsın diye
                return View(form);
            }

            kayit.AsiAdi = form.AsiAdi.Trim();
            kayit.YapilmaTarihi = form.YapilmaTarihi;
            kayit.SonrakiDozTarihi = form.SonrakiDozTarihi;
            await _asiServisi.GuncelleAsync();

            TempData["Mesaj"] = $"{kayit.AsiAdi} kaydı güncellendi.";
            return KayittanSonraYonlendir(kayit.EvcilHayvanId);
        }

        // GET: /AsiKaydi/Delete/5  → onay sayfası
        public async Task<IActionResult> Delete(int id)
        {
            var kayit = await _asiServisi.KayitGetirAsync(id, KullaniciId, Rol);
            if (kayit == null) return NotFound();
            return View(kayit);
        }

        // POST: /AsiKaydi/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var kayit = await _asiServisi.KayitGetirAsync(id, KullaniciId, Rol);
            if (kayit == null) return NotFound();

            await _asiServisi.SilAsync(kayit);
            TempData["Mesaj"] = $"{kayit.AsiAdi} kaydı silindi.";
            return KayittanSonraYonlendir(kayit.EvcilHayvanId);
        }

        // ----- Yardımcı metotlar -----

        // Formdaki "Evcil Hayvan" açılır listesi: sadece kullanıcının erişebildiği hayvanlar
        private async Task HayvanListesiHazirla(int seciliId)
        {
            var hayvanlar = await _asiServisi.HayvanlarAsync(KullaniciId, Rol);
            ViewBag.Hayvanlar = new SelectList(hayvanlar, "Id", "Ad", seciliId);
        }

        // Üye ve Admin hayvan detay sayfasındaki aşı takvimine döner; Veteriner o sayfayı göremediği için listeye döner
        private IActionResult KayittanSonraYonlendir(int hayvanId)
        {
            if (Rol == "Veteriner")
                return RedirectToAction(nameof(Index));

            return RedirectToAction("Details", "EvcilHayvan", new { id = hayvanId }, "asi-takvimi");
        }
    }
}
