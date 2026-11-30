# .NET 10 ASP.NET Core Migration Progress

## Overview

Upgrade the KSM.Presentation ASP.NET MVC 5 (.NET Framework 4.7.2) application in place to ASP.NET Core on .NET 10 for Ubuntu Linux hosting, using an All-At-Once strategy.

**Progress**: 1/5 tasks complete <progress value="20" max="100"></progress> 20%

## Tasks

- ✅ 01-prerequisites: Verify toolchain ([Content](tasks/01-prerequisites/task.md), [Progress](tasks/01-prerequisites/progress-details.md))
- 🔄 02-sdk-style-conversion: Convert KSM.Presentation to SDK-style project ([Content](tasks/02-sdk-style-conversion/task.md))
- 🔲 03-aspnetcore-platform-migration: Move to net10.0 and ASP.NET Core hosting model
- 🔲 04-system-web-replacement: Replace System.Web dependencies in controllers, filters, helpers and views
- 🔲 05-final-validation: Build, test and Linux readiness check
