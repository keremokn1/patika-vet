// MCP anahtarının üretilmesi ve veritabanında saklanacak özetinin (SHA-256) hesaplanması.
// Anahtarın kendisi veritabanına hiç yazılmaz; böylece veritabanı ele geçse bile anahtarlar ele geçmez.
using System.Security.Cryptography;
using System.Text;

namespace VetKlinik.Services
{
    public static class McpAnahtarYardimcisi
    {
        // RandomNumberGenerator: şifreleme için güvenli rastgele sayı üretici (Random sınıfı tahmin edilebilir).
        // 32 bayt = 256 bit rastgelelik → 64 karakterlik onaltılık (hex) metin.
        public static string YeniAnahtarUret()
        {
            var baytlar = RandomNumberGenerator.GetBytes(32);
            return Convert.ToHexString(baytlar).ToLowerInvariant();
        }

        // Aynı anahtar her zaman aynı özeti verir ama özetten anahtar geri bulunamaz.
        // Parolalardaki gibi tuz (salt) gerekmiyor: anahtar zaten tamamen rastgele, tahmin edilecek bir kelime değil.
        public static string Ozetle(string anahtar)
        {
            var ozet = SHA256.HashData(Encoding.UTF8.GetBytes(anahtar));
            return Convert.ToHexString(ozet).ToLowerInvariant();
        }
    }
}
