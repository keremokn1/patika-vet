// POST /api/randevular isteğinin gövdesi (JSON). [ApiController] bu kuralları otomatik kontrol eder;
// eksik alan varsa action hiç çalışmadan 400 döner.
using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Dtos
{
    public class RandevuOlusturDto
    {
        // int? + [Required]: alan JSON'da hiç gönderilmezse 0 kabul edilmesin, "zorunlu" hatası versin
        [Required(ErrorMessage = "Hayvan seçilmelidir.")]
        public int? EvcilHayvanId { get; set; }

        [Required(ErrorMessage = "Hizmet seçilmelidir.")]
        public int? HizmetId { get; set; }

        [Required(ErrorMessage = "Hekim seçilmelidir.")]
        public int? VeterinerId { get; set; }

        // Örnek: "2026-12-10T10:30:00"
        [Required(ErrorMessage = "Randevu tarihi ve saati zorunludur.")]
        public DateTime? Baslangic { get; set; }
    }
}
