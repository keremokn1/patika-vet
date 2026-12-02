// Hekim ekleme / düzenleme formunun alanları.
// Entity yerine ayrı sınıf kullanıyoruz, çünkü formda veritabanında Veteriner tablosunda olmayan
// alanlar var: giriş hesabı için e-posta ve şifre, işaretlenen hizmetlerin id listesi.
using System.ComponentModel.DataAnnotations;
using VetKlinik.Models;

namespace VetKlinik.ViewModels
{
    public class VeterinerFormViewModel
    {
        // Sabit uzmanlık listesi: formdaki açılır liste buradan dolar, sunucu da gelen değeri buna göre kontrol eder
        public static readonly string[] UzmanlikAlanlari =
        {
            "Küçük Hayvan", "Egzotik Hayvan", "Cerrahi", "Dermatoloji", "Diş", "Genel"
        };

        public int Id { get; set; }

        [Required(ErrorMessage = "Ad soyad zorunludur.")]
        [StringLength(100, ErrorMessage = "Ad soyad en fazla 100 karakter olabilir.")]
        [Display(Name = "Ad Soyad")]
        public string AdSoyad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Uzmanlık alanı seçin.")]
        [Display(Name = "Uzmanlık Alanı")]
        public string UzmanlikAlani { get; set; } = string.Empty;

        // Hekimin giriş hesabının e-postası. Düzenlemede değiştirilmez, sadece gösterilir.
        [Required(ErrorMessage = "E-posta zorunludur.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
        [Display(Name = "Giriş E-postası")]
        public string Email { get; set; } = string.Empty;

        // Sadece ekleme formunda var. [Required] koymadık çünkü düzenlemede boş gelir;
        // eklemede boş olup olmadığını controller kontrol ediyor.
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az 3 karakter olmalıdır.")]
        [DataType(DataType.Password)]
        [Display(Name = "Giriş Şifresi")]
        public string? Sifre { get; set; }

        // İşaretlenen checkbox'ların value değerleri (hizmet id'leri) bu listeye dolar
        [Display(Name = "Verebildiği Hizmetler")]
        public List<int> SecilenHizmetIdleri { get; set; } = new();

        // Checkbox listesini çizmek için tüm hizmetler (formdan geri gelmez, controller doldurur)
        public List<Hizmet> TumHizmetler { get; set; } = new();
    }
}
