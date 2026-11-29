// Kayıt formunun alanları. Entity (Kullanici) yerine ayrı bir sınıf kullanıyoruz,
// çünkü formda "şifre tekrar" gibi veritabanına yazılmayan alanlar var.
using System.ComponentModel.DataAnnotations;

namespace VetKlinik.ViewModels
{
    public class KayitViewModel
    {
        [Required(ErrorMessage = "Ad soyad zorunludur.")]
        [StringLength(100, ErrorMessage = "Ad soyad en fazla 100 karakter olabilir.")]
        [Display(Name = "Ad Soyad")]
        public string AdSoyad { get; set; } = string.Empty;

        [Required(ErrorMessage = "E-posta zorunludur.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi girin.")]
        [Display(Name = "E-posta")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Şifre zorunludur.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az 3 karakter olmalıdır.")]
        [DataType(DataType.Password)]
        [Display(Name = "Şifre")]
        public string Sifre { get; set; } = string.Empty;

        // Compare: iki alan aynı değilse form gönderilmez
        [Required(ErrorMessage = "Şifre tekrarı zorunludur.")]
        [Compare(nameof(Sifre), ErrorMessage = "Şifreler birbiriyle aynı değil.")]
        [DataType(DataType.Password)]
        [Display(Name = "Şifre (tekrar)")]
        public string SifreTekrar { get; set; } = string.Empty;
    }
}
