// Ondalıklı sayı alanları (Ücret, Kilo) için formdaki metni sayıya çeviren sınıf.
// Türkçede nokta binlik ayırıcıdır: hazır çevirici "750.50" yazısını sessizce 75050 yapar. Burada noktayı reddediyoruz.
using System.Globalization;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace VetKlinik.Data
{
    // Kullanım: özelliğin üstüne [ModelBinder(typeof(VirgulluSayiBinder))] yazılır
    public class VirgulluSayiBinder : IModelBinder
    {
        public Task BindModelAsync(ModelBindingContext context)
        {
            var sonuc = context.ValueProvider.GetValue(context.ModelName);
            var metin = sonuc.FirstValue;
            var alanAdi = context.ModelMetadata.DisplayName ?? context.ModelName;

            // Hata olursa form yeniden açıldığında kullanıcının yazdığı değer kutuda kalsın
            context.ModelState.SetModelValue(context.ModelName, sonuc);

            if (string.IsNullOrWhiteSpace(metin))
            {
                // decimal? alanlarda boşluğu [Required] yakalar; düz decimal alanda burada yakalamazsak 0 kaydedilirdi
                if (!context.ModelMetadata.IsReferenceOrNullableType)
                    context.ModelState.TryAddModelError(context.ModelName, $"{alanAdi} zorunludur.");
                return Task.CompletedTask;
            }

            if (metin.Contains('.'))
            {
                context.ModelState.TryAddModelError(context.ModelName, $"{alanAdi}: nokta kullanmayın, ondalık için virgül yazın (ör. 750,50).");
                return Task.CompletedTask;
            }

            if (decimal.TryParse(metin, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, new CultureInfo("tr-TR"), out var sayi))
                context.Result = ModelBindingResult.Success(sayi);
            else
                context.ModelState.TryAddModelError(context.ModelName, $"{alanAdi} alanına geçerli bir sayı girin.");

            return Task.CompletedTask;
        }
    }
}
