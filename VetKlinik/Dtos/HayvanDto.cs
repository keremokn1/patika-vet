// GET /api/hayvanlar cevabındaki tek hayvan. SahipId, fotoğraf yolu ve aşı/randevu listeleri dışarı açılmaz.
namespace VetKlinik.Dtos
{
    public class HayvanDto
    {
        public int Id { get; set; }
        public string Ad { get; set; } = string.Empty;
        public string Tur { get; set; } = string.Empty;
        public string? Irk { get; set; }
    }
}
