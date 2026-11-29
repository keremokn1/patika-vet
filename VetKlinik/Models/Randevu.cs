// Hangi hayvanın, hangi hekime, hangi hizmet için, ne zaman geleceğini tutar.
// Bitis ve Ucret randevu alınırken hizmetten hesaplanıp kopyalanır (bkz. yorumlar).
using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models
{
    public class Randevu
    {
        public int Id { get; set; }

        [Display(Name = "Evcil Hayvan")]
        public int EvcilHayvanId { get; set; }
        public EvcilHayvan? EvcilHayvan { get; set; }

        [Display(Name = "Veteriner")]
        public int VeterinerId { get; set; }
        public Veteriner? Veteriner { get; set; }

        [Display(Name = "Hizmet")]
        public int HizmetId { get; set; }
        public Hizmet? Hizmet { get; set; }

        [Display(Name = "Başlangıç")]
        public DateTime Baslangic { get; set; }

        // Baslangic + Hizmet.SureDakika. Ayrıca saklıyoruz ki çakışma sorgusu basit kalsın.
        [Display(Name = "Bitiş")]
        public DateTime Bitis { get; set; }

        // Randevu anındaki hizmet ücretinin kopyası: sonradan fiyat değişirse eski randevu etkilenmez
        [Display(Name = "Ücret (TL)")]
        public decimal Ucret { get; set; }

        [Display(Name = "Durum")]
        public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

        [StringLength(1000)]
        [Display(Name = "Muayene Notu")]
        public string? MuayeneNotu { get; set; }
    }
}
