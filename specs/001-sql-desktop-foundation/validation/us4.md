# US4 line reconciliation verification

## Portable and SQL results

The Linux x64 solution build included the WPF application and Windows checks. All 116 portable
tests passed. The repeated-posting view-model cases retained the selected line and its displayed
status and balance on conflict and unconfirmed writes.

On an isolated SQL Server 2022 instance, all 17 reconciliation, register, and journal write
tests passed. The register case checked two Bank postings in the same entry, one debit and one
credit, with distinct IDs, statuses, and running balances. The reconciliation tests covered all
six distinct ordered state pairs on a transfer, independent rereads, returned versions, and
stable financial values. A competing whole-entry edit and status edit could not both commit.
Rejecting the parent timestamp update left the status and both rowversions intact.

The full SQL suite had 46 passes and zero failures. Twelve transport cases skipped because
their dedicated connection fixtures were unavailable. The final solution build completed with
zero warnings and errors.

## Interactive Windows journey

Run on an unlocked Windows desktop with the project's SQL test connection configured:

```powershell
dotnet test --project tests/FatStacks.WindowsChecks/FatStacks.WindowsChecks.csproj --filter "FullyQualifiedName~ReconciliationJourneyTests"
```

The suite includes a repeated-account entry, the register C button, Space, Up/Down, R/C/U,
read-only detail markers, a stale update notice, selection after refresh, and process restart.
Six additional cases exercise each distinct transfer status pair through refresh and restart.
The Windows assembly cross-built on Linux. Launching it here stopped before test discovery
because Microsoft.WindowsDesktop.App is unavailable. Target-platform execution is pending.

The owner confirmed that the focused ReconciliationJourneyTests suite passed on Windows.
This completes the interactive Windows verification for T133.

## T137 current-build visual and in-place update verification

The owner reran the focused `ReconciliationJourneyTests` suite against the current Windows
Debug build. All 7 cases passed, with 0 failed and 0 skipped; the reported duration was 59.812
seconds. This is owner-reported execution evidence. It covers the repeated-posting journey,
keyboard and mouse status changes, matching lower-detail markers, stale-update behavior,
selection after refresh, and restart persistence.

The manual review below covers marker alignment and clipping, tooltips, independent line states,
and selection visibility while scrolling. The focused UI Automation journey checks the status names
and matching details. The current-build results, together with the scroll-specific regression run,
complete T137's visual and in-place update verification.

**Windows Version:** Windows 11 Pro 26H2
**Display Scale:** 100%
**Application Build:** `541e003`

Unit Test Results:

```
PS C:\Working\Personal\fat-stacks-net> dotnet test --project tests/FatStacks.WindowsChecks/FatStacks.WindowsChecks.csproj --filter "FullyQualifiedName~ReconciliationJourneyTests"
Running tests from tests\FatStacks.WindowsChecks\bin\Debug\net10.0-windows\FatStacks.WindowsChecks.dll (net10.0|x64)
tests\FatStacks.WindowsChecks\bin\Debug\net10.0-windows\FatStacks.WindowsChecks.dll (net10.0|x64) passed (1m 14s 161ms)

Test run summary: Passed!
  total: 7
  failed: 0
  succeeded: 7
  skipped: 0
  duration: 1m 14s 767ms
```

The scrolling regression was also run against the current build:

```powershell
dotnet test --project tests/FatStacks.WindowsChecks/FatStacks.WindowsChecks.csproj --filter "FullyQualifiedName~SelectingScrolledPostingKeepsItVisibleWhenDetailsOpen"
```

Result: 1 passed, 0 failed, 0 skipped; duration 11.647 seconds.

Manual test results:

- Created a journal entry with two Journal Entry Lines against the same checking account; one of them marked "R"
- Entry saved successfully. Register shows two transaction lines in the upper register with the expected line marked "R" (R amber box, centered R, no clipping), the other uncleared
- selected the uncleared line with mouse, pressed "C". Observed the line in both the upper and lower register marked the row as cleared (green checkbox, centered, no clipping) without a flicker
- pressed down arrow to select other line. pressed "U". Observed the line in both the upper and lower register marked the row as uncleared without a flicker
- pressed up arrow to the cleared row. pressed "R". Observed the line in botht he upper and lower register marked the row as reconciling without a flicker. Other row remained uncleared.
- pressed "R" again. Observed the line in both the uper and lower register marked the row as uncleared without a flicker. Other row remained uncleared.
- toggled the first row to "R". Moused over the box in both upper and lower registers, observed a tooltip that says "Reconciling" in both places.
- toggled the second row to "C". Moused over the green checkbox, observed a tooltip that says "Cleared" in both places.
- toggled the second row to uncleared. Box appears centered in the column without clipping. Mousing over the box in both the upper and lower panes produces a tooltip that says "Uncleared"
- inserted ten rows in the register with an earlier date than the test transaction. This produced scrolling in the register. Scrolled down to the test transaction and clicked it; test transaction remained visible and no visible scrolling occurred.
- pressed up and down arrows to select different transactions. observed the selected transaction remained in view as expected with no unexpected scrolling in top register. bottom register updated as expected.

The automated journey's UI Automation checks observe the three status names (Uncleared,
Reconciling, and Cleared) on the register controls and in the lower details.

## T134 Test Results

### Test Script

Use a **disposable test book** on Windows. T134 is about editing a _saved_ security quantity and checking that only that line’s reconciliation status resets.

1. Create a security with quantity precision 6, such as `ABC`, and make sure the book has an Investment account and an Equity account.
2. From **Book → Holdings**, create an opening holding: `1.234567` units in the Investment account, with a `100.00` carrying amount and the Equity account as the offset. Save it.
3. In the register, select the Investment account and mark the opening’s security line **Cleared**. Select the Equity account and mark the offset line **Reconciling**. Refresh and confirm both states.
4. Return to the Investment account, select the opening entry, and press **E** to edit it. In the Holdings editor, change only the quantity to `2.000000`. Keep the security, accounts, date, and `100.00` carrying amount unchanged. Save.
5. Verify the Investment line resets to **Uncleared** and the Equity offset line remains **Reconciling**. Check the selected entry’s lower details pane too. Note whether the UI explains which line was reset.
6. Refresh the register—or close and reopen the test book—and confirm both statuses persist. Verify the holding now shows `2.000000` units with a `100.00` carrying amount.

### Results

**Windows Version:** Windows 11 Pro 26H2
**Display Scale:** 100%
**Application Build:** `030ea5f90408e69e52d192cb6aada6c2e0987fe2`

Test script manually run, and all expected steps were observed as described. The unchanged offset status **DID NOT** reset, and the edited security line **DID** reset (as expected).
