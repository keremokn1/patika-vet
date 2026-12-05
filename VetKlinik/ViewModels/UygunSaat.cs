// Randevu alınabilecek tek bir boş saat: hangi hekim, hangi saat. RandevuService.UygunSaatlerAsync bu satırları üretir.
namespace VetKlinik.ViewModels
{
    public class UygunSaat
    {
        public UygunSaat(int veterinerId, string veterinerAdSoyad, DateTime baslangic)
        {
            VeterinerId = veterinerId;
            VeterinerAdSoyad = veterinerAdSoyad;
            Baslangic = baslangic;
        }

        public int VeterinerId { get; set; }
        public string VeterinerAdSoyad { get; set; }
        public DateTime Baslangic { get; set; }

        // Formdaki saat kutucuğunun değeri: hem hekimi hem saati tek bir seçenekte taşır ("3|10:30").
        // Böylece kullanıcı, başka bir hekimin saatini yanlış hekimle seçemez.
        public string SecimDegeri => $"{VeterinerId}|{Baslangic:HH:mm}";
    }
}
