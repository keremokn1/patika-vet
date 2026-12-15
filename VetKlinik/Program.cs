using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Mcp;
using VetKlinik.Models;
using VetKlinik.Services;

var builder = WebApplication.CreateBuilder(args);

// MVC. Model bağlayıcının hazır İngilizce mesajlarından ("The field X must be a number.") Türkçe olanlarını kullanıyoruz.
builder.Services.AddControllersWithViews(options =>
{
    options.ModelBindingMessageProvider.SetValueMustBeANumberAccessor(alan => $"{alan} alanına geçerli bir sayı girin.");
    options.ModelBindingMessageProvider.SetAttemptedValueIsInvalidAccessor((deger, alan) => $"\"{deger}\", {alan} için geçerli bir değer değil.");
});

// Veritabanı: bağlantı dizesi appsettings.json'dan okunur. SQLite tek bir dosyadır, parola gerekmez.
var baglantiDizesi = builder.Configuration.GetConnectionString("VarsayilanBaglanti");
builder.Services.AddDbContext<UygulamaDbContext>(options => options.UseSqlite(baglantiDizesi));

// Identity: kullanıcılar Kullanici sınıfında, roller hazır IdentityRole sınıfında tutulur.
builder.Services.AddIdentity<Kullanici, IdentityRole>(options =>
    {
        // Ödevde admin şifresi "sau" olarak istendiği için şifre kurallarını gevşetiyoruz.
        // Varsayılan kurallar (en az 6 karakter, rakam, büyük harf, özel karakter) "sau"yu reddederdi.
        options.Password.RequiredLength = 3;
        options.Password.RequireDigit = false;
        options.Password.RequireUppercase = false;
        options.Password.RequireLowercase = false;
        options.Password.RequireNonAlphanumeric = false;
        options.Password.RequiredUniqueChars = 1;

        // Aynı e-postayla ikinci bir hesap açılamasın
        options.User.RequireUniqueEmail = true;
    })
    .AddEntityFrameworkStores<UygulamaDbContext>()
    .AddErrorDescriber<TurkceIdentityHatalari>();

// Giriş gerektiren sayfaya girişsiz gelen kullanıcı nereye yönlendirilsin?
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Hesap/Giris";
    options.AccessDeniedPath = "/Hesap/ErisimEngellendi";

    // API istekleri (/api/...) giriş sayfasına yönlendirilmesin: jQuery veya Postman HTML sayfası değil,
    // doğru durum kodunu beklemeli. Giriş yoksa 401, yetki yoksa 403 dönüyoruz; diğer sayfalarda eskisi gibi yönlendirme.
    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        else
            context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api"))
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
        else
            context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
});

// İş kuralı servisleri. Scoped: her istek için bir tane oluşur, DbContext ile aynı ömürde yaşar.
builder.Services.AddScoped<EvcilHayvanService>();
builder.Services.AddScoped<AsiService>();
builder.Services.AddScoped<RandevuService>();
builder.Services.AddScoped<RaporService>();
builder.Services.AddScoped<AcilUyariService>();

// MCP sunucusu: yapay zekâ asistanları (Claude Desktop, MCP Inspector) /mcp adresinden KlinikAraclari'ndaki araçları çağırır.
// Stateless: her istek kendi başına; sunucu oturum tutmaz, anahtar her istekte başlıkta gelir.
builder.Services.AddMcpServer()
    .WithHttpTransport(o => o.Stateless = true)
    .WithTools<KlinikAraclari>();
// Araçlar, isteği yapan kullanıcıyı (middleware'in koyduğu) HttpContext üzerinden okur
builder.Services.AddHttpContextAccessor();

var app = builder.Build();

// Uygulama açılırken veritabanını güncelle ve başlangıç verilerini (roller, admin, hizmetler...) ekle
using (var scope = app.Services.CreateScope())
{
    await SeedData.VerileriOlusturAsync(scope.ServiceProvider);
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

// Gövdesi boş hata yanıtlarında (ör. NotFound()) tarayıcı beyaz sayfa göstermesin diye
// istek bu sayfada yeniden çalıştırılır. Adres ve 404 durum kodu değişmez.
// /api istekleri hariç: API'ye HTML hata sayfası değil, sadece durum kodu (ve JSON) dönmeli.
app.UseWhen(context => !context.Request.Path.StartsWithSegments("/api"),
    dal => dal.UseStatusCodePagesWithReExecute("/Home/SayfaBulunamadi"));

app.UseHttpsRedirection();
// MapStaticAssets sadece derleme anında var olan dosyaları sunar.
// Kullanıcının sonradan yüklediği hayvan fotoğrafları (wwwroot/uploads) için UseStaticFiles da gerekli.
app.UseStaticFiles();
app.UseRouting();

// Önce "kimsin?" (Authentication), sonra "buna yetkin var mı?" (Authorization). Sıra önemli.
app.UseAuthentication();
app.UseAuthorization();

// /mcp istekleri için çerez yerine "Authorization: Bearer <MCP anahtarı>" kontrolü (Mcp/McpAnahtarMiddleware.cs)
app.UseMiddleware<McpAnahtarMiddleware>();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapMcp("/mcp");


app.Run();
