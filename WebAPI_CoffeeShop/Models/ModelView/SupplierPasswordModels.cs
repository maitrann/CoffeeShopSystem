using System;

namespace WebAPI_CoffeeShop.Models.ModelView
{
    public class PasswordTokenRequest
    {
        public string email { get; set; }
        public string purpose { get; set; }
    }

    public class PasswordTokenResult
    {
        public string token { get; set; }
        public string email { get; set; }
        public string title { get; set; }
        public DateTime expiresAtUtc { get; set; }
    }

    public class ResetPasswordRequest
    {
        public string token { get; set; }
        public string password { get; set; }
    }
}
