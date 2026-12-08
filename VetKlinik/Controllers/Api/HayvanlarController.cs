// REST API: evcil hayvanlar. GET /api/hayvanlar → giriş yapanın kendi hayvanları,
// GET /api/hayvanlar/{id}/asilar → aşı geçmişi + yaklaşan aşılar.
// Erişim kontrolü AsiService'te: başkasının hayvanının id'si yazılırsa 404 döner.
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Dtos;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers.Api
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class HayvanlarController : ControllerBase
    {
        private readonly AsiService _asiServisi;
        private readonly EvcilHayvanService _hayvanServisi;
        private readonly UserManager<Kullanici> _kullaniciYoneticisi;

        public HayvanlarController(AsiService asiServisi, EvcilHayvanService hayvanServisi,
            UserManager<Kullanici> kullaniciYoneticisi)
        {
            _asiServisi = asiServisi;
            _hayvanServisi = hayvanServisi;
            _kullaniciYoneticisi = kullaniciYoneticisi;
        }

        private string KullaniciId => _kullaniciYoneticisi.GetUserId(User)!;
        private string Rol => User.IsInRole("Admin") ? "Admin" : User.IsInRole("Veteriner") ? "Veteriner" : "Uye";

        // GET /api/hayvanlar → sadece giriş yapan kullanıcının hayvanları (admin dahil herkes yalnızca kendininkini görür).
        // Sahiplik filtresi servisteki KullanicininHayvanlariAsync metodunda: MVC "Hayvanlarım" sayfası da onu kullanıyor.
        [HttpGet]
        public async Task<ActionResult<List<HayvanDto>>> Get()
        {
            var hayvanlar = await _hayvanServisi.KullanicininHayvanlariAsync(KullaniciId);

            var sonuc = hayvanlar.Select(h => new HayvanDto
            {
                Id = h.Id,
                Ad = h.Ad,
                Tur = h.Tur,
                Irk = h.Irk
            }).ToList();

            return Ok(sonuc);
        }

        // GET /api/hayvanlar/5/asilar
        [HttpGet("{id}/asilar")]
        public async Task<ActionResult<AsiTakvimiDto>> Asilar(int id)
        {
            // Üye sadece kendi hayvanını, hekim sadece randevusu olan hayvanı, admin hepsini görür
            var hayvan = await _asiServisi.HayvanGetirAsync(id, KullaniciId, Rol);
            if (hayvan == null)
                return NotFound(new { mesaj = "Hayvan bulunamadı." });

            // Takvim hesabı (yaklaşan / gecikmiş) MVC'deki aşı takvimiyle aynı servis metodundan gelir
            var satirlar = await _asiServisi.TakvimAsync(hayvan);

            var takvim = new AsiTakvimiDto
            {
                HayvanId = hayvan.Id,
                HayvanAdi = hayvan.Ad,
                Gecmis = satirlar
                    .Where(s => s.Durum == AsiDurumu.Gecmis)
                    .Select(SatiriCevir)
                    .ToList(),
                Yaklasan = satirlar
                    .Where(s => s.Durum != AsiDurumu.Gecmis)
                    .OrderBy(s => s.Tarih)
                    .Select(SatiriCevir)
                    .ToList()
            };
            return Ok(takvim);
        }

        // Servisin satırını JSON'a gidecek DTO'ya çevirir
        private static AsiSatiriDto SatiriCevir(AsiTakvimSatiri satir)
        {
            return new AsiSatiriDto
            {
                AsiAdi = satir.AsiAdi,
                Tarih = satir.Tarih,
                Durum = satir.Durum == AsiDurumu.Gecmis ? "Yapildi" : satir.Durum.ToString()
            };
        }
    }
}
