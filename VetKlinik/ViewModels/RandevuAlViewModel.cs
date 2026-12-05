// "06 / Randevu Al" sayfasının formu: hayvan, hizmet, tarih ve seçilen hekim+saat.
// Sayfadaki açılır listeler ve bulunan boş saatler de bu sınıfla view'a taşınır.
using System.ComponentModel.DataAnnotations;
using VetKlinik.Models;

namespace VetKlinik.ViewModels
{
    public class RandevuAlViewModel
    {
        [Required(ErrorMessage = "Bir hayvan seçin.")]
        [Display(Name = "Evcil Hayvan")]
        public int? EvcilHayvanId { get; set; }

        [Required(ErrorMessage = "Bir hizmet seçin.")]
        [Display(Name = "Hizmet")]
        public int? HizmetId { get; set; }

        [Required(ErrorMessage = "Bir tarih seçin.")]
        [DataType(DataType.Date)]
        [Display(Name = "Tarih")]
        public DateTime? Tarih { get; set; }

        // Seçilen saat kutucuğunun değeri, ör. "3|10:30" (hekim id | saat). Bkz. UygunSaat.SecimDegeri
        [Required(ErrorMessage = "Listeden bir saat seçin.")]
        [Display(Name = "Hekim ve Saat")]
        public string? Secim { get; set; }

        // ----- Sadece ekranda göstermek için (formdan gelmez) -----
        public List<EvcilHayvan> Hayvanlar { get; set; } = new();
        public List<Hizmet> Hizmetler { get; set; } = new();
        public List<UygunSaat> UygunSaatler { get; set; } = new();

        // Hizmet ve tarih seçilip "Uygun saatleri göster" butonuna basıldı mı? (3. adım ancak o zaman görünür)
        public bool SaatlerArandi { get; set; }
    }
}
