// REST API: yönetim raporları (sadece Admin). GET /api/raporlar/hizmetler
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Dtos;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin")]
    public class RaporlarController : ControllerBase
    {
        private readonly RaporService _raporServisi;

        public RaporlarController(RaporService raporServisi)
        {
            _raporServisi = raporServisi;
        }

        // GET /api/raporlar/hizmetler → her hizmet için randevu sayısı ve ciro
        [HttpGet("hizmetler")]
        public async Task<ActionResult<List<HizmetRaporDto>>> Hizmetler()
        {
            return Ok(await _raporServisi.HizmetRaporuAsync());
        }
    }
}
