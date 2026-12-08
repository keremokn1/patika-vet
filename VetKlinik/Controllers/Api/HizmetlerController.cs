// REST API: hizmetler. GET /api/hizmetler → bütün hizmetler (giriş gerekmez).
// Patika asistanındaki "Hizmetlerimiz" listesi ve randevu formundaki hizmet seçimi buradan gelir.
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;

namespace VetKlinik.Controllers.Api
{
    [ApiController]
    [Route("api/[controller]")]
    public class HizmetlerController : ControllerBase
    {
        private readonly UygulamaDbContext _db;

        public HizmetlerController(UygulamaDbContext db)
        {
            _db = db;
        }

        // GET /api/hizmetler
        // Sadece okuma, iş kuralı yok: bu yüzden servis yerine DbContext doğrudan kullanılıyor (admin CRUD'ları gibi).
        [HttpGet]
        public async Task<ActionResult<List<HizmetDto>>> Get()
        {
            var hizmetler = await _db.Hizmetler
                .OrderBy(h => h.Ad)
                .Select(h => new HizmetDto
                {
                    Id = h.Id,
                    Ad = h.Ad,
                    SureDakika = h.SureDakika,
                    Ucret = h.Ucret,
                    Aciklama = h.Aciklama
                })
                .ToListAsync();

            return Ok(hizmetler);
        }
    }
}
