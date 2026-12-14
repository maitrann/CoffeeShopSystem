using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http.Headers;
using System.Net.Http;
using System.Web;
using WebAPI_CoffeeShop.Models.ModelView;
using WebMVC_CoffeeShopSystem.BaseURL;
using System.Web.Helpers;
using PayPal.Api;
using WebAPI_CoffeeShop.Utilities;

namespace WebMVC_CoffeeShopSystem.CallRESTful
{
    public class AccountCall
    {
        AccountCall() { }
        private static AccountCall instance = null;
        public static AccountCall Instance
        {
            get
            {
                if (instance == null)
                {
                    instance = new AccountCall();
                }
                return instance;
            }
        }
        public bool CheckAccountExistUsername(string username)
        {
            bool prodInfo = true;
            using (var client = new HttpClient())
            {
                client.DefaultRequestHeaders.Clear(); WebMVC_CoffeeShopSystem.Utilities.ApiKey.Apply(client);
                client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                HttpResponseMessage Res = client.GetAsync(accountUrl.CheckAccountExistUsername + "?username=" + Uri.EscapeDataString(username ?? string.Empty)).GetAwaiter().GetResult();
                if (Res.IsSuccessStatusCode)
                {
                    var prodResponse = Res.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                    prodInfo = JsonConvert.DeserializeObject<bool>(prodResponse);
                }
                return prodInfo;
            }
        }
        public bool CheckAccountExistEmail(string email)
        {
            bool prodInfo = true;
            using (var client = new HttpClient())
            {
                client.DefaultRequestHeaders.Clear(); WebMVC_CoffeeShopSystem.Utilities.ApiKey.Apply(client);
                client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                HttpResponseMessage Res = client.GetAsync(accountUrl.CheckAccountExistEmail + "?email=" + Uri.EscapeDataString(email ?? string.Empty)).GetAwaiter().GetResult();
                if (Res.IsSuccessStatusCode)
                {
                    var prodResponse = Res.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                    prodInfo = JsonConvert.DeserializeObject<bool>(prodResponse);
                }
                return prodInfo;
            }
        }
        public bool CheckAccountExistPhone(string phone)
        {
            bool prodInfo = true;
            using (var client = new HttpClient())
            {
                client.DefaultRequestHeaders.Clear(); WebMVC_CoffeeShopSystem.Utilities.ApiKey.Apply(client);
                client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                HttpResponseMessage Res = client.GetAsync(accountUrl.CheckAccountExistPhone + "?phone=" + Uri.EscapeDataString(phone ?? string.Empty)).GetAwaiter().GetResult();
                if (Res.IsSuccessStatusCode)
                {
                    var prodResponse = Res.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                    prodInfo = JsonConvert.DeserializeObject<bool>(prodResponse);
                }
                return prodInfo;
            }
        }
        public AccountView SignUpAccount(Account model)
        {
            AccountView prodInfo = null;
            using (var client = new HttpClient())
            {
                client.DefaultRequestHeaders.Clear(); WebMVC_CoffeeShopSystem.Utilities.ApiKey.Apply(client);
                client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                HttpResponseMessage Res = client.PostAsJsonAsync(accountUrl.SignUpAccount, model).GetAwaiter().GetResult();
                if (Res.IsSuccessStatusCode)
                {
                    var prodResponse = Res.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                    prodInfo = JsonConvert.DeserializeObject<AccountView>(prodResponse);
                }
                return prodInfo;
            }
        }
        public AccountView SignInAccount(string email, string password)
        {
            AccountView prodInfo = null;
            using (var client = new HttpClient())
            {
                client.DefaultRequestHeaders.Clear(); WebMVC_CoffeeShopSystem.Utilities.ApiKey.Apply(client);
                client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                HttpResponseMessage Res = client.GetAsync(accountUrl.SignInAccount + "?email=" + Uri.EscapeDataString(email ?? string.Empty) + "&password=" + Uri.EscapeDataString(password ?? string.Empty)).GetAwaiter().GetResult();
                if (Res.IsSuccessStatusCode)
                {
                    var prodResponse = Res.Content.ReadAsStringAsync().GetAwaiter().GetResult();
                    prodInfo = JsonConvert.DeserializeObject<AccountView>(prodResponse);
                }
                return prodInfo;
            }
        }
        public DeliveryInfoView GetDeliveryInfo(int idAccount)
        {
            using (var client = new HttpClient())
            {
                client.DefaultRequestHeaders.Clear(); WebMVC_CoffeeShopSystem.Utilities.ApiKey.Apply(client);
                client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                HttpResponseMessage Res = client.GetAsync(accountUrl.GetDeliveryInfo + "?idAccount=" + idAccount).GetAwaiter().GetResult();
                if (!Res.IsSuccessStatusCode)
                {
                    return null;
                }
                return JsonConvert.DeserializeObject<DeliveryInfoView>(Res.Content.ReadAsStringAsync().GetAwaiter().GetResult());
            }
        }
        public AddressView AddAddress(int idAccount, string address)
        {
            using (var client = new HttpClient())
            {
                client.DefaultRequestHeaders.Clear(); WebMVC_CoffeeShopSystem.Utilities.ApiKey.Apply(client);
                client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                var body = new StringContent(JsonConvert.SerializeObject(address ?? ""), System.Text.Encoding.UTF8, "application/json");
                HttpResponseMessage Res = client.PostAsync(accountUrl.AddAddress + "?idAccount=" + idAccount, body).GetAwaiter().GetResult();
                if (!Res.IsSuccessStatusCode)
                {
                    return null;
                }
                return JsonConvert.DeserializeObject<AddressView>(Res.Content.ReadAsStringAsync().GetAwaiter().GetResult());
            }
        }
    }
}
