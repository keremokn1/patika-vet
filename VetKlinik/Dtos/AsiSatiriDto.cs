// Aşı takvimindeki tek satır (AsiTakvimiDto'nun içinde kullanılır).
namespace VetKlinik.Dtos
{
    public class AsiSatiriDto
    {
        public string AsiAdi { get; set; } = string.Empty;
        public DateTime Tarih { get; set; }

        // "Yapildi", "Yaklasan" veya "Gecikmis": JSON'da sayı (0, 1, 2) yerine okunur metin olsun
        public string Durum { get; set; } = string.Empty;
    }
}
