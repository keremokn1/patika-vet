// Klinikte çalışan hekim. Giriş yapabilmesi için bir Kullanici hesabına bağlıdır.
using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models
{
    public class Veteriner
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Ad soyad zorunludur.")]
        [StringLength(100)]
        [Display(Name = "Ad Soyad")]
        public string AdSoyad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
        [StringLength(50)]
        [Display(Name = "Uzmanlık Alanı")]
        public string UzmanlikAlani { get; set; } = string.Empty;

        // Hekimin giriş hesabı. Boş olabilir: önce hekim kaydı açılıp hesap sonra bağlanabilir.
        [Display(Name = "Kullanıcı Hesabı")]
        public string? KullaniciId { get; set; }
        public Kullanici? Kullanici { get; set; }

        // Çoka-çok: hekimin verebildiği hizmetler
        public List<Hizmet> Hizmetler { get; set; } = new();

        public List<MusaitlikSaati> MusaitlikSaatleri { get; set; } = new();

        public List<Randevu> Randevular { get; set; } = new();
    }
}
