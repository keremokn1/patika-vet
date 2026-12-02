// Hekimin haftanın hangi günü, hangi saatler arasında çalıştığı.
// Randevu çakışma kontrolünde "randevu bu aralığın içinde mi?" sorusu bu tabloya sorulur.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Globalization;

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

        // Ekranda "Pazartesi" gibi Türkçe gün adı göstermek için. [NotMapped]: veritabanında sütunu yok, hesaplanır.
        [NotMapped]
        public string GunAdi => new CultureInfo("tr-TR").DateTimeFormat.GetDayName(Gun);

        // Listeyi Pazartesi'den başlatmak için sıra numarası (DayOfWeek'te Pazar = 0 olduğu için kaydırıyoruz)
        [NotMapped]
        public int GunSirasi => ((int)Gun + 6) % 7;
    }
}
