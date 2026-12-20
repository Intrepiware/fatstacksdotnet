# Phase 1 release acceptance

**Approved for release by the owner on 2026-12-19.** The decision covers Fat Stacks.NET
1.0.0 for Windows x64, schema 2, identified in the [package record](#package-and-owner-checks).

> I approve Phase 1 for release with the documented limitations and deferrals.

The owner accepted the [manual deferrals](manual-tests-essential.md#deferred-checks--owner-decision-recorded),
minimum-width header truncation, nine skipped SQL transport cases and the limits of
the Windows reruns. The full suite predates the final fixes. The two later focused
runs passed 39 and 3 tests respectively. Deferred and skipped cases remain unverified.

## Verification history

T150, T151 and T156 are implemented. The previous Windows suite
passed 128, failed zero and skipped the disabled benchmark before the clipping fix.
The subsequent geometry tests failed at both scales with ArgumentNullException during
row lookup before measurement. The owner subsequently passed all four
[packaged manual cases](manual-tests-essential.md#phase-24-candidate).
The owner’s focused Windows rerun passed all 39 tests on the revised build. Retain Run 4 and T146.

## Phase 24 execution

- Linux x64, SDK 10.0.115. Tool and solution restore passed. Build with
  `dotnet build FatStacks.slnx --no-restore --artifacts-path artifacts/phase24`
  including SDK analyzers had zero warnings or errors. After whitespace cleanup,
  `dotnet format FatStacks.slnx --verify-no-changes --no-restore` passed.
- Portable tests passed 150/150. Both disposable SQL Server 2022 runs passed 65,
  failed zero and skipped nine across unavailable trusted, expired and plaintext
  endpoints. Live self-signed cases ran. Separate maintenance and runtime identities
  were used. Older and newer schema errors now identify required schema 2.
- The focused Windows assembly exited 150 before discovery because Linux lacks
  Microsoft.WindowsDesktop.App. Zero tests executed.
- **T152 and T157 passed.** The owner ran the filter below on Windows x64
  (Debug, .NET 10). **39 passed, 0 failed, 0 skipped in 1m 48.631s.**
  Both `EntryDetailRowFitsTheAccountButton` cases (1.0 and 1.5) realized the cell
  and passed the geometry, focusability, selection color and automation assertions.
  `SearchClosedAccountLinkAndRefreshWorkThroughTheRegister` and
  `SelectingScrolledPostingKeepsItVisibleWhenDetailsOpen` passed. The run also
  covered account read cancellation, pending saves, refresh and reconciliation
  through restart. This focused run excludes the T159 journal tests.

```powershell
dotnet test --project tests/FatStacks.WindowsChecks/FatStacks.WindowsChecks.csproj --filter 'FullyQualifiedName~EntryDetailRowFitsTheAccountButton|FullyQualifiedName~RegisterDesktopTests|FullyQualifiedName~RegisterJourneyTests|FullyQualifiedName~AccountSetupWindowTests|FullyQualifiedName~ReconciliationJourneyTests' --output Detailed
```

### Phase 25 journal checks

The owner ran the three T159 tests on Windows x64, Debug, .NET 10.
All three passed in 3.017 seconds with zero failures and zero skips.

| Test | Result | Observed coverage |
|---|---|---|
| `JournalCloseShortcutRespectsPendingSaveAndDoesNotSubmitAgain` | Pass, 234 ms | Close waited during save. Failure left the editor open for correction. Explicit close completed with one submission. |
| `DateShortcutTextInputUpdatesBothPickersAndRecoversInvalidText` | Pass, 993 ms | Accounting date accepted + and −. Both pickers accepted today shortcuts. T corrected invalid accounting text. |
| `DateShortcutsCrossMonthYearAndLeapDayWithoutChangingTheOtherDate` | Pass, 46 ms | Independent date changes crossed month, year and leap-day boundaries and respected minimum and maximum dates. |

The focused run checked editor lifetime and recovery. It did not compare every draft
field after failure, exercise a successful retry or measure invalid-text retention
after focus loss. The earlier full Windows run remains separate evidence.

### Package and owner checks

The earlier extracted package launched and tested a connection only. Phase 24
`scripts/Publish-Windows.ps1` produced `artifacts/win-x64-20261220-014109876`.
Archive `FatStacks-1.0.0-phase24-win-x64.zip` has SHA256
`10fc6a6fd4db418b3ca19997606d11da7ba4d5079a692845957f0b372911fe31`.
Static checks covered x64 PE, version 1.0.0, framework-dependent WindowsDesktop.App
10.0.0, grate 2.3.0, schema 2 SQL hashes and 61 license entries. Profiles, UDLs
and login provisioning were excluded.

**T154 / SC-006 and T158 passed.** The owner completed C01–C04 on the extracted
candidate. Personal opened with runtime credentials after initialization of an empty
synthetic database. After restart, entry 1 retained the USD 1,000 Bank debit and
USD 1,000 Equity credit. Balances were USD +1,000 and −1,000 respectively.
Switching to Test cleared Personal data. Test reopened automatically after restart.
Switching back restored Personal and its saved entry. The checklist does not record
an independent hash measurement for the owner's copy.

**T157 manual checks passed.** At 100% and 150%, the owner confirmed readable
underlined links, active and inactive selection contrast, keyboard focus, Enter and
click navigation with the same entry retained. The focused tests verified the account name and `EntryDetailAccount` automation ID.

Constitution review covered required property injection, operation-owned contexts,
book scope disposal, cancellable reads, guarded saves and explicit maintenance.
The FR/SC table below remains the underlying evidence. T155 records the owner’s
[deferred comparisons](manual-tests-essential.md#deferred-checks--owner-decision-recorded).

### Scenario evidence

Numbers follow the bullets in each story of [the specification](../spec.md).
Service and SQL results cover the indicated layer. Prior desktop evidence links to
the story records and predates this candidate. Current manual results above supplement these records.

| Scenario | Behavior | Evidence or gap |
|---|---|---|
| [US1/AC1](us1.md) | Profile persistence | Portable checks passed |
| [US1/AC2](us1.md) | Restart preference | Prior desktop evidence only |
| [US1/AC3](us1.md) | Failed switch preference | Portable checks passed |
| [US1/AC4](us1.md) | Startup fallback | Prior desktop evidence only |
| [US1/AC5](us1.md) | Connection fields | Prior desktop evidence only |
| [US1/AC6](us1.md) | Switch isolation | Portable checks passed |
| [US1/AC7](us1.md) | Failed switch cleanup | Prior desktop evidence only |
| [US1/AC8](us1.md) | Draft and write guards | Prior desktop evidence only |
| [US1/AC9](us1.md) | Initialization and schema | SQL checks passed |
| [US1/AC10](us1.md) | Local rename/remove | Portable checks passed |
| [US1/AC11](us1.md) | Stable profile IDs | Portable checks passed |
| [US1/AC12](us1.md) | Book mismatch | SQL checks passed |
| [US1/AC13](us1.md) | Preference write failure | Portable checks passed |
| [US2/AC1](us2.md) | Account classes | SQL checks passed |
| [US2/AC2](us2.md) | Rename and close | SQL checks passed |
| [US2/AC3](us2.md) | Five tabs | Prior desktop evidence only |
| [US2/AC4](us2.md) | Default groups | Portable checks passed |
| [US2/AC5](us2.md) | Group override | Portable checks passed |
| [US2/AC6](us2.md) | 90-day window | SQL checks passed |
| [US2/AC7](us2.md) | Filtered balances | SQL checks passed |
| [US2/AC8](us2.md) | Detail navigation | C03 passed at both scales. Geometry and UI Automation passed |
| [US2/AC9](us2.md) | Payment and Deposit | SQL checks passed |
| [US2/AC10](us2.md) | Refresh selection | Prior desktop evidence only |
| [US3/AC1](us3.md) | Balanced save | SQL checks passed |
| [US3/AC2](us3.md) | Invalid amounts | SQL checks passed |
| [US3/AC3](us3.md) | Exclusive fields | Prior desktop evidence only |
| [US3/AC4](us3.md) | Totals | Prior desktop evidence only |
| [US3/AC5](us3.md) | Error cues | Prior desktop evidence only |
| [US3/AC6](us3.md) | Rollback | SQL checks passed |
| [US3/AC7](us3.md) | Split suggestions | Prior desktop evidence only |
| [US3/AC8](us3.md) | Tab order | Prior desktop evidence only |
| [US3/AC9](us3.md) | Pending and failed saves | T159 passed pending close and single submission. See retry limitation above. |
| [US3/AC10](us3.md) | Conflict and identity | SQL checks passed |
| [US3/AC11](us3.md) | Changed line reset | SQL checks passed |
| [US3/AC12](us3.md) | Delete preview | Prior desktop evidence only |
| [US3/AC13](us3.md) | Book date | Prior defaults observed. Device-zone comparison open |
| [US3/AC14](us3.md) | Date keys | Both T159 date tests passed on Windows. |
| [US3/AC15](us3.md) | Precision limits | SQL checks passed |
| [US3/AC16](us3.md) | Literal text | SQL checks passed |
| [US4/AC1](us4.md) | Initial state and arrows | Prior desktop evidence only |
| [US4/AC2](us4.md) | Independent status persistence | SQL checks passed |
| [US4/AC3](us4.md) | Separate posting rows | SQL checks passed |
| [US4/AC4](us4.md) | Status-only update | SQL checks passed |
| [US4/AC5](us4.md) | Financial edit reset | SQL checks passed |
| [US5/AC1](us5.md) | Book currency | SQL checks passed |
| [US5/AC2](us5.md) | Mixed currency rejection | SQL checks passed |
| [US5/AC3](us5.md) | Currency lock | SQL checks passed |
| [US5/AC4](us5.md) | Opening quantity | SQL checks passed |
| [US5/AC5](us5.md) | Transfer | SQL checks passed |
| [US5/AC6](us5.md) | Unsupported actions | Prior desktop evidence only |

## Historical Phase 8 execution — 19 December 2026

Linux x64, SDK 10.0.115, disposable SQL Server 2022 with separate maintenance and runtime
logins. See the [quickstart](../quickstart.md) for the commands.

| Check                              | Result                                                                                                                                                                                                                                                                                                                                                                       |
| ---------------------------------- | ---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| Local tool and solution restore    | Passed, grate 2.3.0 and six projects                                                                                                                                                                                                                                                                                                                                         |
| Build and SDK analyzers            | Existing Debug DLLs denied replacement (MSB3021). `dotnet build FatStacks.slnx --artifacts-path artifacts/verify8` passed with zero warnings and errors.                                                                                                                                                                                                                     |
| Formatting                         | Solution-wide `dotnet format FatStacks.slnx --verify-no-changes --no-restore` passed after whitespace-only corrections in 13 existing files. The clean build and portable tests passed again.                                                                                                                                                                                |
| Service and portable desktop tests | 144 passed, including global exception reporting, journal diagnostics, merge fixtures and migration fingerprints.                                                                                                                                                                                                                                                            |
| SQL Server                         | **Final run 64 passed, zero failures, nine skipped.** Self-signed cases ran. Trusted, expired and plaintext endpoints were unavailable here. First run 60 passed, 12 endpoint skips and one definition comparison failure. SQL Server persisted CREATE OR ALTER as CREATE. After normalizing the initial DDL verb, all three focused definition and diagnostic cases passed. |
| WindowsChecks                      | Release launch exited 150 before discovery. Linux lacks Microsoft.WindowsDesktop.App. Zero executed here.                                                                                                                                                                                                                                                                    |
| Upgrade                            | Installed v1 from commit 3784fef on a disposable database. Deployed the published package twice via grate with the types mapping and database creation disabled. Version readings were 1, 2, 2. This tests schema deployment only.                                                                                                                                           |
| Publish                            | PowerShell 7.6.0 produced an x64 executable, framework-dependent runtime configuration, embedded icon, Fluent license, grate assemblies, SQL files and dependency notices. Installation and startup on Windows remain open.                                                                                                                                                  |
| Dependencies                       | `dotnet list FatStacks.slnx package --vulnerable --include-transitive --no-restore` reported no known vulnerabilities from NuGet.org for all six projects. The publish manifest lists 58 MIT packages, Dapper under Apache 2.0 and two file licenses (SNI and NativeInterop). See [dependency review](../../../docs/dependencies.md). No new runtime dependency.             |

## Requirement evidence

| Requirement                   | Verification and limits                                                                                                                                                                                                                                                                                                                                                                                                |
| ----------------------------- | ---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| FR-001–FR-006, SC-001         | [US1](us1.md) covers profile persistence, credential failure, identity and schema gates. [Windows profiles](windowschecks-2026-11-18.md) and [draft journeys](us5.md) cover switching, restart, Save, Discard, Cancel and failed Save. The [owner smoke test](manual-tests-essential.md) reports no stale data after switching.                                                                                        |
| FR-007–FR-008, FR-010–FR-012  | [US2](us2.md) and [M11–M26](manual-us2.md) cover account classes, hierarchy, closure, historical totals, literal search, split navigation and stable reload. The per-posting register supersedes netting.                                                                                                                                                                                                              |
| FR-009, SC-002                | Partial. [P01–P22](ui-parity.md) lists observed behavior, owner closeouts and missing visual and accessibility evidence.                                                                                                                                                                                                                                                                                               |
| FR-013–FR-018, SC-003, SC-004 | [Journal references](us3.md#exact-accounting-and-write-evidence) cover balance, edit, stale headers and line sets, rollback, duplicate submission guards and deletion. After opening 1,000, expense 25, salary 500, card payment 100, split 25, edit to 30 and deletion, Bank/Equity/Expenses/Income/Card equal 1,375/−1,000/25/−500/100. Injected failures preserved stored state and stale writes reported conflict. |
| FR-019–FR-020, SC-007         | [Journal](us3.md) and [holding](us5.md) cases cover date boundaries, currency locking and mismatch rejection. USD/EUR preserve 1.2300 and reject 1.001. JPY accepts 123 and rejects 1.23.                                                                                                                                                                                                                              |
| FR-021–FR-023, SC-005         | [US4](us4.md) covers all six distinct ordered status pairs, rereads, races and rollback. [US5](us5.md) covers reset warnings, reversion, retained quantity-only state and committed line IDs.                                                                                                                                                                                                                          |
| FR-024–FR-026, SC-003         | [US2](us2.md) verifies catalog mappings. [US5](us5.md) verifies holdings after transfer of 0.234567 units at USD 20.00. The source retains 1.000000 at USD 80.00. Total 1.234567 at USD 100.00. Pricing and trading remain excluded.                                                                                                                                                                                   |
| FR-027                        | [Source review disposition](../architecture-review.md#phase-8-disposition) and constitution assessment below.                                                                                                                                                                                                                                                                                                          |
| FR-028–FR-029                 | [US1](us1.md) runtime permission tests, [US3](us3.md) parameter binding and literal text, and SQL/application sentinel tests. Trace and returned errors retained safe operation names without synthetic secrets or financial values.                                                                                                                                                                                   |
| FR-030                        | [Dedicated endpoints](us1.md#phase-23-dedicated-transport-verification) previously passed nine live cases. No server explicitly rejecting encryption was available. Plaintext fallback has policy coverage only.                                                                                                                                                                                                       |
| FR-031–FR-032                 | [Release guide](../../../docs/releases/phase-1.md) records explicit upgrades, compatibility and recovery. Schema tests reject missing and incompatible versions. No automatic repair, storage encryption or backup management added.                                                                                                                                                                                   |
| FR-033                        | Temporary repositories using the actual attributes produced readable diffs and unresolved non-overlapping changes for procedures and views. All three dbo procedures matched the package. There are no current views. Six normalized migration fingerprints protect the published scripts. Scripts 001–004 are unchanged from the v1 tree.                                                                             |
| SC-006 | Passed in C01–C02. See the owner results above. |
| SC-008                        | [Owner benchmark, Run 4](performance.md) used 100 accounts and 10,000 entries on the agreed Windows machine. Selection, search and refresh each met two seconds in 20/20 trials against the 19/20 threshold.                                                                                                                                                                                                           |

## Constitution self-review

Principles I, II and VII retain the existing service boundaries, target framework and
single-user scope. Phase 8 changes tests, distribution and guidance and applies whitespace corrections to existing C# files. Principle III uses
disposable Git and SQL fixtures, recorded accounting references and owner measurements.
Principle V has partial evidence. The owner deferred broad scaling, focus and spoken-label comparisons in the [parity record](ui-parity.md).
Principles IV and VI are supported by role separation, redaction, exact decimal assertions,
rollback and conflict tests. Principle VIII is covered by the dependency inventory and audit
above. Repeat security review before any multi-user expansion.

## Windows follow-up — 19 December 2026 (partial)

The extracted Windows x64 package launched and displayed the disconnected shell. QA connection test was usable with no book activated; it warned that the server certificate was unverified.

WindowsChecks did not run: the build exited 1 with MSB3027/MSB3021 because FatStacks.Desktop (PID 18656) locked the output DLLs. Close the locking app safely and rerun; manual comparisons and final acceptance remain open.
Follow-up rerun: after the visible QA windows were closed, the locked-DLL retries cleared and WindowsChecks completed with 127 passed, 1 failed, and 1 skipped (129 total; exit 2; 9m13s). SearchClosedAccountLinkAndRefreshWorkThroughTheRegister failed because the reported detail link "Closed counter" was not found in EntryDetails; a split link labeled "Closed counter" was visible during the run, but the cause remains unverified. RepresentativeRegisterMeetsWindowsResponseTarget was skipped as inconclusive because FATSTACKS_RUN_REGISTER_BENCHMARK=1 was not set. The lock screen appeared briefly during the run. This automated result does not complete the manual parity checks or final acceptance.
Manual UI observations (partial): the UAT shell was captured at its initial size and at the minimum reached with the Windows Size menu. The window snips are `../../.workspace/ph01-us02/screenshots/p01-uat-default-2026-12-19.png` and `../../.workspace/ph01-us02/screenshots/p01-uat-minimum-2026-12-19.png` (local ignored evidence). At minimum width, the Payee / Description and Category register headers were visibly truncated. The prior reference screenshot was unavailable locally, and high-DPI layout and full P01 comparison remain unverified.

P03 partial: clicking Banks and Credit Cards, then using Right Arrow from the selected tab, moved through Investments, Loans Payable and Other with selected styling and corresponding account lists. Other displayed multiple type sections and an overridden credit-card fixture. This does not establish complete routing, keyboard, UIA or screen-reader parity; the P01-P22 matrix remains open.
Further synthetic UAT observations (partial): the shell showed profile/book context "UAT — uat", a split account rail/register, actions and bottom status. Paycheck - ePayPolicy showed 12 recent deposits totaling USD 1,510.00; 0-Groceries showed five payments and a red USD -956.10 balance. Alternating rows, numeric columns and reconciliation markers were visible. No older opening entry or side-by-side reference was checked, so P02 and P05–P07 remain incomplete.

P08/P09 partial: in CC-American Express, lowercase "groceries" matched five counter-account rows out of 12. The latest Randalls row retained its USD 1,201.40 running balance before and after filtering. Selecting the entry showed two linked postings (0-Groceries credit 250.00 and CC-American Express debit 250.00); following each link navigated between those registers while retaining the entry detail. Description search and closed-account links remain unverified.

Targeted Windows follow-up (2026-12-19, interactive desktop, build enabled): after the detail-link control and test changes, `dotnet test --project tests/FatStacks.WindowsChecks/FatStacks.WindowsChecks.csproj --filter 'FullyQualifiedName~SearchClosedAccountLinkAndRefreshWorkThroughTheRegister' --output Detailed` passed: 1 total, 1 succeeded, 0 failed, 0 skipped; 26s 930ms. The runner navigated to the synthetic closed counter and refreshed to its renamed account. This isolated retry does not replace the earlier full-suite 127/1/1 result, the skipped benchmark, or the outstanding manual parity and final acceptance work. See `ui-parity.md` for later source and UAT spot checks.

Full Windows follow-up (2026-12-19, interactive desktop, build enabled): after the detail-link control and test changes, `dotnet test --project tests/FatStacks.WindowsChecks/FatStacks.WindowsChecks.csproj` reported Passed: 129 total, 128 succeeded, 0 failed, 1 skipped, duration 7m27s036ms. `RepresentativeRegisterMeetsWindowsResponseTarget` was skipped as inconclusive because `FATSTACKS_RUN_REGISTER_BENCHMARK=1` was not set on the agreed interactive Windows machine. The earlier full-run failure and targeted retry remain historical evidence. This rerun predates the pending detail-link clipping fix and does not establish full manual parity, accessibility, or final acceptance.

Focused post-clipping-fix Windows check (2026-12-19): `EntryDetailRowFitsTheAccountButton` failed both 1.0 and 1.5 data rows (2 total, 0 passed, 2 failed, 0 skipped; exit 2; 4s099ms). Both threw `System.ArgumentNullException` for `dataGridRow` in `DataGridColumn.GetCellContent` at `WindowBehaviorTests.cs:45`, before the intended geometry assertions. This is a test failure, not evidence of production clipping. The synthetic test is being repaired; the prior full 128/0/1 run predates the clipping fix and does not establish post-fix acceptance.
