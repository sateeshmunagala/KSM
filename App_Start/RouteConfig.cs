using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using System.Web.Routing;

namespace KSM.Presentation
{
    public class RouteConfig
    {
        public static void RegisterRoutes(RouteCollection routes)
        {
            routes.IgnoreRoute("{resource}.axd/{*pathInfo}");

            //routes.MapRoute(
            //    name: "UserProfile",
            //    url: "UserProfile/{id}",
            //    defaults: new { controller = "Home", action = "UserProfile", userId = UrlParameter.Optional }
            //);

            //routes.MapMvcAttributeRoutes();

            // Specific Route
            //routes.MapRoute(
            //    name: "Second Route",
            //    url: "Home/time bazar",
            //    defaults: new { controller = "Home", action = "RecordMenu", id = 1 }
            //);

            //Admin dashboard Route
            routes.MapRoute(
                name: "Admin",
                url: "Home/satta-matka-admin",
                defaults: new { controller = "Home", action = "SattaMatkaDashBoard", id = UrlParameter.Optional }
            );

            routes.MapRoute(
                name: "Default",
                url: "{controller}/{action}/{id}",
                defaults: new { controller = "Home", action = "Index", id = UrlParameter.Optional }
            );


        }
    }
}
