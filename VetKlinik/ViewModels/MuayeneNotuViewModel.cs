// Randevuyu "Tamamlandı" yaparken hekimin doldurduğu muayene notu formu.
using System.ComponentModel.DataAnnotations;
using VetKlinik.Models;

namespace VetKlinik.ViewModels
{
    public class MuayeneNotuViewModel
    {
        public int RandevuId { get; set; }

        [Required(ErrorMessage = "Muayene notu zorunludur.")]
        [StringLength(1000, MinimumLength = 5, ErrorMessage = "Muayene notu 5 ile 1000 karakter arasında olmalıdır.")]
        [Display(Name = "Muayene Notu")]
        public string MuayeneNotu { get; set; } = string.Empty;

        // Sadece sayfanın üstünde randevu bilgisini (hayvan, hizmet, saat) göstermek için; formdan gelmez
        public Randevu? Randevu { get; set; }
    }
}
