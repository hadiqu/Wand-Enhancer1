# Wand Diagnostics
Independent, read-only Windows utility for checking a local Wand / WeMod installation. It does not patch binaries, inject code, change app settings, unlock paid functionality, or include removed upstream source files.

## Features
- Locate common installation directories or choose a folder manually.
- Read executable version and file metadata.
- Copy a diagnostic report or save it locally.
- No network requests or telemetry.

## Build
Requires .NET 8 SDK on Windows. Run `dotnet publish src/WandDiagnostics.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o publish`.
GitHub Actions builds the standalone executable and uploads it as an artifact. This branch is independent of the legacy project.
