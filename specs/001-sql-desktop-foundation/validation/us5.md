# US5 validation

The .NET 10.0.115 solution build on Linux completed with zero warnings and errors, including the WPF application and Windows journey project. Tests used a temporary Linux build directory and isolated SQL Server 2022 databases with separate maintenance and runtime logins.

## Reference holdings

| After the USD 20.00 transfer | Units | Carrying amount |
|---|---:|---:|
| Source investment account | 1.000000 | USD 80.00 |
| Receiving investment account | 0.234567 | USD 20.00 |
| Total | 1.234567 | USD 100.00 |

The opening debited the source investment account and credited Equity. The SQL tests rejected a transfer dated before the opening, transfers exceeding either available balance, and transfers that would exhaust only one balance. An opening reduction to 0.200000 units and deletion of the opening both failed while the later transfer existed. A valid opening amendment to 2.000000 units reset the holding line to Uncleared. The offset retained its Reconciling status after reload.

Typed openings in separate USD, EUR, and JPY books preserved fractional units independently of currency precision. The tests rejected foreign-currency lines and excess decimal places. After deletion of the last entry, both the book currency and the security's declared precision stayed locked. Renaming retained the security ID. In the first-save/currency-change race, exactly one operation succeeded.

## Automated runs

| Run | Result |
|---|---|
| Portable tests | 122 passed |
| SQL suite, including journal and reconciliation regressions | 57 passed, 12 dedicated TLS cases skipped because their endpoints were unconfigured |
| Focused securities, journal-write and reconciliation SQL tests | 20 passed |
| Version 1 upgrade | Applied the US5 SQL scripts to an isolated version 1 schema containing a balanced USD 100.00 entry. Verified version 2, the original debit total, and the cleared line. |
| Interactive Windows journey | The initial run timed out selecting First in the Debit picker. After the account choices exposed their paths to UI Automation, the Windows rerun passed. |
| Full local `dotnet test` run | 291 succeeded, 0 failed, 13 skipped, 304 total; 3m22.355s. The WindowsChecks assembly passed in 3m21.959s and the SQL suite passed in 1m39.946s. The skips were 12 unconfigured transport fixtures and the opt-in register benchmark. |

The owner reports the rerun and full test command passed on Windows. The Windows journey
therefore no longer has a pending rerun.

The Windows journey creates the definition and both entries through the Book menu, checks the locked currency control, and reads back the resulting positions. On an interactive Windows desktop with the SQL fixtures configured, run it from the repository root after building the solution.

```powershell
dotnet test --project tests/FatStacks.WindowsChecks/FatStacks.WindowsChecks.csproj --no-build --filter "FullyQualifiedName~SecurityJourneyTests"
```

## Phase 23 editor verification

The portable composition test resolved the settings, security and holding view models in successive book scopes. Cancelling a delayed holding read left the editor empty and the next scope received its own session token. The draft-switch command tests covered saving into the original book, discarding, cancelling and a rejected save. Date input tests covered book-local today, blank input, invalid text, leap day and both date limits. The holding warning regression checked the postings named for account-only and carrying-amount changes and removal of the warning on reversion.

Real SQL opening amendments verified both cases. Moving the investment posting reset only that line and preserved the Reconciling Equity offset. Changing the carrying amount reset both reconciled postings. The returned reset IDs matched the affected persisted line IDs.

The revised Windows journeys compiled. The Linux host could not start the WPF runtime. The previously recorded US5 and T134 passes predate these changes. The owner ran the focused journeys against the current Windows build:

```powershell
dotnet build FatStacks.slnx
dotnet test --project tests/FatStacks.WindowsChecks/FatStacks.WindowsChecks.csproj --no-build --filter "FullyQualifiedName~DraftSwitchJourneyTests|FullyQualifiedName~HoldingEditorTests"
```

The solution build succeeded. The focused Windows run passed all 8 cases, with 0 failures and
0 skips; duration was 56.757 seconds. Draft switching covered Save, Discard, Cancel, and failed
Save. Holding editor coverage exercised date input, account and carrying-amount amendments,
warning reversion, and reset IDs matching the generated notice.
