// GET /api/veterinerler/uygun cevabındaki tek hekim ve o günkü boş saatleri ("09:00", "09:30" ...).
// Randevu Al sayfası ve Patika asistanı bu listeyi jQuery ile okur.
namespace VetKlinik.Dtos
{
    public class UygunHekimDto
    {
        public int VeterinerId { get; set; }
        public string AdSoyad { get; set; } = string.Empty;
        public List<string> Saatler { get; set; } = new();
    }
}
