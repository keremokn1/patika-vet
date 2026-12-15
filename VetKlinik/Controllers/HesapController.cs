// Kayıt olma, giriş yapma ve çıkış yapma işlemleri.
// Identity'nin hazır sayfaları yerine kendi basit controller'ımızı kullanıyoruz ki her adımı anlatabilelim.
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Models;
using VetKlinik.Services;
using VetKlinik.ViewModels;

namespace VetKlinik.Controllers
{
    public class HesapController : Controller
    {
        private readonly UserManager<Kullanici> _kullaniciYoneticisi;   // kullanıcı oluşturma, rol ekleme
        private readonly SignInManager<Kullanici> _girisYoneticisi;     // giriş/çıkış, çerez

        public HesapController(UserManager<Kullanici> kullaniciYoneticisi, SignInManager<Kullanici> girisYoneticisi)
        {
            _kullaniciYoneticisi = kullaniciYoneticisi;
            _girisYoneticisi = girisYoneticisi;
        }

        [HttpGet]
        public IActionResult Kayit(string? returnUrl = null)
        {
            // Giriş'teki gibi: kayıttan sonra kullanıcı geldiği sayfaya (ör. /Asistan) dönsün
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Kayit(KayitViewModel model, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            if (!ModelState.IsValid) return View(model);

            // Kullanıcı adı olarak e-postayı kullanıyoruz; kullanıcı ayrıca bir ad uydurmak zorunda kalmasın
            var kullanici = new Kullanici { UserName = model.Email, Email = model.Email, AdSoyad = model.AdSoyad };
            var sonuc = await _kullaniciYoneticisi.CreateAsync(kullanici, model.Sifre);

            if (!sonuc.Succeeded)
            {
                // E-posta aynı zamanda kullanıcı adı olduğu için Identity "e-posta kayıtlı" ve "kullanıcı adı kayıtlı"
                // hatalarını birlikte verir; ikisi de aynı Türkçe cümle. Distinct ile aynı mesajı bir kez gösteriyoruz.
                foreach (var mesaj in sonuc.Errors.Select(h => h.Description).Distinct())
                {
                    ModelState.AddModelError(string.Empty, mesaj);
                }
                return View(model);
            }

            // Siteden kayıt olan herkes "Uye" olur. Admin ve Veteriner hesaplarını sadece admin açar.
            await _kullaniciYoneticisi.AddToRoleAsync(kullanici, "Uye");
            await _girisYoneticisi.SignInAsync(kullanici, isPersistent: false);

            TempData["Mesaj"] = $"Hoş geldin {kullanici.AdSoyad}! Hesabın oluşturuldu.";

            // Url.IsLocalUrl: sadece kendi sitemize yönlendir, dışarıdan verilen bir adrese değil
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }
            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public IActionResult Giris(string? returnUrl = null)
        {
            // Giriş gerektiren bir sayfadan yönlendirildiyse, girişten sonra oraya geri döneceğiz
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Giris(GirisViewModel model, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            if (!ModelState.IsValid) return View(model);

            // lockoutOnFailure: false → yanlış şifrede hesap kilitlenmesin (ödev için yeterli)
            var sonuc = await _girisYoneticisi.PasswordSignInAsync(model.Email, model.Sifre, model.BeniHatirla, lockoutOnFailure: false);

            if (!sonuc.Succeeded)
            {
                // Hangisinin yanlış olduğunu söylemiyoruz; böylece kayıtlı e-postalar tahmin edilemez
                ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
                return View(model);
            }

            // Url.IsLocalUrl: sadece kendi sitemize yönlendir, dışarıdan verilen bir adrese değil
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }
            return RedirectToAction("Index", "Home");
        }

        // Çıkış POST ile yapılır; GET olsaydı başka bir site bir <img> etiketiyle kullanıcıyı çıkış yaptırabilirdi
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cikis()
        {
            await _girisYoneticisi.SignOutAsync();
            TempData["Mesaj"] = "Çıkış yaptın. Yine bekleriz!";
            return RedirectToAction("Index", "Home");
        }

        // GET: /Hesap/Profil  → 07 / PROFİL: hesap bilgileri ve MCP Anahtarım bölümü
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> Profil()
        {
            var kullanici = await _kullaniciYoneticisi.GetUserAsync(User);
            if (kullanici == null) return NotFound();
            return View(kullanici);
        }

        // POST: /Hesap/McpAnahtariOlustur  → yeni anahtar üretir. Önceden anahtar varsa onun yerine geçer,
        // yani eski anahtarla bağlanan asistanlar artık giremez (anahtar başkasının eline geçerse "Yenile" yeter).
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> McpAnahtariOlustur()
        {
            var kullanici = await _kullaniciYoneticisi.GetUserAsync(User);
            if (kullanici == null) return NotFound();

            var ilkAnahtar = string.IsNullOrEmpty(kullanici.McpAnahtari);

            // Veritabanına sadece özet yazılır. Anahtarın kendisini kullanıcı yalnızca şimdi, bir kez görür
            // (GitHub token'ları gibi): TempData bir sonraki sayfada okununca silinir.
            var anahtar = McpAnahtarYardimcisi.YeniAnahtarUret();
            kullanici.McpAnahtari = McpAnahtarYardimcisi.Ozetle(anahtar);
            await _kullaniciYoneticisi.UpdateAsync(kullanici);

            TempData["YeniMcpAnahtari"] = anahtar;
            TempData["Mesaj"] = ilkAnahtar
                ? "MCP anahtarın oluşturuldu."
                : "Yeni MCP anahtarın oluşturuldu. Eski anahtar artık çalışmaz.";
            return RedirectToAction(nameof(Profil));
        }

        // Giriş yapmış ama yetkisi olmayan bir sayfaya girmeye çalışan kullanıcı buraya gelir
        [HttpGet]
        public IActionResult ErisimEngellendi()
        {
            return View();
        }
    }
}
