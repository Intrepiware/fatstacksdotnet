# Essential manual tests

## Phase 24 candidate

Run C01–C04 in order. One packaged run covers the owner walkthrough and package checks.
The owner must check whether the [README](../../../README.md#prepare-a-book) and
[quickstart](../quickstart.md#initialize-and-open-two-books) work from an empty database.
Automated tests cannot establish whether the instructions are sufficient or the selected
text and focus cue are legible on your display.

### Record this run

- Tester and date \***\*\_\_\*\***
- Windows version, display resolution and original scale \***\*\_\_\*\***
- Package filename, SHA256 and desktop runtime version \***\*\_\_\*\***
- SQL Server version, synthetic database aliases and book time zone \***\*\_\_\*\***
- Evidence folder \***\*\_\_\*\***

Check a box only after observing all expected results. Replace **Unverified** with
**Pass**, **Fail** or **Blocked**. Record the case, step, actual result and any missing
prerequisite. Keep failed attempts when you rerun a case. If the guide needs a workaround,
record where you got stuck and repeat the affected steps after correction.
Keep credentials and connection details out of the evidence.

### Preparation

Use Windows 11 x64 with the .NET 10 x64 Desktop Runtime. Prepare two distinct empty
disposable SQL Server databases, A and B. Use separate runtime and maintenance logins.
Have an operator available to grant the runtime role after each initialization.
Never use real books or the initialized UAT database.

Open a fresh PowerShell window at the repository root. Compare the hash with the
[package record](acceptance.md#package-and-owner-checks) before extracting.
Use this same shell for every launch. Wait for the app to exit before relaunching.

```powershell
$zip = Resolve-Path '.\artifacts\FatStacks-1.0.0-phase24-win-x64.zip'
Get-FileHash -Algorithm SHA256 -Path $zip
dotnet --list-runtimes
```

```powershell
$run = New-Item -ItemType Directory -Path (Join-Path $env:TEMP ([guid]::NewGuid().ToString()))
$env:FATSTACKS_PROFILE_PATH = Join-Path $run.FullName 'profiles.json'
Expand-Archive -LiteralPath $zip -DestinationPath (Join-Path $run.FullName 'app')
Set-Location (Join-Path $run.FullName 'app')
.\FatStacks.Desktop.exe
```

### C01 — Initialize the first packaged book

- [x] **First runtime open passed** (T154, T158).

**Prerequisites:** Complete Preparation. Stop if any existing profile appears.

| Step | Action                                                                                                                                                                                                   | Expected result                                                                                   |
| ---- | -------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | ------------------------------------------------------------------------------------------------- |
| 1    | Inspect Connections. Choose **New profile**, enter Personal, server, database A and runtime credentials. Select **Save profile**.                                                                        | The packaged app starts with isolated settings. Personal appears in the list.                     |
| 2    | Select Personal and **Initialize database…**. Confirm A. Use the maintenance identity, book name Personal, USD and your Windows time zone. Select **Initialize**, wait for success and select **Close**. | Initialization succeeds for A. The profile still uses the runtime identity.                       |
| 3    | Have the operator map the runtime login to a user in A and add it to FatStacksRuntime. Select Personal, **Test**, then **Open** with runtime credentials.                                                | The connection succeeds. Personal opens with the expected book identity and no existing accounts. |

**Current result:** Pass.

### C02 — Save and reopen the first balanced entry

- [x] **Owner walkthrough passed** (T154, SC-006, T158).

**Prerequisites:** C01 passed. Use today in the book time zone.

| Step | Action                                                                                                                                            | Expected result                                                                                                                           |
| ---- | ------------------------------------------------------------------------------------------------------------------------------------------------- | ----------------------------------------------------------------------------------------------------------------------------------------- |
| 1    | Open **Accounts**. Create Bank with type Bank and Equity with type Equity. Set both open dates to today. Save each separately and close Accounts. | Bank appears under Banks and Equity under Other. Both start at zero.                                                                      |
| 2    | Select Bank and **New entry**. Enter description Candidate opening. Debit Bank 1000 and credit Equity 1000.                                       | The editor shows balanced totals of USD 1,000.00 on each side.                                                                            |
| 3    | Select **Save** once. Select Candidate opening and record its entry ID.                                                                           | Bank has one Deposit of USD 1,000.00. Details show exactly two lines.                                                                     |
| 4    | Close the app. Run `.\FatStacks.Desktop.exe` again. Select Bank and the saved entry.                                                              | Personal reopens automatically. The same entry has a Bank debit of 1,000.00 and Equity credit of 1,000.00. Bank balance is USD +1,000.00. |
| 5    | Select Equity under Other and inspect the entry.                                                                                                  | The same entry appears once. Equity balance is USD −1,000.00.                                                                             |

**Current result:** Pass. Values after restart appear below.

| Entry ID | Bank debit | Equity credit | Bank balance | Equity balance | Guide issues |
| -------- | ---------- | ------------- | ------------ | -------------- | ------------ |
| 1        | 1000       | 1000          | +1000        | -1000          |              |

### C03 — Inspect the two detail links at both scales

- [x] **100% passed** (T157, P09).
- [x] **150% passed** (T157, P09).

**Prerequisites:** Use the saved C02 entry. Run all steps at 100%, then 150% in
Windows Settings → System → Display. Relaunch the packaged app if needed.
Only this focused scale check remains in scope.

| Step | Action                                                                                                              | Expected result                                                                                                       |
| ---- | ------------------------------------------------------------------------------------------------------------------- | --------------------------------------------------------------------------------------------------------------------- |
| 1    | Select Bank and Candidate opening. Inspect both account links in the bottom details pane.                           | Both names and underlines fit vertically. No letters are cut off.                                                     |
| 2    | Select each detail row using a non-link cell. Move focus to the search field without typing, then back to the grid. | Both names remain legible against the selected background with focus inside and outside the grid.                     |
| 3    | Tab from the register to the Equity link. Press Enter.                                                              | A visible focus cue identifies Equity before activation. Equity opens with the same entry ID and both lines retained. |
| 4    | Click the Bank link.                                                                                                | Bank opens with the same entry ID, both lines and the original balance.                                               |

**Current result at 100%:** Pass. All tests passed as expected.

**Current result at 150%:** Pass. All tests passed as expected.

Restore the original display scale even if a step fails.

### C04 — Switch books and restart the package

- [x] **Two-book restart passed** (T158).

**Prerequisites:** Personal is open. B is still empty.

| Step | Action                                                                                                                                 | Expected result                                                                                    |
| ---- | -------------------------------------------------------------------------------------------------------------------------------------- | -------------------------------------------------------------------------------------------------- |
| 1    | Open **Connections**. Repeat C01 with **New profile**, Test, database B, book Test and EUR. Grant the runtime role in B and open Test. | Test has a different book identity. No Personal accounts, opening entry or details remain visible. |
| 2    | Exit and run `.\FatStacks.Desktop.exe` again.                                                                                          | Test reopens automatically with its own identity and empty book.                                   |
| 3    | Open Connections and switch back to Personal with runtime credentials. Select Bank and Candidate opening.                              | Both profiles remain available. Personal retains the C02 entry ID, both lines and balances.        |

**Current result:** Pass.

Exit the application and close the temporary PowerShell window. Retain the evidence
and follow the operator's cleanup procedure for disposable databases.

### Separate automated evidence

The [focused WindowsChecks run](acceptance.md#phase-24-execution) passed all 39
cases, including geometry at 1.0 and 1.5, account-link automation, navigation,
scrolling and reconciliation. This completes T152 and the automated portion of T157.

## Prior checks and scope decisions

### Essential manual checks

1. [x] **Account setup and closure: M11 and M16.** Verify a representative account from each type group gets the expected class and placement, then check that an invalid close date is rejected and a valid one preserves the account and its history.
2. [x] **Unsaved account edits: M15.** Close without saving and confirm the edit wasn’t persisted. M29 covers keeping a draft while searching and switching views.
3. [x] **Populated-register visual check: M25/P06.** Confirm amounts, currency, selection, negative-balance color, row markers, and Payment/Deposit hover text at the tested display scale. M24 includes the long-split viewport check.
4. [x] **End-to-end write and switch smoke test.** In a disposable book, save and reload a journal entry, change a reconciliation status, then switch books. Confirm the saved values and statuses persist and the new book doesn’t show stale data. This is a quick confidence check alongside the focused US3–US5 journeys.

**Execution record:** The owner reports completing all four checks, including the end-to-end write and switch smoke test. Detailed outcomes and screenshots are not recorded in this summary; see the corresponding manual validation records where available.

### Deferred checks — owner decision recorded

- [x] Defer the exhaustive P01–P22 parity matrix, repeated screenshots across every scale, and the broad remaining 150% and screen-reader observations. This accepts incomplete FR-009/SC-002 visual and accessibility evidence; it does not mark those observations as passed.
- [x] Do not repeat M21–M26 or M02/M32: the manual checklist and later retests already cover them (M32 is superseded by M33).
- [x] Do not repeat the detailed US3–US5 journeys for editing, deletion, security holdings, warnings, and date boundaries; their focused Windows tests and recorded manual results are existing evidence.

The owner confirmed C01–C04 passed. No further manual cases remain in scope. Deferred comparisons remain unverified.
