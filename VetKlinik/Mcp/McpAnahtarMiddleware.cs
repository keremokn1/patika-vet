// /mcp isteklerinin kapısı: "Authorization: Bearer <anahtar>" başlığındaki kişisel anahtarın sahibini bulur
// ve isteği o kullanıcı adına çalıştırır. Anahtar yoksa veya yanlışsa 401 döner, istek MCP araçlarına hiç ulaşmaz.
// JWT/OAuth yerine bu basit yöntemi seçtik: anahtarı kullanıcı profilinden kendisi üretir (Profil > MCP Anahtarım).
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Mcp
{
    public class McpAnahtarMiddleware
    {
        private readonly RequestDelegate _sonraki;

        public McpAnahtarMiddleware(RequestDelegate sonraki)
        {
            _sonraki = sonraki;
        }

        // UserManager ve SignInManager her istekte yeniden oluşan (scoped) servisler; middleware ise uygulama
        // boyunca tek olduğu için onları constructor'dan değil, burada parametre olarak alıyoruz.
        public async Task InvokeAsync(HttpContext context, UserManager<Kullanici> kullaniciYoneticisi,
            SignInManager<Kullanici> girisYoneticisi)
        {
            // Sitenin diğer sayfaları (çerezle giriş) bu kontrolden etkilenmesin
            if (!context.Request.Path.StartsWithSegments("/mcp"))
            {
                await _sonraki(context);
                return;
            }

            // Veritabanında anahtarın kendisi değil özeti duruyor; gelen anahtarın özetini alıp onu arıyoruz
            var anahtar = AnahtariOku(context);
            var ozet = anahtar == null ? null : McpAnahtarYardimcisi.Ozetle(anahtar);
            var kullanici = ozet == null
                ? null
                : await kullaniciYoneticisi.Users.FirstOrDefaultAsync(k => k.McpAnahtari == ozet);

            if (kullanici == null)
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                await context.Response.WriteAsync("MCP anahtarı eksik veya geçersiz. Profil > MCP Anahtarım bölümünden anahtar oluşturun.");
                return;
            }

            // Kullanıcıyı (Id ve rolleriyle) bu isteğin sahibi yap. Araçlar IHttpContextAccessor ile buradan okur.
            context.User = await girisYoneticisi.CreateUserPrincipalAsync(kullanici);
            await _sonraki(context);
        }

        // "Authorization: Bearer 3f2a..." → "3f2a...". Başlık yoksa veya biçimi yanlışsa null.
        private static string? AnahtariOku(HttpContext context)
        {
            string? baslik = context.Request.Headers.Authorization;
            if (string.IsNullOrEmpty(baslik) || !baslik.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
                return null;

            var anahtar = baslik.Substring("Bearer ".Length).Trim();
            return anahtar.Length == 0 ? null : anahtar;
        }
    }
}
