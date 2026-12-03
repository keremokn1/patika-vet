// Ana sayfa. Hizmetleri, hekimleri ve klinik bilgisini veritabanından okuyup view'a verir.
// Sadece okuma yaptığı ve iş kuralı olmadığı için servis yerine DbContext doğrudan kullanılıyor.
using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers;

public class HomeController : Controller
{
    private readonly UygulamaDbContext _db;

    public HomeController(UygulamaDbContext db)
    {
        _db = db;
    }

    public async Task<IActionResult> Index()
    {
        var model = new AnaSayfaViewModel
        {
            Hizmetler = await _db.Hizmetler.OrderBy(h => h.Id).ToListAsync(),

            // Include: hekim kartında verdiği hizmetlerin adlarını da göstereceğiz
            Veterinerler = await _db.Veterinerler
                .Include(v => v.Hizmetler)
                .OrderBy(v => v.AdSoyad)
                .ToListAsync(),

            Klinik = await _db.Klinikler.FirstOrDefaultAsync()
        };

        return View(model);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    // GET: /Home/SayfaBulunamadi  → 404 durumunda Program.cs'teki UseStatusCodePagesWithReExecute buraya yönlendirir.
    // Adres çubuğu değişmez ve durum kodu yine 404 kalır; sadece boş beyaz sayfa yerine bu tasarım görünür.
    public IActionResult SayfaBulunamadi()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
