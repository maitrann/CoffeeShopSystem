using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.Optimization;
using System.Web.Routing;

namespace WebMVC_CoffeeShopSystem
{
    public class MvcApplication : System.Web.HttpApplication
    {
        protected void Application_Start()
        {
            AreaRegistration.RegisterAllAreas();
            FilterConfig.RegisterGlobalFilters(GlobalFilters.Filters);
            RouteConfig.RegisterRoutes(RouteTable.Routes);
            BundleConfig.RegisterBundles(BundleTable.Bundles);
        }

        protected void Application_BeginRequest()
        {
            // Plain userInfo/supplierInfo cookies from the browser are never trusted; they are rebuilt from the
            // signed, encrypted sign-in cookies (see Utilities/AuthCookie.cs).
            Utilities.AuthCookie.RestoreLegacyCookies(Request);
        }
    }
}
