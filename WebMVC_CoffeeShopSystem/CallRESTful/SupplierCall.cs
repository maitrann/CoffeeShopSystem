using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http.Headers;
using System.Net.Http;
using System.Web;
using WebMVC_CoffeeShopSystem.BaseURL;
using WebAPI_CoffeeShop.Utilities;
using System.Reflection;
using WebAPI_CoffeeShop.Models.ModelView;

namespace WebMVC_CoffeeShopSystem.CallRESTful
{
    public class SupplierCall
    {
        SupplierCall() { }
        private static SupplierCall instance = null;
        public static SupplierCall Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = new SupplierCall();
                }
                return instance;
            }
        }
        public Supplier RegiterSupplier(Supplier model)
        {
            Supplier prodInfo = new Supplier();
            using (var client = new HttpClient())
            {
                client.DefaultRequestHeaders.Clear(); WebMVC_CoffeeShopSystem.Utilities.ApiKey.Apply(client);
                client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                HttpResponseMessage Res = client.PostAsJsonAsync(supplierUrl.RegiterSupplier, model).GetAwaiter().GetResult();
                if (Res.IsSuccessStatusCode)
                {
                    var prodResponse = Res.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                    prodInfo = JsonConvert.DeserializeObject<Supplier>(prodResponse);
                }
                return prodInfo;
            }
        }
        public bool checkExistEmail(string emailRegis)
        {
            bool prodInfo = false;
            using (var client = new HttpClient())
            {
                client.DefaultRequestHeaders.Clear(); WebMVC_CoffeeShopSystem.Utilities.ApiKey.Apply(client);
                client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                HttpResponseMessage Res = client.GetAsync(supplierUrl.checkExistEmail + "?emailRegis=" + Uri.EscapeDataString(emailRegis ?? string.Empty)).GetAwaiter().GetResult();
                if (Res.IsSuccessStatusCode)
                {
                    var prodResponse = Res.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                    prodInfo = JsonConvert.DeserializeObject<bool>(prodResponse);
                }
                return prodInfo;
            }
        }
        public bool checkExistPhone(string phoneRegis)
        {
            bool prodInfo = false;
            using (var client = new HttpClient())
            {
                client.DefaultRequestHeaders.Clear(); WebMVC_CoffeeShopSystem.Utilities.ApiKey.Apply(client);
                client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                HttpResponseMessage Res = client.GetAsync(supplierUrl.checkExistPhone + "?phoneRegis=" + Uri.EscapeDataString(phoneRegis ?? string.Empty)).GetAwaiter().GetResult();
                if (Res.IsSuccessStatusCode)
                {
                    var prodResponse = Res.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                    prodInfo = JsonConvert.DeserializeObject<bool>(prodResponse);
                }
                return prodInfo;
            }
        }
        public bool checkPasswordWithEmail(string email, string password)
        {
            bool prodInfo = false;
            using (var client = new HttpClient())
            {
                client.DefaultRequestHeaders.Clear(); WebMVC_CoffeeShopSystem.Utilities.ApiKey.Apply(client);
                client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                HttpResponseMessage Res = client.GetAsync(supplierUrl.checkPasswordWithEmail + "?email=" + Uri.EscapeDataString(email ?? string.Empty) + "&password=" + Uri.EscapeDataString(password ?? string.Empty)).GetAwaiter().GetResult();
                if (Res.IsSuccessStatusCode)
                {
                    var prodResponse = Res.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                    prodInfo = JsonConvert.DeserializeObject<bool>(prodResponse);
                }
                return prodInfo;
            }
        }
        public SupplierView getSupplierLog(string email, string password)
        {
            SupplierView prodInfo = null;
            using (var client = new HttpClient())
            {
                client.DefaultRequestHeaders.Clear(); WebMVC_CoffeeShopSystem.Utilities.ApiKey.Apply(client);
                client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                HttpResponseMessage Res = client.GetAsync(supplierUrl.getSupplierLog + "?email=" + Uri.EscapeDataString(email ?? string.Empty) + "&password=" + Uri.EscapeDataString(password ?? string.Empty)).GetAwaiter().GetResult();
                if (Res.IsSuccessStatusCode)
                {
                    var prodResponse = Res.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                    prodInfo = JsonConvert.DeserializeObject<SupplierView>(prodResponse);
                }
                return prodInfo;
            }
        }
        public PasswordTokenResult CreatePasswordToken(string email, string purpose)
        {
            using (var client = new HttpClient())
            {
                client.DefaultRequestHeaders.Clear(); WebMVC_CoffeeShopSystem.Utilities.ApiKey.Apply(client);
                client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                HttpResponseMessage Res = client.PostAsJsonAsync(supplierUrl.CreatePasswordToken, new PasswordTokenRequest { email = email, purpose = purpose }).GetAwaiter().GetResult();
                if (!Res.IsSuccessStatusCode)
                {
                    return null;
                }
                return JsonConvert.DeserializeObject<PasswordTokenResult>(Res.Content.ReadAsStringAsync().GetAwaiter().GetResult());
            }
        }
        public bool ResetPassword(string token, string password)
        {
            using (var client = new HttpClient())
            {
                client.DefaultRequestHeaders.Clear(); WebMVC_CoffeeShopSystem.Utilities.ApiKey.Apply(client);
                client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                HttpResponseMessage Res = client.PostAsJsonAsync(supplierUrl.ResetPassword, new ResetPasswordRequest { token = token, password = password }).GetAwaiter().GetResult();
                return Res.IsSuccessStatusCode && JsonConvert.DeserializeObject<bool>(Res.Content.ReadAsStringAsync().GetAwaiter().GetResult());
            }
        }
        public bool IsPasswordTokenValid(string token)
        {
            if (string.IsNullOrWhiteSpace(token))
            {
                return false;
            }
            using (var client = new HttpClient())
            {
                client.DefaultRequestHeaders.Clear(); WebMVC_CoffeeShopSystem.Utilities.ApiKey.Apply(client);
                client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                HttpResponseMessage Res = client.GetAsync(supplierUrl.IsPasswordTokenValid + "?token=" + Uri.EscapeDataString(token)).GetAwaiter().GetResult();
                return Res.IsSuccessStatusCode && JsonConvert.DeserializeObject<bool>(Res.Content.ReadAsStringAsync().GetAwaiter().GetResult());
            }
        }
        public SupplierView GetSupplierById(int idSupplier)
        {
            SupplierView prodInfo = null;
            using (var client = new HttpClient())
            {
                client.DefaultRequestHeaders.Clear(); WebMVC_CoffeeShopSystem.Utilities.ApiKey.Apply(client);
                client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                HttpResponseMessage Res = client.GetAsync(supplierUrl.GetSupplierById + "?idSupplier=" + idSupplier).GetAwaiter().GetResult();
                if (Res.IsSuccessStatusCode)
                {
                    var prodResponse = Res.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                    prodInfo = JsonConvert.DeserializeObject<SupplierView>(prodResponse);
                }
                return prodInfo;
            }
        }
    }
}
