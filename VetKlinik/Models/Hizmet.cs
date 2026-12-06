// Klinikte verilen hizmetler (muayene, aşı, kısırlaştırma...).
// Süre, randevunun bitiş saatini; ücret, randevunun fiyatını belirler.
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Data;

namespace VetKlinik.Models
{
    public class Hizmet
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Hizmet adı zorunludur.")]
        [StringLength(100)]
        [Display(Name = "Hizmet Adı")]
        public string Ad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Süre zorunludur.")]
        [Range(10, 480, ErrorMessage = "Süre 10 ile 480 dakika arasında olmalıdır.")]
        [Display(Name = "Süre (dakika)")]
        public int SureDakika { get; set; }

        [Required(ErrorMessage = "Ücret zorunludur.")]
        [Range(0, 100000, ErrorMessage = "Ücret 0 ile 100.000 TL arasında olmalıdır.")]
        [Display(Name = "Ücret (TL)")]
        [ModelBinder(typeof(VirgulluSayiBinder))]   // "750.50" → 75050 olmasın (bkz. VirgulluSayiBinder)
        public decimal Ucret { get; set; }

        [StringLength(500)]
        [Display(Name = "Açıklama")]
        public string? Aciklama { get; set; }

        // Çoka-çok: bu hizmeti verebilen hekimler (ara tabloyu EF Core kendisi oluşturur)
        public List<Veteriner> Veterinerler { get; set; } = new();

        public List<Randevu> Randevular { get; set; } = new();
    }
}
