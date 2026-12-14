// 08 / YÖNETİM PANELİ sayfasının verisi: üstteki 4 istatistik kartı ve altındaki bekleyen randevular tablosu.
using VetKlinik.Models;

namespace VetKlinik.ViewModels
{
    public class YonetimPaneliViewModel
    {
        public int BekleyenSayisi { get; set; }        // onay bekleyen randevu
        public int BugunkuSayisi { get; set; }         // bugünkü randevu (reddedilen/iptal hariç)
        public int HekimSayisi { get; set; }
        public decimal BuAyTamamlananCiro { get; set; } // bu ay tamamlanan randevuların ücret toplamı

        public List<Randevu> Bekleyenler { get; set; } = new List<Randevu>();
    }
}
