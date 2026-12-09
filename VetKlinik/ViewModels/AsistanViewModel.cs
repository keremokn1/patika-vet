// Patika asistan sayfasının ihtiyaç duyduğu klinik bilgileri (telefon, adres, harita linki).
// Bilgiler veritabanındaki tek Klinik kaydından gelir; sayfada sabit yazılmaz, admin değiştirince sayfa da değişir.
namespace VetKlinik.ViewModels
{
    public class AsistanViewModel
    {
        public string KlinikAdi { get; set; } = string.Empty;
        public string Telefon { get; set; } = string.Empty;   // ekranda görünen hali: "0264 555 12 34"
        public string Adres { get; set; } = string.Empty;
        public string CalismaSaatleri { get; set; } = string.Empty;   // "09:00 – 19:00"

        // Hemen ara linki: "tel:+902645551234". Telefondaki boşlukları atıp başa ülke kodunu ekliyoruz.
        public string TelefonLinki
        {
            get
            {
                var rakamlar = new string(Telefon.Where(char.IsDigit).ToArray());
                if (rakamlar.StartsWith("0"))
                    rakamlar = "90" + rakamlar.Substring(1);   // 0264... → 90264...
                return "tel:+" + rakamlar;
            }
        }

        // Yol tarifi linki: Google Haritalar'da klinik adı + adres aranır
        public string HaritaLinki =>
            "https://www.google.com/maps/search/?api=1&query=" + Uri.EscapeDataString(KlinikAdi + " " + Adres);
    }
}
