using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using WebMVC_CoffeeShopSystem.Dao;

namespace WebMVC_CoffeeShopSystem.Areas.Supplier.Controllers
{
    public class LoginController : Controller
    {
        // GET: Supplier/Login
        public ActionResult Index()
        {
            // Already signed in (the trusted cookie is restored from the protected one in Global.asax).
            if (Request.Cookies["supplierInfo"] != null)
            {
                return RedirectToAction("Index", "Dashboard");
            }
            else
            {
                return View();
            }
        }
        public string CheckEmailSupplier(string email)
        {
            bool flag = SupplierDao.Instance.checkExistEmail(email);
            if (flag == true)
            {
                return "True";
            }
            else
            {
                return "False";
            }
        }
        public string CheckPassSupplier(string email, string password)
        {
            bool flag = SupplierDao.Instance.checkPasswordWithEmail(email, password);
            if (flag == true)
            {
                return "True";
            }
            else
            {
                return "False";
            }
        }
        public string GetSupplierLogin(string email, string password)
        {
            var log = SupplierDao.Instance.getSupplierLog(email, password);
            if (log != null)
            {
                WebMVC_CoffeeShopSystem.Utilities.AuthCookie.SignInSupplier(Response, Request, log.id, log.email);
                return "True";
            }
            else
            {
                return "False";
            }
        }
    }
}
