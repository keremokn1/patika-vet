// Identity'nin hata mesajları varsayılan olarak İngilizce gelir.
// Kullanıcının görebileceği mesajları Türkçeye çeviriyoruz.
using Microsoft.AspNetCore.Identity;

namespace VetKlinik.Data
{
    public class TurkceIdentityHatalari : IdentityErrorDescriber
    {
        public override IdentityError DuplicateEmail(string email)
        {
            return new IdentityError { Code = nameof(DuplicateEmail), Description = $"{email} adresiyle zaten bir hesap var." };
        }

        // Kullanıcı adı olarak e-postayı kullandığımız için bu mesaj da e-posta hakkında
        public override IdentityError DuplicateUserName(string userName)
        {
            return new IdentityError { Code = nameof(DuplicateUserName), Description = $"{userName} adresiyle zaten bir hesap var." };
        }

        public override IdentityError InvalidEmail(string? email)
        {
            return new IdentityError { Code = nameof(InvalidEmail), Description = "Geçerli bir e-posta adresi girin." };
        }

        public override IdentityError PasswordTooShort(int length)
        {
            return new IdentityError { Code = nameof(PasswordTooShort), Description = $"Şifre en az {length} karakter olmalıdır." };
        }
    }
}
