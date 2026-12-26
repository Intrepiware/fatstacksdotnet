# Fat Stacks.NET

A single-user Windows accounting application on .NET 10 and SQL Server.
The desktop supports book setup and switching, account registers, journal entries, and reconciliation.
The Book menu provides settings, security definitions, opening holdings, and same-security transfers.

## Build and run

Use Windows 11 x64, the .NET SDK pinned in global.json, and SQL Server 2022 or later. Visual
Studio users need the .NET desktop development workload. Install the .NET 10 desktop runtime
to run a framework-dependent build without the SDK.

For a packaged build, follow the [Windows installation and upgrade guide](docs/releases/phase-1.md).
The [acceptance report](specs/001-sql-desktop-foundation/validation/acceptance.md) lists outstanding Windows checks.

From the repository root, with Git on PATH for the SQL definition tests, run the following commands.

```powershell
dotnet tool restore
dotnet restore FatStacks.slnx
dotnet build FatStacks.slnx --no-restore
dotnet test --project tests/FatStacks.Tests/FatStacks.Tests.csproj --no-build
dotnet run --project src/FatStacks.Desktop/FatStacks.Desktop.csproj
```

Linux can build the Windows target and run the service/SQL tests. It cannot run WPF or Windows
credential protection. A Linux build does not establish Windows runtime compatibility.

## Prepare a book

1. Use an existing empty SQL database. This application does not install SQL Server or create
   a database. SQL TCP/IP must be enabled when the server is reached over a network.
2. Open Connections. Enter a friendly name, server, database, and runtime authentication.
   Use a non-administrator runtime login with no schema-change permissions.
3. Select Initialize database. Enter a book name, USD/EUR/JPY currency, and Windows time zone.
   Supply a separate maintenance identity with schema deployment privileges. These maintenance
   credentials are used only for this action and are not saved.
4. Initialization runs the packaged grate migrations, creates the FatStacksRuntime database
   role, then creates one book. A repeat preserves an existing compatible book. Unrelated and
   incompatible schemas are rejected without alteration.
5. An operator maps the runtime login to a user in the selected database and adds that user to
   FatStacksRuntime. Do not add it to db_owner, db_ddladmin, or server administrator roles.
6. Save/Open the profile using the runtime login. Its logical Book ID is pinned after a
   successful association. Later identity mismatches require explicit Reassociate book.

The application expects stored schema version 2. Existing version 1 books require the
[US5 grate maintenance deployment](database/README.md#us5-journal-package-compatibility). Missing, unreadable, or unequal version is
fatal to that connection attempt. The connection dialog remains available. Opening never
initializes or upgrades a schema. Use explicit maintenance for later schema changes.

### Upgrade an existing book

Close all FatStacks clients before deploying schema changes. Use the version-specific
maintenance instructions in the [release guide](docs/releases/phase-1.md) with the packaged
database files and a separate identity with schema deployment privileges. The guide includes
the grate command and post-deployment checks for the current v1-to-v2 upgrade. Keep maintenance
credentials out of command arguments and logs; use a secure local invocation method. Verify the
migration history, runtime grants, and stored schema version before opening the updated app.
Opening a book never applies migrations. For package-specific details and recovery limits, see
the [database deployment guide](database/README.md).

### Verify the first entry in a synthetic book

Before launching, use a fresh PowerShell session and isolate settings for the entire exercise.

```powershell
$folder = New-Item -ItemType Directory -Path (Join-Path $env:TEMP ([guid]::NewGuid().ToString()))
$env:FATSTACKS_PROFILE_PATH = Join-Path $folder.FullName 'profiles.json'
```

Follow [Prepare a book](#prepare-a-book) with an empty synthetic database and USD.
In Accounts, create Bank (Assets) and Equity (Equity) with opening dates on or before
the entry date. From Bank, create a new journal entry. Debit Bank 1,000.00 and credit
Equity 1,000.00. Save once. Close and reopen the app from the same shell. Check both
lines in the saved entry and balances of USD +1,000.00 and USD -1,000.00 respectively.
For the second database and restart checks, follow the
[quickstart](specs/001-sql-desktop-foundation/quickstart.md#initialize-and-open-two-books).

## Profiles and connection behavior

Profiles live in `%LOCALAPPDATA%/FatStacks/profiles.json`. Windows DPAPI protects each complete
connection string for the current user. Friendly names and Book/profile IDs remain readable.
To use an isolated settings file, set FATSTACKS_PROFILE_PATH before launch. Keep that path
outside the repository or in an ignored secret folder. A different Windows user cannot unlock
saved credentials. An unreadable profile file is preserved and must be restored or corrected
before it can be replaced.

A successful Open remembers the profile ID. Test and failed switches do not change that
preference. Renaming preserves IDs. Removing a profile changes local settings only; disconnect
it first. Switching clears prior session state and cancels obsolete reads. Resolve unsaved edits
with Save, Discard or Cancel. A failed save keeps the draft in its original book.
Wait for outstanding writes to finish before switching.

TLS is preferred. Self-signed/expired certificate trust and plaintext connections produce visible
non-blocking warnings. An unverified certificate does not authenticate the server. Authentication
failures remain errors. The connection dialog exposes transport options when needed.

## Tests and evidence

See [docs/testing.md](docs/testing.md), [database/README.md](database/README.md), and
[US1 validation](specs/001-sql-desktop-foundation/validation/us1.md). Credentials stay in environment
variables or ignored local files. Do not put passwords in commands, source, or logs.

The application does not manage backups, storage encryption, or automatic migration recovery.
Operators may manage their own backups. Use the release guide
for version-specific compatibility and recovery instructions.
