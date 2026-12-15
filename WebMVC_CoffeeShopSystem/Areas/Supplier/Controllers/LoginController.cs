using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using WebMVC_CoffeeShopSystem.Dao;
using WebMVC_CoffeeShopSystem.Utilities;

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
        // GET: Supplier/Login/Forgot
        [HttpGet]
        public ActionResult Forgot()
        {
            return View();
        }

        // POST: Supplier/Login/Forgot – always shows the same message, whether the e-mail exists or not.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Forgot(string email)
        {
            email = (email ?? string.Empty).Trim();
            if (email.Length > 0 && email.Length <= 50)
            {
                var result = SupplierDao.Instance.CreatePasswordToken(email, "reset");
                if (result != null && !string.IsNullOrEmpty(result.token))
                {
                    string link = Url.Action("Reset", "Login", new { area = "Supplier", token = result.token }, Request.Url.Scheme);
                    MailOutbox.Send(result.email, "Cafena - reset your shop password",
                        "Hello " + result.title + ",\nOpen this link within 1 hour to choose a new password:\n" + link +
                        "\nIf you did not ask for this, ignore this e-mail.");
                }
            }
            ViewBag.Sent = true;
            return View();
        }

        // GET: Supplier/Login/Reset?token=...
        [HttpGet]
        public ActionResult Reset(string token)
        {
            ViewBag.Token = token;
            ViewBag.Valid = SupplierDao.Instance.IsPasswordTokenValid(token);
            return View();
        }

        // POST: Supplier/Login/Reset
        [HttpPost]
        [ValidateAntiForgeryToken]
        public ActionResult Reset(string token, string password, string confirmPassword)
        {
            ViewBag.Token = token;
            ViewBag.Valid = true;
            if (string.IsNullOrEmpty(password) || password.Length < 8 || password.Length > 100)
            {
                ViewBag.Error = "Password must be 8 to 100 characters.";
                return View();
            }
            if (password != confirmPassword)
            {
                ViewBag.Error = "The two passwords do not match.";
                return View();
            }
            if (!SupplierDao.Instance.ResetPassword(token, password))
            {
                ViewBag.Valid = false;
                return View();
            }
            ViewBag.Done = true;
            return View();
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
