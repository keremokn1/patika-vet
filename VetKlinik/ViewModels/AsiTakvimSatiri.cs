// Aşı takvimindeki (dikey zaman çizgisi) tek bir satır. AsiService.TakvimAsync bu satırları üretir.
namespace VetKlinik.ViewModels
{
    // Gecmis: yapılmış aşı · Yaklasan: sonraki dozun tarihi gelmedi · Gecikmis: tarihi geçti ama yapılmadı
    public enum AsiDurumu
    {
        Gecmis,
        Yaklasan,
        Gecikmis
    }

    public class AsiTakvimSatiri
    {
        public AsiTakvimSatiri(int kayitId, string asiAdi, DateTime tarih, AsiDurumu durum)
        {
            KayitId = kayitId;
            AsiAdi = asiAdi;
            Tarih = tarih;
            Durum = durum;
        }

        public int KayitId { get; set; }   // satırın geldiği aşı kaydı (Düzenle linki için)
        public string AsiAdi { get; set; }
        public DateTime Tarih { get; set; }
        public AsiDurumu Durum { get; set; }
    }
}
