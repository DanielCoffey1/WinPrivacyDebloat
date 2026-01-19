# Build Instructions

## Prerequisites

1. **Windows 10/11** - Required for building Windows desktop applications
2. **.NET 8 SDK** - Download from https://dotnet.microsoft.com/download/dotnet/8.0
3. **Visual Studio 2022** (optional) - For IDE development

## Quick Build

Open a command prompt or PowerShell and run:

```bash
cd C:\Users\Daniel\Desktop\WinPrivacyDebloat

# Restore NuGet packages
dotnet restore

# Build the solution
dotnet build --configuration Release

# Run unit tests
dotnet test

# The built application will be at:
# src\WinPrivacyDebloat.App\bin\Release\net8.0-windows\win-x64\WinPrivacyDebloat.exe
```

## Building with Visual Studio

1. Open `WinPrivacyDebloat.sln` in Visual Studio 2022
2. Set `WinPrivacyDebloat.App` as the startup project
3. Select `Release` configuration
4. Build > Build Solution (Ctrl+Shift+B)
5. Debug > Start Without Debugging (Ctrl+F5)

## Project Structure

```
WinPrivacyDebloat.sln                    # Solution file
├── src/
│   ├── WinPrivacyDebloat.Core/          # Core library (models, services)
│   │   └── Data/tweaks.json             # Tweak definitions (embedded resource)
│   └── WinPrivacyDebloat.App/           # WPF desktop application
│       └── app.manifest                 # UAC elevation manifest
└── tests/
    └── WinPrivacyDebloat.Tests/         # Unit tests
```

## Configuration

### Modifying Tweaks

The tweak definitions are in `src/WinPrivacyDebloat.Core/Data/tweaks.json`. This file is embedded as a resource during build.

To modify tweaks:
1. Edit `tweaks.json`
2. Rebuild the solution
3. The new tweaks will be included in the application

### Running Without Elevation (Development)

For development, you may want to run without administrator privileges. Edit `app.manifest` and change:

```xml
<requestedExecutionLevel level="requireAdministrator" uiAccess="false" />
```

to:

```xml
<requestedExecutionLevel level="asInvoker" uiAccess="false" />
```

Note: Many features will not work without admin privileges.

## Publishing a Self-Contained Executable

To create a single-file, self-contained executable:

```bash
dotnet publish src/WinPrivacyDebloat.App/WinPrivacyDebloat.App.csproj \
  --configuration Release \
  --runtime win-x64 \
  --self-contained true \
  -p:PublishSingleFile=true \
  -p:EnableCompressionInSingleFile=true \
  --output ./publish
```

The output will be a single `WinPrivacyDebloat.exe` that includes the .NET runtime and all dependencies.

## Troubleshooting Build Issues

### "The SDK 'Microsoft.NET.Sdk' specified could not be found"
- Install .NET 8 SDK from https://dotnet.microsoft.com/download/dotnet/8.0

### "The type or namespace name 'Windows' does not exist"
- Ensure you're building on Windows
- Ensure the Windows Desktop SDK workload is installed

### "Unable to find package Microsoft.Win32.Registry"
- Run `dotnet restore` to restore NuGet packages

### Unit tests fail with registry access errors
- Some tests that interact with the registry may require administrator privileges
- These tests are designed to use safe, non-destructive operations

## Development Notes

### Adding New Tweaks

1. Add the tweak definition to `tweaks.json`
2. Follow the JSON schema (see README.md for examples)
3. Include both `applyActions` and `undoActions`
4. Test in a VM before release

### Adding New Services

1. Create the service class in `WinPrivacyDebloat.Core/Services/`
2. Follow the existing patterns (dependency injection via constructor)
3. Add unit tests in `WinPrivacyDebloat.Tests/`

### UI Modifications

1. UI is built with WPF using MVVM pattern
2. ViewModels are in `WinPrivacyDebloat.App/ViewModels/`
3. Views are in `WinPrivacyDebloat.App/Views/`
4. Uses CommunityToolkit.Mvvm for MVVM infrastructure
