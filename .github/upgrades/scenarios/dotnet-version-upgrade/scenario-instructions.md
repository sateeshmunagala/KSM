# .NET Version Upgrade

## Strategy
All-At-Once, in-place migration of single project (no side-by-side proxy). SDK-style conversion is a separate task before TFM change; vulnerable packages updated; result must be Linux-compatible.

## Preferences
- **Flow Mode**: Automatic
- **Target Framework**: net10.0 (ASP.NET Core, Ubuntu Linux hosting)

## User Preferences
### Technical Preferences
- Create migration plan first; convert Web.config to appsettings.json; migrate Global.asax and routing to Program.cs; replace all System.Web dependencies with ASP.NET Core equivalents.

## Source Control
- **Source Branch**: master
- **Working Branch**: upgrade-dotnet-10
- **Commit Strategy**: After Each Task
- **Branch Sync**: Disabled
