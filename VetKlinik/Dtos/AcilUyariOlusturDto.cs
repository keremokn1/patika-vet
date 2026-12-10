// POST /api/acil-uyarilar isteğinin gövdesi (JSON). Boş alan kontrolü burada,
// durum listesi ve telefon biçimi gibi kurallar AcilUyariService'te.
using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Dtos
{
    public class AcilUyariOlusturDto
    {
        [Required(ErrorMessage = "Lütfen bir durum seçin.")]
        public string Durum { get; set; } = string.Empty;

        [Required(ErrorMessage = "Sizi arayabilmemiz için telefon numarası zorunludur.")]
        [StringLength(20, ErrorMessage = "Telefon numarası çok uzun.")]
        public string Telefon { get; set; } = string.Empty;

        [StringLength(140, ErrorMessage = "Not en fazla 140 karakter olabilir.")]
        public string? Not { get; set; }
    }
}
