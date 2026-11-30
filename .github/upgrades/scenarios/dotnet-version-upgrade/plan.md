# .NET 10 ASP.NET Core Migration Plan

## Overview

**Target**: Upgrade KSM.Presentation (ASP.NET MVC 5, .NET Framework 4.7.2, classic WAP project) to ASP.NET Core on .NET 10 so it can be hosted on Ubuntu Linux.
**Scope**: Single large web project (~124 code files with incidents in 16 files, ~1000 System.Web API usages), in-place migration.

### Selected Strategy
**All-At-Once** — The single project is upgraded in place in one atomic operation.
**Rationale**: 1 project, no project dependencies or dependants; in-place conversion (no side-by-side proxy) matches the requested outcome of a Program.cs-based Linux-hostable app.

## Tasks

### 01-prerequisites: Verify toolchain

Verify the .NET 10 SDK is installed and that no global.json pins an incompatible SDK. Confirm the working branch is clean.

**Done when**: .NET 10 SDK is available and no SDK pin blocks building net10.0.

---

### 02-sdk-style-conversion: Convert KSM.Presentation to SDK-style project

Convert the classic WAP csproj (packages.config-style references) to SDK-style on net472, without changing the target framework. Keep the build working on the current TFM as far as the tooling allows.

**Done when**: KSM.Presentation.csproj is SDK-style, uses PackageReference, and builds on net472.

---

### 03-aspnetcore-platform-migration: Move to net10.0 and ASP.NET Core hosting model

Retarget to net10.0 with Microsoft.NET.Sdk.Web. Create Program.cs replacing Global.asax/Global.asax.cs (Application_Start, RouteConfig, FilterConfig, BundleConfig, EF initialization, log4net/NLog setup, session and caching). Convert Web.config appSettings, connectionStrings and relevant system.web/system.webServer settings to appsettings.json (plus a strongly-typed or IConfiguration-based accessor replacing ConfigurationManager). Replace conventional routes with MapControllerRoute, global filters with MVC options/middleware, and System.Web.Optimization bundles with static file tags. Replace incompatible packages (Microsoft.AspNet.Web.Optimization, MvcDonutCaching, Microsoft.AspNet.* packages) and update vulnerable ones (log4net, RestSharp, Newtonsoft.Json, EntityFramework → 6.5.x or EF Core as compatible). Move static content to wwwroot.

**Done when**: Project targets net10.0, Program.cs is the entry point, Global.asax and Web.config runtime configuration are removed/converted, and packages are updated with no known vulnerabilities.

---

### 04-system-web-replacement: Replace System.Web dependencies in controllers, filters, helpers and views

Replace System.Web / System.Web.Mvc APIs with ASP.NET Core equivalents: ActionResult/JsonResult/JsonRequestBehavior, HttpContextBase/HttpSessionStateBase (ISession with AddSession), HttpRuntime/HttpContext.Cache (IMemoryCache), OutputCache/DonutCache (ResponseCache/IMemoryCache), UrlHelper, SelectListItem, HttpPostedFileBase (IFormFile), Server.MapPath (IWebHostEnvironment), Request/Response members, and custom filter attributes. Update Razor views (_ViewImports, tag helpers/HtmlHelpers, @Scripts/@Styles, Web.config in Views). Fix Windows-only assumptions (path separators, file name casing, registry/Windows APIs) for Linux.

**Done when**: The project builds on net10.0 with 0 errors and no System.Web references remain.

---

### 05-final-validation: Build, test and Linux readiness check

Build the full solution, run any tests, and review Linux-hosting concerns: case-sensitive paths for views/static files, forwarded headers/Kestrel behind reverse proxy, connection string and secrets via environment variables, and logging configuration. Document any deferred items.

**Done when**: Solution builds with 0 errors and 0 warnings in the modified project, and remaining Linux deployment notes are documented.
