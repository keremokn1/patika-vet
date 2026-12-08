// REST API: randevular (sadece Üye). POST /api/randevular → randevu oluşturur (201 veya nedeniyle 400).
// Çakışma, çalışma saati ve sahiplik kontrolleri RandevuService'te; MVC formu da aynı metodu kullanır.
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Dtos;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Uye")]
    public class RandevularController : ControllerBase
    {
        private readonly RandevuService _randevuServisi;
        private readonly UserManager<Kullanici> _kullaniciYoneticisi;

        public RandevularController(RandevuService randevuServisi, UserManager<Kullanici> kullaniciYoneticisi)
        {
            _randevuServisi = randevuServisi;
            _kullaniciYoneticisi = kullaniciYoneticisi;
        }

        private string KullaniciId => _kullaniciYoneticisi.GetUserId(User)!;

        // GET /api/randevular/5 → tek randevu (sadece kendi hayvanının randevusu, değilse 404)
        [HttpGet("{id}")]
        public async Task<ActionResult<RandevuDto>> Get(int id)
        {
            var randevu = await _randevuServisi.RandevuGetirAsync(id, KullaniciId);
            if (randevu == null)
                return NotFound(new { mesaj = "Randevu bulunamadı." });

            return Ok(DtoyaCevir(randevu));
        }

        // POST /api/randevular   gövde: { "evcilHayvanId": 1, "hizmetId": 2, "veterinerId": 3, "baslangic": "2026-12-10T10:30:00" }
        // [ApiController] sayesinde zorunlu alan eksikse buraya hiç gelinmez, otomatik 400 döner.
        [HttpPost]
        public async Task<ActionResult<RandevuDto>> Post(RandevuOlusturDto istek)
        {
            var sonuc = await _randevuServisi.RandevuOlusturAsync(KullaniciId,
                istek.EvcilHayvanId!.Value, istek.HizmetId!.Value, istek.VeterinerId!.Value, istek.Baslangic!.Value);

            // Çakışma, mesai dışı, geçmiş saat, başkasının hayvanı... nedeni servisin Türkçe mesajında
            if (!sonuc.Basarili)
                return BadRequest(new { mesaj = sonuc.Mesaj });

            // 201 Created: cevaba yeni kaydın adresi (Location: /api/randevular/12) ve kendisi eklenir
            var dto = DtoyaCevir(sonuc.Randevu!);
            return CreatedAtAction(nameof(Get), new { id = dto.Id }, dto);
        }

        private static RandevuDto DtoyaCevir(Randevu randevu)
        {
            return new RandevuDto
            {
                Id = randevu.Id,
                HayvanAdi = randevu.EvcilHayvan?.Ad ?? string.Empty,
                VeterinerId = randevu.VeterinerId,
                HizmetId = randevu.HizmetId,
                Baslangic = randevu.Baslangic,
                Bitis = randevu.Bitis,
                Ucret = randevu.Ucret,
                Durum = randevu.DurumMetni
            };
        }
    }
}
