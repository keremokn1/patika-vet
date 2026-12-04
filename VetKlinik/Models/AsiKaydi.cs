// Bir hayvana yapılmış tek bir aşı. SonrakiDozTarihi ile "yaklaşan aşılar" listesi çıkarılır.
// IValidatableObject: iki tarihi birbiriyle karşılaştıran kuralı tek bir attribute ile yazamadığımız için kullanıyoruz.
using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models
{
    public class AsiKaydi : IValidatableObject
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Bir hayvan seçin.")]
        [Display(Name = "Evcil Hayvan")]
        public int EvcilHayvanId { get; set; }
        public EvcilHayvan? EvcilHayvan { get; set; }

        [Required(ErrorMessage = "Aşı adı zorunludur.")]
        [StringLength(100, ErrorMessage = "Aşı adı en fazla 100 karakter olabilir.")]
        [Display(Name = "Aşı Adı")]
        public string AsiAdi { get; set; } = string.Empty;

        [Required(ErrorMessage = "Yapılma tarihi zorunludur.")]
        [DataType(DataType.Date)]
        [Display(Name = "Yapılma Tarihi")]
        public DateTime YapilmaTarihi { get; set; }

        // Boş olabilir: bazı aşılar tek dozdur, tekrarı yoktur
        [DataType(DataType.Date)]
        [Display(Name = "Sonraki Doz Tarihi")]
        public DateTime? SonrakiDozTarihi { get; set; }

        // ModelState.IsValid kontrol edilirken (attribute'lar geçtikten sonra) otomatik çalışır
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (YapilmaTarihi.Date > DateTime.Today)
                yield return new ValidationResult("Yapılma tarihi bugünden sonra olamaz.", new[] { nameof(YapilmaTarihi) });

            if (SonrakiDozTarihi != null && SonrakiDozTarihi.Value.Date < YapilmaTarihi.Date)
                yield return new ValidationResult("Sonraki doz tarihi, yapılma tarihinden önce olamaz.", new[] { nameof(SonrakiDozTarihi) });
        }
    }
}
