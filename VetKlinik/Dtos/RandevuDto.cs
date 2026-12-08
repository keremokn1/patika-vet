// POST /api/randevular ve GET /api/randevular/{id} cevabı: oluşan randevunun özeti.
namespace VetKlinik.Dtos
{
    public class RandevuDto
    {
        public int Id { get; set; }
        public string HayvanAdi { get; set; } = string.Empty;
        public int VeterinerId { get; set; }
        public int HizmetId { get; set; }
        public DateTime Baslangic { get; set; }
        public DateTime Bitis { get; set; }
        public decimal Ucret { get; set; }
        public string Durum { get; set; } = string.Empty;   // "Bekliyor", "Onaylandı" ...
    }
}
