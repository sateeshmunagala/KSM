# Projects and dependencies analysis

This document provides a comprehensive overview of the projects and their dependencies in the context of upgrading to .NETCoreApp,Version=v10.0.

## Table of Contents

- [Executive Summary](#executive-Summary)
  - [Highlevel Metrics](#highlevel-metrics)
  - [Projects Compatibility](#projects-compatibility)
  - [Package Compatibility](#package-compatibility)
  - [API Compatibility](#api-compatibility)
  - [Binding Redirect Configuration](#binding-redirect-configuration)
- [Aggregate NuGet packages details](#aggregate-nuget-packages-details)
- [Top API Migration Challenges](#top-api-migration-challenges)
  - [Technologies and Features](#technologies-and-features)
  - [Most Frequent API Issues](#most-frequent-api-issues)
- [Projects Relationship Graph](#projects-relationship-graph)
- [Project Details](#project-details)

  - [KSM.Presentation.csproj](#ksmpresentationcsproj)


## Executive Summary

### Highlevel Metrics

| Metric | Count | Status |
| :--- | :---: | :--- |
| Total Projects | 1 | All require upgrade |
| Total NuGet Packages | 20 | 9 need upgrade |
| Total Code Files | 124 |  |
| Total Code Files with Incidents | 16 |  |
| Total Lines of Code | 252987 |  |
| Total Number of Issues | 1047 |  |
| Estimated LOC to modify | 1007+ | at least 0.4% of codebase |

### Projects Compatibility

| Project | Target Framework | Difficulty | Package Issues | API Issues | Binding Issues | Est. LOC Impact | Description |
| :--- | :---: | :---: | :---: | :---: | :---: | :---: | :--- |
| [KSM.Presentation.csproj](#ksmpresentationcsproj) | net472 | 🔴 High | 18 | 1007 | 9 | 1007+ | Wap, Sdk Style = False |

### Package Compatibility

| Status | Count | Percentage |
| :--- | :---: | :---: |
| ✅ Compatible | 11 | 55.0% |
| ⚠️ Incompatible | 3 | 15.0% |
| 🔄 Upgrade Recommended | 6 | 30.0% |
| ***Total NuGet Packages*** | ***20*** | ***100%*** |

### API Compatibility

| Category | Count | Impact |
| :--- | :---: | :--- |
| 🔴 Binary Incompatible | 824 | High - Require code changes |
| 🟡 Source Incompatible | 166 | Medium - Needs re-compilation and potential conflicting API error fixing |
| 🔵 Behavioral change | 17 | Low - Behavioral changes that may require testing at runtime |
| ✅ Compatible | 5457 |  |
| ***Total APIs Analyzed*** | ***6464*** |  |

### Binding Redirect Configuration

| Severity | Count | Description |
| :--- | :---: | :--- |
| 🔴Mandatory | 2 | Must be fixed to avoid runtime failures |
| 🟡Potential | 7 | May cause issues in certain scenarios |
| ***Total Binding Issues*** | ***9*** | ***Across 1 project(s)*** |

## Aggregate NuGet packages details

| Package | Current Version | Suggested Version | Projects | Description |
| :--- | :---: | :---: | :--- | :--- |
| Antlr | 3.5.0.2 |  | [KSM.Presentation.csproj](#ksmpresentationcsproj) | Needs to be replaced with Replace with new package Antlr4=4.6.6 |
| bootstrap | 3.4.1 |  | [KSM.Presentation.csproj](#ksmpresentationcsproj) | ✅Compatible |
| EntityFramework | 6.1.3 | 6.5.2 | [KSM.Presentation.csproj](#ksmpresentationcsproj) | NuGet package upgrade is recommended |
| HtmlAgilityPack | 1.11.33 |  | [KSM.Presentation.csproj](#ksmpresentationcsproj) | ✅Compatible |
| jQuery | 3.4.1 | 3.7.1 | [KSM.Presentation.csproj](#ksmpresentationcsproj) | NuGet package contains security vulnerability |
| jQuery.Validation | 1.17.0 | 1.21.0 | [KSM.Presentation.csproj](#ksmpresentationcsproj) | NuGet package contains security vulnerability |
| log4net | 2.0.12 | 3.6.0 | [KSM.Presentation.csproj](#ksmpresentationcsproj) | NuGet package contains security vulnerability |
| Microsoft.AspNet.Mvc | 5.2.7 |  | [KSM.Presentation.csproj](#ksmpresentationcsproj) | NuGet package functionality is included with framework reference |
| Microsoft.AspNet.Razor | 3.2.7 |  | [KSM.Presentation.csproj](#ksmpresentationcsproj) | NuGet package functionality is included with framework reference |
| Microsoft.AspNet.Web.Optimization | 1.1.3 |  | [KSM.Presentation.csproj](#ksmpresentationcsproj) | ⚠️NuGet package is incompatible |
| Microsoft.AspNet.WebPages | 3.2.7 |  | [KSM.Presentation.csproj](#ksmpresentationcsproj) | NuGet package functionality is included with framework reference |
| Microsoft.CodeDom.Providers.DotNetCompilerPlatform | 2.0.1 |  | [KSM.Presentation.csproj](#ksmpresentationcsproj) | NuGet package functionality is included with framework reference |
| Microsoft.jQuery.Unobtrusive.Validation | 3.2.11 |  | [KSM.Presentation.csproj](#ksmpresentationcsproj) | ⚠️NuGet package is deprecated |
| Microsoft.Web.Infrastructure | 1.0.0.0 |  | [KSM.Presentation.csproj](#ksmpresentationcsproj) | NuGet package functionality is included with framework reference |
| Modernizr | 2.8.3 |  | [KSM.Presentation.csproj](#ksmpresentationcsproj) | ✅Compatible |
| MvcDonutCaching | 1.3.0 |  | [KSM.Presentation.csproj](#ksmpresentationcsproj) | ⚠️NuGet package is incompatible |
| Newtonsoft.Json | 12.0.2 | 13.0.4 | [KSM.Presentation.csproj](#ksmpresentationcsproj) | NuGet package upgrade is recommended |
| NLog | 4.7.6 |  | [KSM.Presentation.csproj](#ksmpresentationcsproj) | ✅Compatible |
| RestSharp | 106.11.7 | 114.1.0 | [KSM.Presentation.csproj](#ksmpresentationcsproj) | NuGet package contains security vulnerability |
| WebGrease | 1.6.0 |  | [KSM.Presentation.csproj](#ksmpresentationcsproj) | ✅Compatible |

## Top API Migration Challenges

### Technologies and Features

| Technology | Issues | Percentage | Migration Path |
| :--- | :---: | :---: | :--- |
| ASP.NET Framework (System.Web) | 984 | 97.7% | Legacy ASP.NET Framework APIs for web applications (System.Web.*) that don't exist in ASP.NET Core due to architectural differences. ASP.NET Core represents a complete redesign of the web framework. Migrate to ASP.NET Core equivalents or consider System.Web.Adapters package for compatibility. |
| Legacy Configuration System | 4 | 0.4% | Legacy XML-based configuration system (app.config/web.config) that has been replaced by a more flexible configuration model in .NET Core. The old system was rigid and XML-based. Migrate to Microsoft.Extensions.Configuration with JSON/environment variables; use System.Configuration.ConfigurationManager NuGet package as interim bridge if needed. |

### Most Frequent API Issues

| API | Count | Percentage | Category |
| :--- | :---: | :---: | :--- |
| T:System.Web.Mvc.JsonResult | 81 | 8.0% | Binary Incompatible |
| P:System.Web.Mvc.ControllerBase.ViewBag | 75 | 7.4% | Binary Incompatible |
| T:System.Web.Mvc.ViewResult | 67 | 6.7% | Binary Incompatible |
| M:System.Web.Mvc.Controller.Json(System.Object) | 44 | 4.4% | Binary Incompatible |
| T:System.Web.Mvc.ActionResult | 39 | 3.9% | Binary Incompatible |
| T:System.Web.Mvc.JsonRequestBehavior | 36 | 3.6% | Binary Incompatible |
| M:System.Web.Mvc.Controller.View(System.String) | 32 | 3.2% | Binary Incompatible |
| T:System.Web.HttpSessionStateBase | 23 | 2.3% | Source Incompatible |
| P:System.Web.HttpSessionStateBase.Item(System.String) | 23 | 2.3% | Source Incompatible |
| M:System.Web.Mvc.Controller.View(System.Object) | 23 | 2.3% | Binary Incompatible |
| T:System.Web.Mvc.ContentResult | 20 | 2.0% | Binary Incompatible |
| T:System.Web.HttpContextBase | 18 | 1.8% | Source Incompatible |
| P:System.Web.Mvc.Controller.Session | 18 | 1.8% | Binary Incompatible |
| F:System.Web.Mvc.JsonRequestBehavior.AllowGet | 17 | 1.7% | Binary Incompatible |
| M:System.Web.Mvc.Controller.Json(System.Object,System.Web.Mvc.JsonRequestBehavior) | 17 | 1.7% | Binary Incompatible |
| M:System.Web.Mvc.Controller.Content(System.String) | 16 | 1.6% | Binary Incompatible |
| T:System.Uri | 15 | 1.5% | Behavioral Change |
| T:System.Web.Mvc.UrlHelper | 15 | 1.5% | Binary Incompatible |
| P:System.Web.Mvc.Controller.Url | 15 | 1.5% | Binary Incompatible |
| M:System.Web.Mvc.UrlHelper.Action(System.String,System.String) | 15 | 1.5% | Binary Incompatible |
| P:System.Web.HttpRequestBase.Url | 12 | 1.2% | Source Incompatible |
| M:System.Web.Mvc.HttpPostAttribute.#ctor | 11 | 1.1% | Binary Incompatible |
| T:System.Web.Mvc.HttpPostAttribute | 11 | 1.1% | Binary Incompatible |
| T:System.Web.Mvc.RedirectToRouteResult | 11 | 1.1% | Binary Incompatible |
| T:System.Web.Caching.Cache | 10 | 1.0% | Source Incompatible |
| P:System.Web.HttpContextBase.Cache | 10 | 1.0% | Source Incompatible |
| P:System.Web.Mvc.Controller.HttpContext | 10 | 1.0% | Binary Incompatible |
| P:System.Web.Mvc.SelectListItem.Value | 10 | 1.0% | Binary Incompatible |
| P:System.Web.Mvc.SelectListItem.Text | 10 | 1.0% | Binary Incompatible |
| T:System.Web.Mvc.SelectListItem | 10 | 1.0% | Binary Incompatible |
| M:System.Web.Mvc.SelectListItem.#ctor | 10 | 1.0% | Binary Incompatible |
| M:System.Web.Mvc.Controller.RedirectToActionPermanent(System.String,System.String) | 9 | 0.9% | Binary Incompatible |
| P:System.Web.Caching.Cache.Item(System.String) | 7 | 0.7% | Source Incompatible |
| T:System.Web.HttpRequestBase | 7 | 0.7% | Source Incompatible |
| P:System.Web.Mvc.ControllerContext.HttpContext | 6 | 0.6% | Binary Incompatible |
| M:System.Web.Mvc.Controller.View(System.String,System.Object) | 6 | 0.6% | Binary Incompatible |
| M:System.Web.Mvc.OverrideActionFiltersAttribute.#ctor | 6 | 0.6% | Binary Incompatible |
| T:System.Web.Mvc.OverrideActionFiltersAttribute | 6 | 0.6% | Binary Incompatible |
| T:System.Web.Mvc.UrlParameter | 6 | 0.6% | Binary Incompatible |
| T:System.Web.Mvc.ActionExecutingContext | 5 | 0.5% | Binary Incompatible |
| T:System.Web.Mvc.ControllerBase | 5 | 0.5% | Binary Incompatible |
| P:System.Web.Mvc.ControllerContext.Controller | 5 | 0.5% | Binary Incompatible |
| P:System.Web.HttpContextBase.Session | 5 | 0.5% | Source Incompatible |
| P:System.Web.Mvc.Controller.Request | 5 | 0.5% | Binary Incompatible |
| P:System.Web.Mvc.SelectListItem.Selected | 5 | 0.5% | Binary Incompatible |
| M:System.Web.Mvc.OutputCacheAttribute.#ctor | 5 | 0.5% | Binary Incompatible |
| T:System.Web.Mvc.OutputCacheAttribute | 5 | 0.5% | Binary Incompatible |
| T:System.Web.Optimization.Bundle | 5 | 0.5% | Binary Incompatible |
| M:System.Web.Optimization.BundleCollection.Add(System.Web.Optimization.Bundle) | 5 | 0.5% | Binary Incompatible |
| M:System.Web.Mvc.ActionFilterAttribute.#ctor | 4 | 0.4% | Binary Incompatible |

## Projects Relationship Graph

Legend:
📦 SDK-style project
⚙️ Classic project

```mermaid
flowchart LR
    P1["<b>⚙️&nbsp;KSM.Presentation.csproj</b><br/><small>net472</small>"]
    click P1 "#ksmpresentationcsproj"

```

## Project Details

<a id="ksmpresentationcsproj"></a>
### KSM.Presentation.csproj

#### Project Info

- **Current Target Framework:** net472
- **Proposed Target Framework:** net10.0
- **SDK-style**: False
- **Project Kind:** Wap
- **Dependencies**: 0
- **Dependants**: 0
- **Number of Files**: 712
- **Number of Files with Incidents**: 16
- **Lines of Code**: 252987
- **Estimated LOC to modify**: 1007+ (at least 0.4% of the project)

#### Dependency Graph

Legend:
📦 SDK-style project
⚙️ Classic project

```mermaid
flowchart TB
    subgraph current["KSM.Presentation.csproj"]
        MAIN["<b>⚙️&nbsp;KSM.Presentation.csproj</b><br/><small>net472</small>"]
        click MAIN "#ksmpresentationcsproj"
    end

```

### API Compatibility

| Category | Count | Impact |
| :--- | :---: | :--- |
| 🔴 Binary Incompatible | 824 | High - Require code changes |
| 🟡 Source Incompatible | 166 | Medium - Needs re-compilation and potential conflicting API error fixing |
| 🔵 Behavioral change | 17 | Low - Behavioral changes that may require testing at runtime |
| ✅ Compatible | 5457 |  |
| ***Total APIs Analyzed*** | ***6464*** |  |

#### Binding Redirect Configuration

| Rule | Severity | Details | Recommendation |
| :--- | :---: | :--- | :--- |
| Missing binding redirect for referenced assembly | 🟡Potential | Manual redirects exist but none covers EntityFramework (referenced v6.0.0.0, package v6.1.3) | Add a binding redirect for the missing assembly. |
| Missing binding redirect for referenced assembly | 🟡Potential | Manual redirects exist but none covers HtmlAgilityPack (referenced v1.11.33.0, package v1.11.33) | Add a binding redirect for the missing assembly. |
| Missing binding redirect for referenced assembly | 🟡Potential | Manual redirects exist but none covers log4net (referenced v2.0.12.0, package v2.0.12) | Add a binding redirect for the missing assembly. |
| Missing binding redirect for referenced assembly | 🟡Potential | Manual redirects exist but none covers Microsoft.CodeDom.Providers.DotNetCompilerPlatform (referenced v2.0.1.0, package v2.0.1) | Add a binding redirect for the missing assembly. |
| Missing binding redirect for referenced assembly | 🟡Potential | Manual redirects exist but none covers NLog (referenced v4.0.0.0, package v4.7.6) | Add a binding redirect for the missing assembly. |
| Missing binding redirect for referenced assembly | 🟡Potential | Manual redirects exist but none covers RestSharp (referenced v106.11.7.0, package v106.11.7) | Add a binding redirect for the missing assembly. |
| Manual redirect conflicts with auto-generated version | 🔴Mandatory | Manual redirect for Newtonsoft.Json targets 12.0.0.0 but auto-generation would target 12.0.2 (MSB3836 conflict) | Remove the conflicting manual binding redirect or disable auto-generation. |
| Manual redirect conflicts with auto-generated version | 🔴Mandatory | Manual redirect for WebGrease targets 1.6.5135.21930 but auto-generation would target 1.6.0 (MSB3836 conflict) | Remove the conflicting manual binding redirect or disable auto-generation. |
| Binding redirect forces version downgrade | 🟡Potential | Binding redirect for Newtonsoft.Json targets 12.0.0.0 but package provides 12.0.2 | Update the binding redirect newVersion to match the version provided by the NuGet package. |

#### Project Technologies and Features

| Technology | Issues | Percentage | Migration Path |
| :--- | :---: | :---: | :--- |
| Legacy Configuration System | 4 | 0.4% | Legacy XML-based configuration system (app.config/web.config) that has been replaced by a more flexible configuration model in .NET Core. The old system was rigid and XML-based. Migrate to Microsoft.Extensions.Configuration with JSON/environment variables; use System.Configuration.ConfigurationManager NuGet package as interim bridge if needed. |
| ASP.NET Framework (System.Web) | 984 | 97.7% | Legacy ASP.NET Framework APIs for web applications (System.Web.*) that don't exist in ASP.NET Core due to architectural differences. ASP.NET Core represents a complete redesign of the web framework. Migrate to ASP.NET Core equivalents or consider System.Web.Adapters package for compatibility. |

