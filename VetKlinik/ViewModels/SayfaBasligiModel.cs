// İç sayfaların üstündeki "03 / RANDEVULARIM — Randevularım." başlığı için gereken bilgiler.
// _SayfaBasligi partial'ına bu sınıf gönderilir.
namespace VetKlinik.ViewModels
{
    public class SayfaBasligiModel
    {
        public string? Numara { get; set; }        // "03" (boşsa numara gösterilmez)
        public string Etiket { get; set; } = "";    // "RANDEVULARIM"
        public string Baslik { get; set; } = "";    // "Randevularım."
    }
}
