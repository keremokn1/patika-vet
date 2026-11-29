// Randevunun hangi aşamada olduğunu gösteren sabit liste.
// Veritabanında sayı olarak (0, 1, 2...) saklanır.
namespace VetKlinik.Models
{
    public enum RandevuDurumu
    {
        Bekliyor,     // Üye aldı, hekim/admin onayı bekleniyor
        Onaylandi,
        Reddedildi,
        Tamamlandi,   // Muayene yapıldı, not girildi
        IptalEdildi   // Üye kendisi iptal etti
    }
}
