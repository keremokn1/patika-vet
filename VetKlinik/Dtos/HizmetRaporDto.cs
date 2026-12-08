// GET /api/raporlar/hizmetler cevabındaki tek satır: bir hizmet türü için randevu sayısı ve tamamlanan randevuların cirosu.
namespace VetKlinik.Dtos
{
    public class HizmetRaporDto
    {
        public string HizmetAdi { get; set; } = string.Empty;

        // Reddedilen ve iptal edilenler hariç bütün randevular (bekleyen, onaylı, tamamlanan)
        public int RandevuSayisi { get; set; }

        // Sadece "Tamamlandı" randevuların ücret toplamı. Adı bunu açıkça söylesin diye "Ciro" değil:
        // onaylı ama henüz yapılmamış randevunun parası alınmadı, ciroya girmez.
        public decimal TamamlananCiro { get; set; }
    }
}
