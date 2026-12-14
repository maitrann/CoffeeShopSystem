using System.Configuration;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace WebAPI_CoffeeShop
{
    /// <summary>
    /// The API is only called server-to-server by the MVC site. Every request must carry the shared key
    /// (appSetting "CafenaApiKey", kept in the git-ignored AppSettings.local.config) in the X-Cafena-Api-Key header.
    /// Without a configured key the API refuses everything (fails closed).
    /// </summary>
    public class ApiKeyHandler : DelegatingHandler
    {
        public const string HeaderName = "X-Cafena-Api-Key";

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var expected = ConfigurationManager.AppSettings["CafenaApiKey"];
            if (string.IsNullOrWhiteSpace(expected))
            {
                return Task.FromResult(request.CreateErrorResponse(HttpStatusCode.ServiceUnavailable, "API key is not configured."));
            }
            var sent = request.Headers.Contains(HeaderName) ? request.Headers.GetValues(HeaderName).FirstOrDefault() : null;
            if (!FixedTimeEquals(sent, expected))
            {
                return Task.FromResult(request.CreateErrorResponse(HttpStatusCode.Unauthorized, "Missing or invalid API key."));
            }
            return base.SendAsync(request, cancellationToken);
        }

        private static bool FixedTimeEquals(string a, string b)
        {
            if (a == null || b == null)
            {
                return false;
            }
            using (var sha = SHA256.Create())
            {
                var x = sha.ComputeHash(Encoding.UTF8.GetBytes(a));
                var y = sha.ComputeHash(Encoding.UTF8.GetBytes(b));
                var diff = 0;
                for (var i = 0; i < x.Length; i++)
                {
                    diff |= x[i] ^ y[i];
                }
                return diff == 0;
            }
        }
    }
}
