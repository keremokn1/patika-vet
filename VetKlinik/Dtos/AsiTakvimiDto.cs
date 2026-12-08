// GET /api/hayvanlar/{id}/asilar cevabı: bir hayvanın yapılmış aşıları ve bekleyen (yaklaşan / gecikmiş) dozları.
namespace VetKlinik.Dtos
{
    public class AsiTakvimiDto
    {
        public int HayvanId { get; set; }
        public string HayvanAdi { get; set; } = string.Empty;

        public List<AsiSatiriDto> Gecmis { get; set; } = new();     // yapılmış aşılar, en yenisi üstte
        public List<AsiSatiriDto> Yaklasan { get; set; } = new();   // tarihi gelmemiş veya geçmiş ama yapılmamış dozlar, en yakını üstte
    }
}
