# 02-sdk-style-conversion: Convert KSM.Presentation to SDK-style project

Convert the classic WAP csproj (packages.config-style references) to SDK-style on net472, without changing the target framework. Keep the build working on the current TFM as far as the tooling allows.

**Done when**: KSM.Presentation.csproj is SDK-style, uses PackageReference, and builds on net472.
