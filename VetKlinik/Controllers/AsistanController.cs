// Patika asistan sayfası (/Asistan). Sadece klinik bilgisini okuyup view'a verir;
// asıl konuşma tarayıcıda asistan.js ile olur, veriler REST API'den (/api/...) gelir.
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers
{
    // Giriş gerekmez: Acil Durum ve Hizmetlerimiz herkese açık. Kişisel konularda (randevu, aşı)
    // API zaten 401 döner ve asistan "önce giriş yapmalısın" der.
    public class AsistanController : Controller
    {
        private readonly UygulamaDbContext _db;

        public AsistanController(UygulamaDbContext db)
        {
            _db = db;
        }

        public async Task<IActionResult> Index()
        {
            var klinik = await _db.Klinikler.FirstOrDefaultAsync();

            var model = new AsistanViewModel();
            if (klinik != null)
            {
                model.KlinikAdi = klinik.Ad;
                model.Telefon = klinik.Telefon;
                model.Adres = klinik.Adres;
                model.CalismaSaatleri = $"{klinik.AcilisSaati:HH\\:mm} – {klinik.KapanisSaati:HH\\:mm}";
            }

            return View(model);
        }
    }
}
