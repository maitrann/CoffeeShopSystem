using System.Web.Mvc;

namespace WebMVC_CoffeeShopSystem.Controllers
{
    public class VoucherController : Controller
    {
        // GET: Voucher
        // There is no separate voucher page: vouchers are chosen in the cart.
        public ActionResult Index()
        {
            return RedirectToAction("Index", "Cart");
        }
    }
}
