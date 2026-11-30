# 04-system-web-replacement: Replace System.Web dependencies in controllers, filters, helpers and views

Replace System.Web / System.Web.Mvc APIs with ASP.NET Core equivalents: ActionResult/JsonResult/JsonRequestBehavior, HttpContextBase/HttpSessionStateBase (ISession with AddSession), HttpRuntime/HttpContext.Cache (IMemoryCache), OutputCache/DonutCache (ResponseCache/IMemoryCache), UrlHelper, SelectListItem, HttpPostedFileBase (IFormFile), Server.MapPath (IWebHostEnvironment), Request/Response members, and custom filter attributes. Update Razor views (_ViewImports, tag helpers/HtmlHelpers, @Scripts/@Styles, Web.config in Views). Fix Windows-only assumptions (path separators, file name casing, registry/Windows APIs) for Linux.

**Done when**: The project builds on net10.0 with 0 errors and no System.Web references remain.
