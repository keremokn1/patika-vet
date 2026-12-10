// API'nin döndürdüğü acil uyarı. Entity yerine bu sınıf döner; "kim gördü" gibi iç bilgiler dışarı çıkmaz.
namespace VetKlinik.Dtos
{
    public class AcilUyariDto
    {
        public int Id { get; set; }
        public string Durum { get; set; } = string.Empty;
        public string Telefon { get; set; } = string.Empty;          // tel: linki için sadece rakamlar
        public string TelefonGorunen { get; set; } = string.Empty;   // ekranda: "0532 111 11 11"
        public string? Not { get; set; }
        public DateTime Olusturma { get; set; }
    }
}
