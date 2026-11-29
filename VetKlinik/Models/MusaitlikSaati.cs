// Hekimin haftanın hangi günü, hangi saatler arasında çalıştığı.
// Randevu çakışma kontrolünde "randevu bu aralığın içinde mi?" sorusu bu tabloya sorulur.
using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models
{
    public class MusaitlikSaati
    {
        public int Id { get; set; }

        [Display(Name = "Veteriner")]
        public int VeterinerId { get; set; }
        public Veteriner? Veteriner { get; set; }

        // DayOfWeek .NET'in hazır enum'u (Sunday = 0, Monday = 1 ...)
        [Display(Name = "Gün")]
        public DayOfWeek Gun { get; set; }

        [Display(Name = "Başlangıç")]
        public TimeOnly Baslangic { get; set; }

        [Display(Name = "Bitiş")]
        public TimeOnly Bitis { get; set; }
    }
}
