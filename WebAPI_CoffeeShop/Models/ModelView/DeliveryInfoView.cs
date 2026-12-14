using System.Collections.Generic;

namespace WebAPI_CoffeeShop.Models.ModelView
{
    /// <summary>Who receives an order and where: the account's name, phone and saved addresses.</summary>
    public class DeliveryInfoView
    {
        public int idAccount { get; set; }
        public string name { get; set; }
        public string phone { get; set; }
        public List<AddressView> addresses { get; set; } = new List<AddressView>();
    }

    public class AddressView
    {
        public int id { get; set; }
        public string address { get; set; }
        /// <summary>Address.status = true marks the default address.</summary>
        public bool isDefault { get; set; }
    }
}
