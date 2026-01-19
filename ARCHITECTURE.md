# Windows Privacy & Debloat Tool - Architecture

## Overview

This application provides a safe, transparent, and reversible way to manage Windows 11 privacy settings and remove unwanted preinstalled applications.

## Architecture Layers

```
┌─────────────────────────────────────────────────────────────┐
│                    WinPrivacyDebloat.App                     │
│                         (WPF UI)                             │
│  ┌─────────────┐ ┌─────────────┐ ┌─────────────────────────┐│
│  │   Views     │ │ ViewModels  │ │      Converters         ││
│  └─────────────┘ └─────────────┘ └─────────────────────────┘│
└─────────────────────────────────────────────────────────────┘
                              │
                              ▼
┌─────────────────────────────────────────────────────────────┐
│                   WinPrivacyDebloat.Core                     │
│  ┌─────────────────────────────────────────────────────────┐│
│  │                      Services                            ││
│  │  ┌────────────┐ ┌────────────┐ ┌────────────┐          ││
│  │  │ Backup     │ │ Logging    │ │ TweakEngine│          ││
│  │  │ Service    │ │ Service    │ │            │          ││
│  │  └────────────┘ └────────────┘ └────────────┘          ││
│  │  ┌────────────┐ ┌────────────┐ ┌────────────┐          ││
│  │  │ Registry   │ │ PowerShell │ │ SystemInfo │          ││
│  │  │ Service    │ │ Service    │ │ Service    │          ││
│  │  └────────────┘ └────────────┘ └────────────┘          ││
│  └─────────────────────────────────────────────────────────┘│
│  ┌─────────────────────────────────────────────────────────┐│
│  │                       Models                             ││
│  │  Tweak, TweakCategory, TweakResult, BackupInfo, etc.    ││
│  └─────────────────────────────────────────────────────────┘│
│  ┌─────────────────────────────────────────────────────────┐│
│  │                        Data                              ││
│  │              tweaks.json (Rules File)                    ││
│  └─────────────────────────────────────────────────────────┘│
└─────────────────────────────────────────────────────────────┘
```

## Modules

### 1. Copilot Module
- Disables Windows Copilot via Group Policy registry keys
- Uses documented `HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsCopilot` key

### 2. Telemetry/Diagnostics Module
- Reduces diagnostic data collection to minimum allowed level
- Disables tailored experiences and advertising ID
- Uses Settings app equivalents via registry

### 3. Cloud/Consumer Features Module
- Disables consumer experience features (app suggestions, tips)
- Removes OneDrive setup prompts
- Disables cloud content suggestions

### 4. Startup/Services Module
- Lists and manages startup applications
- Only targets non-essential services with clear safety checks
- Never touches: Windows Update, Defender, networking, audio, GPU

### 5. App Removal Module
- Lists installed UWP/Store apps
- Allows selective removal with dependency checking
- Never removes framework packages unless explicitly requested

### 6. Backup/Restore Module
- Creates System Restore Points (when available)
- Exports registry keys before modification
- Maintains undo stack with full rollback capability

### 7. Logging Module
- Human-readable log files with timestamps
- Records: action, target, old value, new value, outcome
- Supports audit trail for all operations

## Data Flow

```
User Selection → Validation → Dry Run Preview → Confirmation
                                    ↓
                              Backup Creation
                                    ↓
                              Execute Changes
                                    ↓
                              Log Results
                                    ↓
                              Update UI State
```

## Safety Mechanisms

1. **Pre-flight Checks**
   - Verify Windows edition and build
   - Check for admin privileges
   - Validate tweak compatibility

2. **Backup-First Policy**
   - System Restore Point created before any changes
   - Individual registry keys exported
   - Undo plan generated and stored

3. **Dry Run Mode**
   - Shows exactly what will change
   - No modifications until explicit confirmation

4. **Risk Classification**
   - Low: Simple preference changes
   - Medium: May affect some features
   - High: Significant behavior changes (default OFF)

5. **Blocklist**
   - Hard-coded list of keys/services that are NEVER modified
   - Includes: Defender, Firewall, Windows Update, BitLocker
