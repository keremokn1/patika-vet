// REST API: acil uyarılar. Gönderme herkese açık (asistan formu), listeleme ve "görüldü" sadece Admin/Veteriner.
// Kurallar (telefon, durum, 5 dakika sınırı) AcilUyariService'te.
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Dtos;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api
{
    [ApiController]
    [Route("api/acil-uyarilar")]
    public class AcilUyarilarController : ControllerBase
    {
        private readonly AcilUyariService _acilUyariServisi;
        private readonly UserManager<Kullanici> _kullaniciYoneticisi;

        public AcilUyarilarController(AcilUyariService acilUyariServisi, UserManager<Kullanici> kullaniciYoneticisi)
        {
            _acilUyariServisi = acilUyariServisi;
            _kullaniciYoneticisi = kullaniciYoneticisi;
        }

        // POST /api/acil-uyarilar   gövde: { "durum": "Zehirlenme", "telefon": "0532 123 45 67", "not": "Çikolata yedi" }
        // Acil durumda giriş yapmayı beklemek olmaz; bu yüzden giriş istemiyoruz.
        [HttpPost]
        [AllowAnonymous]
        public async Task<ActionResult<AcilUyariDto>> Post(AcilUyariOlusturDto istek)
        {
            var sonuc = await _acilUyariServisi.OlusturAsync(istek.Durum, istek.Telefon, istek.Not);

            // 429 Too Many Requests: istek doğru ama aynı numara çok sık gönderiyor
            if (sonuc.Tekrar)
                return StatusCode(StatusCodes.Status429TooManyRequests, new { mesaj = sonuc.Mesaj });

            if (!sonuc.Basarili)
                return BadRequest(new { mesaj = sonuc.Mesaj });

            // Tek tek uyarı getiren bir GET ucu yok; o yüzden Location yerine bekleyenler listesinin adresini veriyoruz
            return Created("/api/acil-uyarilar/bekleyen", DtoyaCevir(sonuc.Uyari!));
        }

        // GET /api/acil-uyarilar/bekleyen → henüz görülmemiş uyarılar (panel şeridi 15 saniyede bir sorar)
        [HttpGet("bekleyen")]
        [Authorize(Roles = "Admin,Veteriner")]
        public async Task<ActionResult<List<AcilUyariDto>>> Bekleyen()
        {
            var uyarilar = await _acilUyariServisi.BekleyenlerAsync();
            return Ok(uyarilar.Select(DtoyaCevir).ToList());
        }

        // POST /api/acil-uyarilar/5/goruldu → uyarı şeritten kalkar. Kayıt yoksa 404, olduysa 204 (gövdesiz cevap).
        [HttpPost("{id}/goruldu")]
        [Authorize(Roles = "Admin,Veteriner")]
        public async Task<IActionResult> Goruldu(int id)
        {
            var kullaniciId = _kullaniciYoneticisi.GetUserId(User)!;
            var sonuc = await _acilUyariServisi.GorulduYapAsync(id, kullaniciId);

            if (!sonuc.Basarili)
                return NotFound(new { mesaj = sonuc.Mesaj });

            return NoContent();
        }

        private static AcilUyariDto DtoyaCevir(AcilUyari uyari)
        {
            return new AcilUyariDto
            {
                Id = uyari.Id,
                Durum = uyari.Durum,
                Telefon = uyari.Telefon,
                TelefonGorunen = AcilUyariService.TelefonuBicimle(uyari.Telefon),
                Not = uyari.Not,
                Olusturma = uyari.Olusturma
            };
        }
    }
}
