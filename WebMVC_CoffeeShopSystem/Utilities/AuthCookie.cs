using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Web;
using System.Web.Security;

namespace WebMVC_CoffeeShopSystem.Utilities
{
    /// <summary>
    /// Signed and encrypted sign-in cookies.
    ///
    /// The browser only ever holds "cafena_auth" / "cafena_supplier", protected with the ASP.NET machine key.
    /// At the start of every request <see cref="RestoreLegacyCookies"/> drops any "userInfo" / "supplierInfo"
    /// cookie the browser sent (it could be forged) and, when the protected cookie is valid, puts a trusted
    /// "userInfo" / "supplierInfo" cookie into the request so the existing controllers and views keep working.
    /// </summary>
    public static class AuthCookie
    {
        public const string UserCookie = "cafena_auth";
        public const string SupplierCookie = "cafena_supplier";
        public const string LegacyUserCookie = "userInfo";
        public const string LegacySupplierCookie = "supplierInfo";
        private const string ExpiryKey = "__exp";
        private static readonly TimeSpan Lifetime = TimeSpan.FromDays(7);

        public static void SignInUser(HttpResponseBase response, HttpRequestBase request, int userId, string userName)
        {
            Issue(response, request, UserCookie, new Dictionary<string, string>
            {
                { "userId", userId.ToString() },
                { "userName", userName ?? "" },
            });
        }

        public static void SignInSupplier(HttpResponseBase response, HttpRequestBase request, int supplierId, string supplierEmail)
        {
            Issue(response, request, SupplierCookie, new Dictionary<string, string>
            {
                { "supplierId", supplierId.ToString() },
                { "supplierEmail", supplierEmail ?? "" },
            });
        }

        /// <summary>Removes the user's sign-in (both the protected cookie and any old plain cookie).</summary>
        public static void SignOutUser(HttpResponseBase response, HttpRequestBase request)
        {
            Expire(response, request, UserCookie);
            Expire(response, request, LegacyUserCookie);
        }

        public static void SignOutSupplier(HttpResponseBase response, HttpRequestBase request)
        {
            Expire(response, request, SupplierCookie);
            Expire(response, request, LegacySupplierCookie);
        }

        /// <summary>Called from Application_BeginRequest. Never trusts the plain cookies sent by the browser.</summary>
        public static void RestoreLegacyCookies(HttpRequest request)
        {
            Restore(request, UserCookie, LegacyUserCookie);
            Restore(request, SupplierCookie, LegacySupplierCookie);
        }

        private static void Restore(HttpRequest request, string protectedName, string legacyName)
        {
            while (request.Cookies.AllKeys.Contains(legacyName))
            {
                request.Cookies.Remove(legacyName);
            }
            var cookie = request.Cookies[protectedName];
            var values = cookie == null ? null : Read(cookie.Value, protectedName);
            if (values == null)
            {
                return;
            }
            var legacy = new HttpCookie(legacyName);
            foreach (var pair in values)
            {
                legacy[pair.Key] = pair.Value;
            }
            request.Cookies.Add(legacy);
        }

        private static void Issue(HttpResponseBase response, HttpRequestBase request, string name, Dictionary<string, string> values)
        {
            values[ExpiryKey] = DateTime.UtcNow.Add(Lifetime).Ticks.ToString();
            var payload = string.Join("&", values.Select(p => HttpUtility.UrlEncode(p.Key) + "=" + HttpUtility.UrlEncode(p.Value)));
            var protectedBytes = MachineKey.Protect(Encoding.UTF8.GetBytes(payload), Purpose(name));
            response.Cookies.Add(new HttpCookie(name, HttpServerUtility.UrlTokenEncode(protectedBytes))
            {
                HttpOnly = true,
                Secure = request.IsSecureConnection,
                SameSite = SameSiteMode.Lax,
                Expires = DateTime.Now.Add(Lifetime),
            });
        }

        private static Dictionary<string, string> Read(string value, string name)
        {
            if (string.IsNullOrEmpty(value))
            {
                return null;
            }
            try
            {
                var bytes = MachineKey.Unprotect(HttpServerUtility.UrlTokenDecode(value), Purpose(name));
                if (bytes == null)
                {
                    return null;
                }
                var parsed = HttpUtility.ParseQueryString(Encoding.UTF8.GetString(bytes));
                var values = parsed.AllKeys.Where(k => k != null).ToDictionary(k => k, k => parsed[k]);
                long ticks;
                if (!values.ContainsKey(ExpiryKey) || !long.TryParse(values[ExpiryKey], out ticks) || ticks < DateTime.UtcNow.Ticks)
                {
                    return null;
                }
                values.Remove(ExpiryKey);
                return values;
            }
            catch (Exception)
            {
                // Tampered, truncated or made with another machine key.
                return null;
            }
        }

        private static void Expire(HttpResponseBase response, HttpRequestBase request, string name)
        {
            response.Cookies.Add(new HttpCookie(name, "")
            {
                HttpOnly = true,
                Secure = request.IsSecureConnection,
                SameSite = SameSiteMode.Lax,
                Expires = DateTime.Now.AddDays(-1),
            });
        }

        private static string Purpose(string name)
        {
            return "Cafena.AuthCookie." + name;
        }
    }
}
