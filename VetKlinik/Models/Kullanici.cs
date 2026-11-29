// Sisteme giriş yapan herkes (Admin, Veteriner, Üye).
// IdentityUser'dan türediği için e-posta, şifre özeti gibi alanlar hazır gelir; biz sadece eksikleri ekliyoruz.
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VetKlinik.Models
{
    public class Kullanici : IdentityUser
    {
        [Required(ErrorMessage = "Ad soyad zorunludur.")]
        [StringLength(100)]
        [Display(Name = "Ad Soyad")]
        public string AdSoyad { get; set; } = string.Empty;

        // Yapay zekâ asistanının (MCP) bu kullanıcı adına bağlanması için kişisel anahtar.
        // Kullanıcı profilinden oluşturana kadar boştur.
        [StringLength(64)]
        [Display(Name = "MCP Anahtarı")]
        public string? McpAnahtari { get; set; }

        // Bu kullanıcının sahibi olduğu evcil hayvanlar
        public List<EvcilHayvan> EvcilHayvanlar { get; set; } = new();
    }
}
