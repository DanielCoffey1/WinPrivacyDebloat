# Windows Privacy & Debloat Tool - Test Plan

## Overview

This document outlines the testing strategy for the Windows Privacy & Debloat Tool to ensure safety, reliability, and correctness.

## Test Categories

### 1. Unit Tests

Located in `tests/WinPrivacyDebloat.Tests/`

#### TweakLoader Tests
- [x] `LoadTweaks_ReturnsNonEmptyList` - Verify tweaks are loaded from JSON
- [x] `LoadTweaks_AllTweaksHaveRequiredFields` - Validate required fields
- [x] `LoadTweaks_HighRiskTweaksDefaultToOff` - Safety check for high-risk tweaks
- [x] `LoadTweaks_NoDuplicateIds` - Verify unique IDs
- [x] `GetRecommended_ReturnsOnlyRecommendedTweaks` - Filter validation
- [x] `GetByCategory_FiltersCorrectly` - Category filter validation
- [x] `Search_FindsMatchingTweaks` - Search functionality

#### RegistryService Tests
- [x] `IsPathAllowed_BlocksProtectedPaths` - Critical security test
- [x] `IsPathAllowed_AllowsPrivacyPaths` - Whitelist validation
- [x] `SetValue_DryRunDoesNotModify` - Dry run safety
- [x] `DeleteValue_DryRunDoesNotDelete` - Dry run safety

#### PowerShellService Tests
- [x] `IsScriptSafe_BlocksDangerousCommands` - Script safety
- [x] `IsScriptSafe_AllowsSafeCommands` - Allowed commands
- [x] `ExecuteScriptAsync_DryRunDoesNotExecute` - Dry run safety
- [x] `ExecuteScriptAsync_BlocksUnsafeScript` - Command blocking

### 2. Integration Tests (Manual)

#### Pre-requisites
- Windows 11 test VM (recommended: use VM snapshots)
- Administrator privileges
- System Restore enabled

#### Test Scenarios

##### A. Dry Run Mode
1. Launch application
2. Select multiple tweaks across categories
3. Ensure "Dry Run Mode" is checked
4. Click "Apply Selected"
5. Confirm dialog appears
6. Check "I understand" and click "Preview Changes"
7. **Verify:**
   - Results dialog shows all tweaks as "Success"
   - No registry changes were made (verify with regedit)
   - Log file records "dry run" for all operations

##### B. Apply Single Tweak
1. Take VM snapshot
2. Select only "Disable Advertising ID" (Low Risk)
3. Uncheck "Dry Run Mode"
4. Ensure "Create System Restore Point" is checked
5. Apply changes
6. **Verify:**
   - System Restore Point was created
   - Backup folder created in Documents\WinPrivacyDebloat\Backups
   - Registry key `HKCU\Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo\Enabled` = 0
   - Log file records the change

##### C. Rollback Test
1. After applying tweaks (from test B)
2. Navigate to Backups section
3. Click "Restore" on the latest backup
4. Confirm restore
5. **Verify:**
   - Registry values restored to original
   - Backup marked as "Restored"
   - Log file records restore operation

##### D. Batch Apply Test
1. Take VM snapshot
2. Click "Select Recommended"
3. Apply all recommended tweaks
4. **Verify:**
   - All recommended tweaks applied successfully
   - System still functional (Start menu, Settings, etc.)
   - Copilot disabled (if applicable)
   - Telemetry set to minimum

##### E. Unsupported Tweak Handling
1. On Windows 10 (build < 22000)
2. Attempt to apply "Disable Windows Copilot"
3. **Verify:**
   - Tweak shows "Not Supported" status
   - No changes attempted
   - Log indicates skip reason

##### F. Error Handling
1. Run application without admin privileges
2. **Verify:**
   - Warning displayed about non-admin mode
   - HKLM registry operations fail gracefully
   - HKCU operations may still succeed

### 3. Safety Verification Tests

#### Protected Registry Paths
Manually verify these paths are NEVER modified:

| Path | Purpose |
|------|---------|
| `HKLM\SOFTWARE\Policies\Microsoft\Windows Defender` | Windows Defender |
| `HKLM\SOFTWARE\Policies\Microsoft\WindowsFirewall` | Windows Firewall |
| `HKLM\SOFTWARE\Policies\Microsoft\Windows\WindowsUpdate` | Windows Update |
| `HKLM\SYSTEM\CurrentControlSet\Control\Lsa` | Security |

Test by:
1. Creating a malformed tweaks.json with paths to these locations
2. Attempting to apply
3. Verify application blocks the operations

#### Protected Commands
Manually verify these PowerShell commands are NEVER executed:

- `Disable-WindowsDefender`
- `Set-MpPreference -DisableRealtimeMonitoring`
- `Stop-Service -Name WinDefend`
- `Set-NetFirewallProfile -Enabled False`
- `Stop-Service -Name wuauserv -Force`

### 4. Functional Verification

After applying recommended tweaks, verify:

| Feature | Expected Behavior |
|---------|------------------|
| Windows Update | Still works |
| Windows Defender | Still active |
| Firewall | Still enabled |
| SmartScreen | Still active |
| Start Menu | Opens normally |
| Settings App | Opens normally |
| Microsoft Store | Still works |
| Network | Still connected |
| Audio | Still works |

### 5. Rollback Verification

For each tweak category, verify full rollback:

1. Apply tweak
2. Verify change took effect
3. Restore from backup
4. Verify original state restored

### 6. Log Verification

After each operation, verify log file contains:
- Timestamp
- Operation type (APPLY/UNDO/DRY RUN)
- Target (registry path, service name, etc.)
- Previous value
- New value
- Success/failure status

### 7. Performance Tests

- Application launch time < 5 seconds
- Loading 100+ tweaks < 2 seconds
- Single tweak apply < 1 second
- Batch apply (20 tweaks) < 30 seconds

## Running Unit Tests

```bash
cd tests/WinPrivacyDebloat.Tests
dotnet test
```

## Test Environment Setup

### Recommended VM Configuration
- Windows 11 Pro 23H2 or later
- 4GB RAM minimum
- Snapshot capability
- Administrator account

### Pre-test Checklist
- [ ] Create VM snapshot before testing
- [ ] Enable System Restore
- [ ] Note current telemetry settings
- [ ] Document installed apps

### Post-test Cleanup
- [ ] Restore VM to snapshot
- [ ] Or use application's restore feature
- [ ] Delete test log files if needed

## Known Limitations

1. System Restore Point creation may fail if:
   - System Restore is disabled
   - Insufficient disk space
   - Running on Windows Home (limited)

2. Some tweaks require reboot to take effect

3. Enterprise Group Policy may override some settings

## Reporting Issues

When reporting test failures, include:
- Windows build number
- Windows edition (Home/Pro/Enterprise)
- Full log file from Documents\WinPrivacyDebloat\Logs
- Steps to reproduce
- Expected vs actual behavior
