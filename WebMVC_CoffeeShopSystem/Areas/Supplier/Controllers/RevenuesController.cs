using System.Web;
using System.Web.Mvc;

namespace WebMVC_CoffeeShopSystem.Areas.Supplier.Controllers
{
    public class RevenuesController : Controller
    {
        // GET: Supplier/Revenues
        public ActionResult Index()
        {
            HttpCookie reqCookies = Request.Cookies["supplierInfo"];
            if (reqCookies == null)
            {
                return Redirect("/Supplier/Login");
            }
            // The revenue report is not built yet; the page says so instead of failing.
            return View();
        }
    }
}
