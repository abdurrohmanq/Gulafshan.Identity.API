using Gulafshan.Identity.Domain.Primitives;

namespace Gulafshan.Identity.Domain.Errors;

public static class DomainErrors
{
    public static class User
    {
        public static readonly Error NotFound =
            Error.NotFound("User.NotFound", "Foydalanuvchi topilmadi.");

        public static readonly Error InvalidCredentials =
            Error.Unauthorized("User.InvalidCredentials", "Email yoki parol noto'g'ri.");

        public static readonly Error EmailAlreadyExists =
            Error.Conflict("User.EmailAlreadyExists", "Bu email allaqachon ro'yxatdan o'tgan.");

        public static readonly Error AccountDeactivated =
            Error.Unauthorized("User.AccountDeactivated", "Hisobingiz o'chirilgan.");

        public static readonly Error InvalidRefreshToken =
            Error.Unauthorized("User.InvalidRefreshToken", "Refresh token yaroqsiz yoki muddati o'tgan.");

        public static readonly Error EmailNotConfirmed =
            Error.Unauthorized("User.EmailNotConfirmed", "Email tasdiqlanmagan. Pochtangizni tekshiring.");
    }

    public static class Admin
    {
        public static readonly Error CannotRemoveSelf =
            Error.Conflict("Admin.CannotRemoveSelf", "O'zingizni adminlar ro'yxatidan o'chira olmaysiz.");
    }

    public static class Token
    {
        public static readonly Error InvalidAccessToken =
            Error.Unauthorized("Token.Invalid", "Access token yaroqsiz.");
    }

    public static class Google
    {
        public static readonly Error InvalidToken =
            Error.Unauthorized("Google.InvalidToken", "Google token yaroqsiz yoki muddati o'tgan.");
    }
}
