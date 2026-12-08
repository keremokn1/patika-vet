// GET /api/hizmetler cevabındaki tek hizmet. Entity yerine DTO: Randevular ve Veterinerler
// listeleri gibi ilişkiler JSON'a girmesin (hem gereksiz veri hem de döngüye giren ilişki).
namespace VetKlinik.Dtos
{
    public class HizmetDto
    {
        public int Id { get; set; }
        public string Ad { get; set; } = string.Empty;
        public int SureDakika { get; set; }
        public decimal Ucret { get; set; }
        public string? Aciklama { get; set; }
    }
}
