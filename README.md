# Windows Privacy & Debloat Tool

A safe, transparent, and reversible Windows 11 privacy management tool designed for local admin use on user-owned PCs with explicit consent.

## Features

- **Comprehensive Copilot Removal**: Completely disable Windows Copilot from the system, taskbar, and all integrated apps (Notepad, Paint, Photos, Edge) with reinstallation prevention
- **Privacy Controls**: Reduce telemetry, manage advertising ID, disable activity tracking
- **Consumer Feature Management**: Disable tips, suggestions, and promotional content
- **Cloud Feature Control**: Manage OneDrive prompts, cloud search, and activity history
- **Full Backup System**: Automatic System Restore Points and registry backups
- **One-Click Rollback**: Restore any previous state with a single click
- **Dry Run Mode**: Preview all changes before applying
- **Detailed Logging**: Human-readable logs of every operation

## Safety First

This tool is built with safety as the primary concern:

### What This Tool Does
- Uses documented Microsoft Group Policy registry keys
- Creates backups before any modification
- Logs every action with timestamps
- Supports full rollback of all changes
- Requires explicit user confirmation
- Defaults high-risk settings to OFF

### What This Tool Does NOT Do
- Does NOT disable Windows Defender
- Does NOT disable Windows Firewall
- Does NOT disable SmartScreen
- Does NOT disable Windows Update
- Does NOT disable BitLocker/encryption
- Does NOT disable core OS services
- Does NOT add persistence or scheduled tasks
- Does NOT run in the background
- Does NOT use undocumented registry hacks

## Requirements

- Windows 11 (Build 22000+)
- .NET 8.0 Runtime
- Administrator privileges
- System Restore enabled (recommended)

## Building from Source

### Prerequisites
- Visual Studio 2022 or later
- .NET 8 SDK
- Windows 10/11 SDK

### Build Steps

```bash
# Clone the repository
git clone <repository-url>
cd WinPrivacyDebloat

# Restore packages
dotnet restore

# Build
dotnet build --configuration Release

# Run tests
dotnet test

# The executable will be in:
# src/WinPrivacyDebloat.App/bin/Release/net8.0-windows/win-x64/
```

## Usage

1. **Launch** the application (requires administrator privileges via UAC)
2. **Review** the available tweaks organized by category
3. **Select** the tweaks you want to apply (use "Select Recommended" for safe defaults)
4. **Preview** changes using Dry Run mode (enabled by default)
5. **Apply** changes after reviewing the preview
6. **Restore** at any time using the Backups panel

## Available Tweaks

### Copilot
| Tweak | Risk | Description |
|-------|------|-------------|
| Disable Windows Copilot | Low | Comprehensive Copilot removal from Windows and all integrated apps (see details below) |
| Disable Windows Recall | Low | Disables Recall on Copilot+ PCs |

#### Comprehensive Copilot Removal Details

The **Disable Windows Copilot** tweak performs complete removal of Copilot through package uninstallation and 25+ registry modifications:

**Package Removal:**
| Package | Purpose |
|---------|---------|
| `Microsoft.Windows.Ai.Copilot.Provider` | Remove Windows Copilot provider |
| `Microsoft.Copilot` | Remove Microsoft Copilot app |
| `Microsoft.Windows.Ai` | Remove Windows AI components |

> Packages are removed for current user, all users, and from provisioned packages to prevent reinstallation.

**System-Level Policies:**
| Registry Path | Value | Purpose |
|---------------|-------|---------|
| `HKLM\...\WindowsCopilot\TurnOffWindowsCopilot` | 1 | Group Policy to disable Copilot |
| `HKCU\...\WindowsCopilot\TurnOffWindowsCopilot` | 1 | User-level policy to disable Copilot |
| `HKCU\...\Explorer\Advanced\ShowCopilotButton` | 0 | Hide Copilot button from taskbar |
| `HKCU\...\Shell\Copilot\BingChat\IsUserEligible` | 0 | Disable shell integration |
| `HKLM\...\WindowsAI\AllowCopilot` | 0 | WindowsAI policy block |
| `HKLM\...\WindowsAI\DisableAIDataAnalysis` | 1 | Disable AI data analysis |
| `HKLM\...\CloudContent\DisableCloudOptimizedContent` | 1 | Prevent reinstallation via Windows Update |
| `HKCU\...\Explorer\Advanced\Start_IrisRecommendations` | 0 | Disable Copilot in Start menu |
| `HKLM\...\PolicyManager\...\Experience\AllowCopilot` | 0 | MDM policy block |
| `HKLM\...\Policies\Explorer\NoCopilot` | 1 | Explorer policy block |

**Paint (Cocreator):**
| Registry Path | Value | Purpose |
|---------------|-------|---------|
| `HKLM\SOFTWARE\Policies\Microsoft\Paint\DisableCocreator` | 1 | Disable Cocreator via policy |
| `HKCU\Software\Microsoft\Paint\CocreatorEnabled` | 0 | Disable Cocreator user setting |
| `HKCU\Software\Microsoft\Paint\AIEnabled` | 0 | Disable all AI features |

**Notepad (Copilot/Cowriter):**
| Registry Path | Value | Purpose |
|---------------|-------|---------|
| `HKLM\SOFTWARE\Policies\Microsoft\Notepad\DisableCopilot` | 1 | Disable Copilot via policy |
| `HKCU\Software\Microsoft\Notepad\EnableCopilot` | 0 | Disable Copilot user setting |
| `HKCU\Software\Microsoft\Notepad\Cowriter` | 0 | Disable Cowriter/Rewrite feature |
| `HKLM\SOFTWARE\Policies\Microsoft\Notepad\DisableCowriter` | 1 | Disable Cowriter via policy |

**Photos:**
| Registry Path | Value | Purpose |
|---------------|-------|---------|
| `HKLM\SOFTWARE\Policies\Microsoft\Windows\Photos\DisableAIFeatures` | 1 | Disable AI via policy |
| `HKCU\Software\Microsoft\Windows\Photos\AIEnabled` | 0 | Disable AI user setting |
| `HKCU\Software\Microsoft\Windows\Photos\GenerativeAIEnabled` | 0 | Disable generative AI |

**Microsoft Edge:**
| Registry Path | Value | Purpose |
|---------------|-------|---------|
| `HKLM\SOFTWARE\Policies\Microsoft\Edge\HubsSidebarEnabled` | 0 | Disable Copilot sidebar |
| `HKLM\SOFTWARE\Policies\Microsoft\Edge\CopilotCDPPageContext` | 0 | Block page content access |
| `HKLM\SOFTWARE\Policies\Microsoft\Edge\CopilotPageContext` | 0 | Disable page context |
| `HKLM\SOFTWARE\Policies\Microsoft\Edge\DiscoverPageContextEnabled` | 0 | Disable Discover context |
| `HKLM\SOFTWARE\Policies\Microsoft\Edge\DefaultBrowserSettingsCampaignEnabled` | 0 | Disable Copilot campaigns |
| `HKLM\SOFTWARE\Policies\Microsoft\Edge\ShowMicrosoftRewards` | 0 | Disable Rewards (Copilot-linked) |

> **Note:** A system reboot is required after applying for all changes to take effect. All changes are fully reversible.

### Telemetry & Diagnostics
| Tweak | Risk | Description |
|-------|------|-------------|
| Set Telemetry to Minimum | Low | Sets diagnostic data to Required/Basic level |
| Disable Advertising ID | Low | Disables per-user advertising identifier |
| Disable Tailored Experiences | Low | Disables personalized content based on diagnostics |
| Disable Feedback Requests | Low | Stops Windows feedback prompts |
| Disable Activity History | Medium | Disables timeline and activity sync |
| Disable Location Tracking | Medium | Disables Windows location services |
| Disable Typing Insights | Low | Disables typing data collection |

### Consumer Features
| Tweak | Risk | Description |
|-------|------|-------------|
| Disable Consumer Features | Low | Stops automatic app installations |
| Disable Start Menu Suggestions | Low | Removes app suggestions from Start |
| Disable Tips Notifications | Low | Stops Windows tips and suggestions |
| Disable Widgets | Low | Disables Windows 11 Widgets panel |
| Disable Lock Screen Spotlight | Low | Disables rotating lock screen images |

### Cloud Features
| Tweak | Risk | Description |
|-------|------|-------------|
| Disable OneDrive Prompts | Low | Stops OneDrive setup prompts |
| Disable Cloud Search | Low | Shows only local search results |

## Risk Levels

- **Low**: Simple preference changes with no functional impact
- **Medium**: May affect some non-essential features
- **High**: Significant behavior changes (default OFF, requires explicit selection)

## Backup & Restore

### Automatic Backups
Before applying any changes, the tool automatically:
1. Creates a System Restore Point (if available)
2. Exports all affected registry keys to .reg files
3. Generates an undo plan
4. Saves metadata for future reference

### Backup Location
```
Documents\WinPrivacyDebloat\Backups\backup_YYYY-MM-DD_HH-mm-ss\
  ├── backup_info.json      # Metadata
  ├── undo_plan.json        # Rollback instructions
  └── *.reg                 # Registry exports
```

### Restoring
1. Open the application
2. Navigate to the Backups panel (right side)
3. Select the backup to restore
4. Click "Restore"
5. Confirm the operation

## Logging

All operations are logged to:
```
Documents\WinPrivacyDebloat\Logs\session_YYYY-MM-DD_HH-mm-ss.log
```

Log format:
```
[2024-01-15 14:30:45.123] [TWEAK] APPLY: Disable Advertising ID (advertising-id-disable)
[2024-01-15 14:30:45.123] [TWEAK]   Status: Success
[2024-01-15 14:30:45.124] [TWEAK]   [OK] Disable advertising ID for current user
[2024-01-15 14:30:45.124] [TWEAK]     Previous: 1
[2024-01-15 14:30:45.124] [TWEAK]     New: 0
```

## Extending the Tweak List

Tweaks are defined in `src/WinPrivacyDebloat.Core/Data/tweaks.json`. To add a new tweak:

```json
{
  "id": "unique-tweak-id",
  "name": "Human Readable Name",
  "description": "What this tweak does",
  "category": "Telemetry",
  "risk": "Low",
  "isRecommended": false,
  "defaultEnabled": false,
  "minBuild": 22000,
  "documentationUrl": "https://learn.microsoft.com/...",
  "notes": "Additional context",
  "requiresReboot": false,
  "applyActions": [
    {
      "type": "Registry",
      "target": "HKLM\\SOFTWARE\\Policies\\...",
      "valueName": "ValueName",
      "value": "1",
      "valueType": "DWord",
      "actionDescription": "What this action does"
    }
  ],
  "undoActions": [
    {
      "type": "Registry",
      "target": "HKLM\\SOFTWARE\\Policies\\...",
      "valueName": "ValueName",
      "delete": true,
      "actionDescription": "How to undo this action"
    }
  ]
}
```

### Guidelines for New Tweaks

1. **Always include undo actions** - Every apply action must have a corresponding undo
2. **Use documented policies** - Prefer Group Policy registry keys from Microsoft documentation
3. **Set appropriate risk level** - Be conservative; when in doubt, use Medium or High
4. **Never target protected paths** - The tool blocks access to security-related registry paths
5. **Test thoroughly** - Use a VM and verify both apply and undo work correctly
6. **Document the source** - Include `documentationUrl` linking to Microsoft docs

### Protected Registry Paths (Cannot Be Modified)

```
HKLM\SOFTWARE\Policies\Microsoft\Windows Defender
HKLM\SOFTWARE\Microsoft\Windows Defender
HKLM\SOFTWARE\Policies\Microsoft\WindowsFirewall
HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate
HKLM\SYSTEM\CurrentControlSet\Services\wuauserv
HKLM\SOFTWARE\Policies\Microsoft\FVE
HKLM\SYSTEM\CurrentControlSet\Control\Lsa
```

## Troubleshooting

### "Access Denied" Errors
- Ensure the application is running as Administrator
- Some policies may be controlled by your organization (Enterprise environments)

### Changes Not Taking Effect
- Some changes require signing out and back in
- Some changes require a full restart
- Enterprise Group Policy may override local settings

### Cannot Create System Restore Point
- Ensure System Restore is enabled in System Properties
- Ensure sufficient disk space (at least 1GB free)
- Windows Home has limited System Restore functionality

### Application Won't Start
- Ensure .NET 8.0 Runtime is installed
- Try running as Administrator explicitly

## Architecture

```
WinPrivacyDebloat/
├── src/
│   ├── WinPrivacyDebloat.Core/     # Core logic, services, models
│   │   ├── Models/                  # Data models (Tweak, BackupInfo, etc.)
│   │   ├── Services/                # Business logic services
│   │   └── Data/                    # tweaks.json rules file
│   └── WinPrivacyDebloat.App/      # WPF UI application
│       ├── ViewModels/              # MVVM ViewModels
│       ├── Views/                   # XAML views
│       └── Converters/              # Value converters
└── tests/
    └── WinPrivacyDebloat.Tests/    # Unit tests
```

## License

This project is provided for educational purposes. Use at your own risk on systems you own and have explicit permission to modify.

## Disclaimer

This tool modifies Windows system settings. While designed to be safe and reversible:

- **Always create backups** before making changes
- **Use a test VM** before applying to your main system
- **Review each setting** before applying
- **The authors are not responsible** for any system issues that may result from using this tool

This tool is intended for use on personal devices where you have full ownership and administrative rights. Do not use on managed/corporate devices without authorization.

## Contributing

1. Fork the repository
2. Create a feature branch
3. Add tests for new functionality
4. Ensure all tests pass
5. Submit a pull request

## References

- [Microsoft Privacy Documentation](https://learn.microsoft.com/en-us/windows/privacy/)
- [Group Policy Settings Reference](https://learn.microsoft.com/en-us/windows/client-management/mdm/)
- [Windows Configuration Service Provider](https://learn.microsoft.com/en-us/windows/client-management/mdm/policy-configuration-service-provider)
