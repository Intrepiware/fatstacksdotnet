# Phase 1 Windows candidate 1.0.0

This candidate supports switching SQL books, hierarchical accounts, searchable registers,
balanced journal entries and reconciliation by posting. Schema 2 adds security precision
locks and holding history for opening positions and same-security transfers.

## Build and install

From the checkout root with SDK 10.0.115 and PowerShell 7, run
`pwsh -File scripts/Publish-Windows.ps1`. Keep the complete timestamped folder under
`artifacts`, including Assets, licenses, the database package and grate 2.3.0 libraries.
The application icon is embedded. No standalone grate tool is needed for initial setup.

Install the Microsoft .NET 10 Desktop Runtime for Windows x64 on Windows 11 x64.
Check that `dotnet --list-runtimes` includes Microsoft.WindowsDesktop.App 10.0.x.
Close FatStacks.Desktop before installing or updating. Copy the entire candidate to a
new local folder and point the shortcut to FatStacks.Desktop.exe there. Keep the prior
folder until compatibility is verified. Profiles live in
`%LOCALAPPDATA%\FatStacks\profiles.json` unless FATSTACKS_PROFILE_PATH overrides it.
Credentials are protected for the Windows user. Leave the settings file in place.

## SQL Server 2022 or later

For a new empty database, use Initialize with maintenance credentials, confirm the
database and book settings, then use a separate login mapped to FatStacksRuntime.
For an existing v1 book, close all clients and deploy the supplied database folder
with grate 2.3.0 under a maintenance identity. With the local tool restored, Windows
authentication and an existing database, run from the checkout root, substituting
the actual server, database and published folder.

```powershell
dotnet grate --connectionstring "Server=SERVER;Database=BOOK;Integrated Security=True;Encrypt=True" --sqlfilesdirectory "C:\FatStacks\database" --folders "runfirstafterup=types" --createdatabase=false
```

Verify the migration history, runtime grants and the single dbo.SchemaVersion row
(Version 2) before opening. Open and reconnect never upgrade a book. For future
incompatible changes, add a numbered up script, update the application's expected
version and publish the new version in afterMigration only after deployment succeeds.

## Recovery effects

| Script | Effect and recovery limit |
|---|---|
| 001 | Creates catalogs, Book and schema metadata. Dropping them destroys book identity and configuration. |
| 002 | Creates Account. Preserve IDs and hierarchy when repairing references. |
| 003 | Creates journal headers and lines. Dropping them loses entries and reconciliation history. |
| 004 | Adds securities and their relationships. Preserve definitions referenced by movements. |
| 005 | Locks precision for existing movements. Removing the lock could permit incompatible precision changes. |
| 006 | Adds the holding-history function. Restore a compatible function before enabling dependent writes. |

If deployment fails, stay disconnected. Inspect transaction rollback and grate history,
correct the cause and rerun explicit maintenance. Preserve applied scripts. For committed
changes use a reviewed forward migration or an operator-managed restore to a compatible
state. Restoring an older database can lose subsequent writes. Replacing application files
alone leaves SQL changes intact. Never force a version marker to bypass compatibility.
