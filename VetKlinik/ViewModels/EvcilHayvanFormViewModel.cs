// Evcil hayvan ekleme/düzenleme formu. Entity yerine bunu kullanıyoruz:
// SahipId formdan gelmesin (kullanıcı başkası adına hayvan ekleyemesin) ve fotoğraf dosyası (IFormFile) taşınabilsin.
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Data;

namespace VetKlinik.ViewModels
{
    public class EvcilHayvanFormViewModel
    {
        // Türler açılır listeden seçilir; serbest yazıda "kedi", "Kedi ", "KEDİ" gibi farklı yazımlar olurdu
        public static readonly string[] Turler = { "Kedi", "Köpek", "Kuş", "Tavşan", "Hamster", "Sürüngen", "Diğer" };

        public int Id { get; set; }

        [Required(ErrorMessage = "Hayvanın adı zorunludur.")]
        [StringLength(50, ErrorMessage = "Ad en fazla 50 karakter olabilir.")]
        [Display(Name = "Adı")]
        public string Ad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Tür seçin.")]
        [Display(Name = "Tür")]
        public string Tur { get; set; } = string.Empty;

        [StringLength(50, ErrorMessage = "Irk en fazla 50 karakter olabilir.")]
        [Display(Name = "Irk")]
        public string? Irk { get; set; }

        // DateTime? (boş olabilir): boş bırakılırsa 01.01.0001 yerine "zorunlu" hatası görünsün
        [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
        [DataType(DataType.Date)]
        [Display(Name = "Doğum Tarihi")]
        public DateTime? DogumTarihi { get; set; }

        [Required(ErrorMessage = "Kilo zorunludur.")]
        [Range(0.05, 150, ErrorMessage = "Kilo 0,05 ile 150 kg arasında olmalıdır.")]
        [Display(Name = "Kilo (kg)")]
        [ModelBinder(typeof(VirgulluSayiBinder))]   // "4.5" → 45 kg olmasın (bkz. VirgulluSayiBinder)
        public decimal? Kilo { get; set; }

        [Display(Name = "Fotoğraf")]
        public IFormFile? Fotograf { get; set; }

        // Düzenlemede mevcut fotoğrafı göstermek için (sadece görüntü; kaydederken veritabanındaki değer kullanılır)
        public string? MevcutFotografYolu { get; set; }
    }
}
