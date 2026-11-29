// Bir hayvana yapılmış tek bir aşı. SonrakiDozTarihi ile "yaklaşan aşılar" listesi çıkarılır.
using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models
{
    public class AsiKaydi
    {
        public int Id { get; set; }

        [Display(Name = "Evcil Hayvan")]
        public int EvcilHayvanId { get; set; }
        public EvcilHayvan? EvcilHayvan { get; set; }

        [Required(ErrorMessage = "Aşı adı zorunludur.")]
        [StringLength(100)]
        [Display(Name = "Aşı Adı")]
        public string AsiAdi { get; set; } = string.Empty;

        [DataType(DataType.Date)]
        [Display(Name = "Yapılma Tarihi")]
        public DateTime YapilmaTarihi { get; set; }

        // Boş olabilir: bazı aşılar tek dozdur, tekrarı yoktur
        [DataType(DataType.Date)]
        [Display(Name = "Sonraki Doz Tarihi")]
        public DateTime? SonrakiDozTarihi { get; set; }
    }
}
