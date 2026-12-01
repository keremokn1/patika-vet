// Klinik bilgileri: tek klinik olduğu için liste yok; Admin tek kaydın adını, adresini, telefonunu ve saatlerini düzenler.
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers
{
    [Authorize(Roles = "Admin")]
    public class KlinikController : Controller
    {
        private readonly UygulamaDbContext _db;

        public KlinikController(UygulamaDbContext db)
        {
            _db = db;
        }

        // GET: /Klinik/Edit  → id gerekmez, tablodaki tek kayıt açılır
        public async Task<IActionResult> Edit()
        {
            var klinik = await _db.Klinikler.FirstOrDefaultAsync();
            if (klinik == null) return NotFound();
            return View(klinik);
        }

        // POST: /Klinik/Edit
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit([Bind("Id,Ad,Adres,Telefon,AcilisSaati,KapanisSaati")] Klinik klinik)
        {
            // İki alanı birlikte karşılaştıran kural DataAnnotations ile yazılamaz, burada elle ekliyoruz
            if (klinik.KapanisSaati <= klinik.AcilisSaati)
            {
                ModelState.AddModelError(nameof(Klinik.KapanisSaati), "Kapanış saati, açılış saatinden sonra olmalıdır.");
            }
            if (!ModelState.IsValid) return View(klinik);

            var varMi = await _db.Klinikler.AnyAsync(k => k.Id == klinik.Id);
            if (!varMi) return NotFound();

            _db.Klinikler.Update(klinik);
            await _db.SaveChangesAsync();
            TempData["Mesaj"] = "Klinik bilgileri kaydedildi.";
            return RedirectToAction(nameof(Edit));
        }
    }
}
