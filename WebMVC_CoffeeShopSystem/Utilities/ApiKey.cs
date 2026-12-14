using System.Configuration;
using System.Net.Http;

namespace WebMVC_CoffeeShopSystem.Utilities
{
    /// <summary>Adds the shared API key (appSetting "CafenaApiKey", from the git-ignored AppSettings.local.config) to calls to the Web API.</summary>
    public static class ApiKey
    {
        public const string HeaderName = "X-Cafena-Api-Key";

        public static void Apply(HttpClient client)
        {
            var key = ConfigurationManager.AppSettings["CafenaApiKey"];
            if (!string.IsNullOrWhiteSpace(key))
            {
                client.DefaultRequestHeaders.Remove(HeaderName);
                client.DefaultRequestHeaders.Add(HeaderName, key);
            }
        }
    }
}
