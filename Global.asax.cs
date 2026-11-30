using KSM.Presentation.Controllers;
using KSM.Presentation.Repository;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.Optimization;
using System.Web.Routing;

namespace KSM.Presentation
{
    public class MvcApplication : System.Web.HttpApplication
    {
        protected void Application_Start()
        {
            AreaRegistration.RegisterAllAreas();
            FilterConfig.RegisterGlobalFilters(GlobalFilters.Filters);
            RouteConfig.RegisterRoutes(RouteTable.Routes);
            BundleConfig.RegisterBundles(BundleTable.Bundles);
            //GlobalFilters.Filters.Add(new CompressAttribute());
        }
        void Session_End(Object sender, EventArgs E)
        {
            // Clean up session resources
        }

        protected void Session_Start()
        {
            if (User.Identity.IsAuthenticated)
            {
                User user = null;
                if (user == null)
                {
                    //HttpContext.Current.GetOwinContext().Authentication.SignOut(DefaultAuthenticationTypes.ApplicationCookie);

                    //Session["User"] = null;
                    //Session.Abandon();

                    //return RedirectToAction("Your login or exit screen", "Your action");
                }
            }
        }
    }
}
