// GET /api/veterinerler cevabındaki tek hekim. Entity'yi (Veteriner) doğrudan döndürmüyoruz:
// içinde KullaniciId, randevular gibi dışarıya açılmaması gereken alanlar ve döngüye giren ilişkiler var.
namespace VetKlinik.Dtos
{
    public class VeterinerDto
    {
        public int Id { get; set; }
        public string AdSoyad { get; set; } = string.Empty;
        public string UzmanlikAlani { get; set; } = string.Empty;

        // Sadece hizmet adları (Hizmet entity'sinin tamamı değil)
        public List<string> Hizmetler { get; set; } = new();
    }
}
