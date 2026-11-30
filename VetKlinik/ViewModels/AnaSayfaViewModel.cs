// Ana sayfanın veritabanından gelen bölümleri: hizmetler, hekimler ve klinik bilgisi.
using VetKlinik.Models;

namespace VetKlinik.ViewModels
{
    public class AnaSayfaViewModel
    {
        public List<Hizmet> Hizmetler { get; set; } = new();
        public List<Veteriner> Veterinerler { get; set; } = new();
        public Klinik? Klinik { get; set; }   // Seed çalışmadıysa boş olabilir
    }
}
