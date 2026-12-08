// REST API: hekimler. GET /api/veterinerler ve GET /api/veterinerler/uygun?hizmetId=1&tarih=2026-12-10
// Randevu Al sayfası ve Patika asistanı boş saatleri jQuery ($.getJSON) ile buradan çeker.
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Dtos;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api
{
    [ApiController]
    [Route("api/[controller]")]
    public class VeterinerlerController : ControllerBase
    {
        private readonly UygulamaDbContext _db;
        private readonly RandevuService _randevuServisi;
        private readonly EvcilHayvanService _hayvanServisi;
        private readonly UserManager<Kullanici> _kullaniciYoneticisi;

        public VeterinerlerController(UygulamaDbContext db, RandevuService randevuServisi,
            EvcilHayvanService hayvanServisi, UserManager<Kullanici> kullaniciYoneticisi)
        {
            _db = db;
            _randevuServisi = randevuServisi;
            _hayvanServisi = hayvanServisi;
            _kullaniciYoneticisi = kullaniciYoneticisi;
        }

        // GET /api/veterinerler → bütün hekimler (giriş gerekmez, ana sayfadaki bilgiyle aynı)
        [HttpGet]
        public async Task<ActionResult<List<VeterinerDto>>> Get()
        {
            // Select ile entity'yi DTO'ya çeviriyoruz: veritabanından sadece gereken sütunlar gelir
            var hekimler = await _db.Veterinerler
                .OrderBy(v => v.AdSoyad)
                .Select(v => new VeterinerDto
                {
                    Id = v.Id,
                    AdSoyad = v.AdSoyad,
                    UzmanlikAlani = v.UzmanlikAlani,
                    Hizmetler = v.Hizmetler.Select(h => h.Ad).ToList()
                })
                .ToListAsync();

            return Ok(hekimler);
        }

        // GET /api/veterinerler/uygun?hizmetId=1&tarih=2026-12-10  (isteğe bağlı: &evcilHayvanId=3)
        // O gün o hizmeti verebilen VE çalışan VE en az bir boş saati olan hekimler, boş saatleriyle birlikte.
        // evcilHayvanId verilirse hayvanın başka randevusuyla çakışan saatler de çıkarılır.
        [HttpGet("uygun")]
        public async Task<ActionResult<List<UygunHekimDto>>> Uygun(int hizmetId, DateTime tarih, int? evcilHayvanId)
        {
            // Hayvan id'si sadece sahibi tarafından kullanılabilir; yoksa başkası, başkasının hayvanının
            // hangi saatlerde randevusu olduğunu bu uçtan öğrenebilirdi.
            if (evcilHayvanId != null)
            {
                var kullaniciId = _kullaniciYoneticisi.GetUserId(User);
                if (kullaniciId == null)
                    return Unauthorized();
                if (await _hayvanServisi.HayvanGetirAsync(evcilHayvanId.Value, kullaniciId) == null)
                    return NotFound(new { mesaj = "Seçilen hayvan bulunamadı." });
            }

            if (!await _db.Hizmetler.AnyAsync(h => h.Id == hizmetId))
                return NotFound(new { mesaj = "Seçilen hizmet bulunamadı." });

            if (tarih.Date < DateTime.Today)
                return BadRequest(new { mesaj = "Geçmiş bir gün için randevu alınamaz." });

            // Kurallar (hizmeti veriyor mu, çalışıyor mu, çakışma var mı) serviste; burada tekrar yazılmaz.
            // Servis her boş saati ayrı satır olarak verir: [Ayşe 09:00], [Ayşe 09:30], [Mehmet 10:00] ...
            var saatler = await _randevuServisi.UygunSaatlerAsync(hizmetId, tarih, evcilHayvanId);

            // LINQ GroupBy: satırları hekime göre topla → her hekim için bir DTO, saatleri listesinde.
            // Boş saati olmayan hekimin hiç satırı olmadığı için listeye zaten girmez.
            var hekimler = saatler
                .GroupBy(s => new { s.VeterinerId, s.VeterinerAdSoyad })
                .Select(grup => new UygunHekimDto
                {
                    VeterinerId = grup.Key.VeterinerId,
                    AdSoyad = grup.Key.VeterinerAdSoyad,
                    Saatler = grup.Select(s => s.Baslangic.ToString("HH:mm")).ToList()
                })
                .ToList();

            return Ok(hekimler);
        }
    }
}
