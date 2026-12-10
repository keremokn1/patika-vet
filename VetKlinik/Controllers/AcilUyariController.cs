// Admin için acil uyarı geçmişi: asistandan gelen bütün uyarılar ve kimin gördüğü.
// Liste AcilUyariService'ten gelir; "görüldü" işaretleme panel şeridinden API ile yapılır.
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Services;

namespace VetKlinik.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AcilUyariController : Controller
    {
        private readonly AcilUyariService _acilUyariServisi;

        public AcilUyariController(AcilUyariService acilUyariServisi)
        {
            _acilUyariServisi = acilUyariServisi;
        }

        // GET: /AcilUyari
        public async Task<IActionResult> Index()
        {
            var uyarilar = await _acilUyariServisi.TumuAsync();
            return View(uyarilar);
        }
    }
}
