// Üyenin kliniğe getirdiği hayvan. SahipId ile hangi kullanıcıya ait olduğu tutulur;
// sahiplik kontrolü (başkasının hayvanını görememe) bu alana göre yapılır.
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VetKlinik.Models
{
    public class EvcilHayvan
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Hayvanın adı zorunludur.")]
        [StringLength(50)]
        [Display(Name = "Adı")]
        public string Ad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Tür zorunludur.")]
        [StringLength(30)]
        [Display(Name = "Tür")]
        public string Tur { get; set; } = string.Empty;   // Kedi, Köpek, Kuş...

        [StringLength(50)]
        [Display(Name = "Irk")]
        public string? Irk { get; set; }

        // Yaş yerine doğum tarihi tutuyoruz; yaş her yıl değişir, doğum tarihi değişmez
        [DataType(DataType.Date)]
        [Display(Name = "Doğum Tarihi")]
        public DateTime DogumTarihi { get; set; }

        [Range(0.05, 150, ErrorMessage = "Kilo 0,05 ile 150 kg arasında olmalıdır.")]
        [Display(Name = "Kilo (kg)")]
        public decimal Kilo { get; set; }

        // Fotoğrafın kendisi değil, wwwroot/uploads içindeki dosya yolu saklanır
        [StringLength(200)]
        [Display(Name = "Fotoğraf")]
        public string? FotografYolu { get; set; }

        [Display(Name = "Sahibi")]
        public string SahipId { get; set; } = string.Empty;
        public Kullanici? Sahip { get; set; }

        public List<AsiKaydi> AsiKayitlari { get; set; } = new();

        public List<Randevu> Randevular { get; set; } = new();

        // Kartlarda görünen yaş ("8 aylık", "3 yaşında"). Doğum tarihinden her seferinde hesaplanır;
        // [NotMapped] olduğu için veritabanında sütunu yoktur.
        [NotMapped]
        public string YasMetni
        {
            get
            {
                var bugun = DateTime.Today;
                int ay = (bugun.Year - DogumTarihi.Year) * 12 + bugun.Month - DogumTarihi.Month;
                if (bugun.Day < DogumTarihi.Day) ay--;   // bu ayki doğum günü henüz gelmediyse

                if (ay < 1) return "1 aylıktan küçük";
                if (ay < 12) return $"{ay} aylık";
                return $"{ay / 12} yaşında";
            }
        }
    }
}
