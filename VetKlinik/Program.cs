using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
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
});

// İş kuralı servisleri. Scoped: her istek için bir tane oluşur, DbContext ile aynı ömürde yaşar.
builder.Services.AddScoped<EvcilHayvanService>();
builder.Services.AddScoped<AsiService>();
builder.Services.AddScoped<RandevuService>();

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
app.UseStatusCodePagesWithReExecute("/Home/SayfaBulunamadi");

app.UseHttpsRedirection();
// MapStaticAssets sadece derleme anında var olan dosyaları sunar.
// Kullanıcının sonradan yüklediği hayvan fotoğrafları (wwwroot/uploads) için UseStaticFiles da gerekli.
app.UseStaticFiles();
app.UseRouting();

// Önce "kimsin?" (Authentication), sonra "buna yetkin var mı?" (Authorization). Sıra önemli.
app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
