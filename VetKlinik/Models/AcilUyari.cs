// Patika asistanındaki "Kliniğe acil uyarı gönder" formundan gelen tek bir uyarı.
// Giriş yapmadan da gönderilebilir; nöbetçi hekim panelde görür ve telefondan geri arar.
using System.ComponentModel.DataAnnotations;

namespace VetKlinik.Models
{
    public class AcilUyari
    {
        public int Id { get; set; }

        // Zehirlenme, Nefes darlığı, Kanama... Geçerli değerler AcilUyariService.Durumlar listesinde
        [Required]
        [StringLength(30)]
        [Display(Name = "Durum")]
        public string Durum { get; set; } = string.Empty;

        // Sadece rakam olarak saklanır (ör. 05321234567); aynı numarayı tekrar tanımak için
        [Required]
        [StringLength(11)]
        [Display(Name = "Telefon")]
        public string Telefon { get; set; } = string.Empty;

        [StringLength(140)]
        [Display(Name = "Not")]
        public string? Not { get; set; }

        [Display(Name = "Gönderilme")]
        public DateTime Olusturma { get; set; }

        // Boşsa uyarı henüz görülmedi demektir; panelde şeritte bu uyarılar çıkar
        [Display(Name = "Görülme")]
        public DateTime? Gorulme { get; set; }

        // "Görüldü" butonuna basan admin veya hekimin hesabı
        public string? GorenKullaniciId { get; set; }
        public Kullanici? GorenKullanici { get; set; }
    }
}
