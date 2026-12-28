# Phase 1 desktop parity evidence

## US3 journal results

This report covers US3 and the shared controls used by its journal workflows.
The owner closed the manual test pass with the existing coverage.
Each row lists its evidence and any limits. See the [manual closeout](manual-us3.md#us3-manual-test-closeout)
and [focused Windows rerun](us3.md#focused-windows-rerun).

| Row | Required Windows check                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                           | Evidence/status                                                                                                                                                                                                                               |
| --- | ---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- | --------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| P07 | Show payee and optional italic description, correct Payment/Deposit and balances, full tooltip/accessibility text; select rows without a rendering exception.                                                                                                                                                                                                                                                                                                                                                                                                                                                    | J02 passed. The register and selected-entry summary showed payee and italic description. Portable summary and SQL mapping tests also passed.                                                                                                  |
| P10 | Edit/delete then Reload/F5; retain valid account and entry IDs and refresh balances.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                             | J07 passed. The focused Windows journey passed edit, delete, selection, and restart checks.                                                                                                                                                   |
| P11 | N/E/Delete and double-click operate on entries; typing in text fields remains editing; Ctrl+W closes only the active window through normal write guards.                                                                                                                                                                                                                                                                                                                                                                                                                                                         | J02 and J07 passed. J08 has an overall pass. The focused journey opened the editor and verified the delete flow.                                                                                                                              |
| P12 | Compare Date, bank posting date, Payee, Description, Account/C/Debit/Credit column order, right-aligned amounts, currency, and read-only blank/R/checkmark line states with the supplied editor baseline.                                                                                                                                                                                                                                                                                                                                                                                                        | Revised J01 passed. The manual record includes a screenshot of the editor at its smallest size.                                                                                                                                               |
| P13 | Tab/mouse focus selects account text; replacement typing searches; Up/Down/Enter/Tab/Escape and mouse acceptance work; date changes refresh eligible choices while preserving historical text.                                                                                                                                                                                                                                                                                                                                                                                                                   | J02 and J04 passed. J08 has an overall pass for long paths and popup navigation.                                                                                                                                                              |
| P14 | Add/remove postings, retain at least two, Tab from last Credit adds a row only when unbalanced; Ctrl+Shift+Delete removes the focused row and focuses an adjacent account. Starting at Description, verify forward focus through Account → C → Debit → Credit before the next row's Account, then verify Shift+Tab in the exact reverse order. Run `JournalEditorViewModelTests.DescriptionTabsThroughPostingFieldsAndErrorAreaDoesNotShowAnEmptyScrollbar` with the existing Windows focus coverage.                                                                                                            | J02 passed. J08 has an overall pass. The Windows journey also passed the split workflow. The focused Windows editor suite verified the forward and reverse Account/C/Debit/Credit sequence; its corrected account-focus case passed on rerun. |
| P15 | Save/Ctrl+Enter/Continue/Cancel, mutually exclusive Debit/Credit input, live totals/difference, disabled Save/Continue while unequal, retained failures/conflicts, one pending write, Continue Date focus; show a yellow warning before a cleared line changes and identify reset lines in the register confirmation after Save or in the editor after Continue.                                                                                                                                                                                                                                                 | J02, J05, and revised J06 passed. The Windows journey passed the stale-save and Continue checks. Individual J08 totals and validation results remain unrecorded. The owner closed the remaining manual checks.                                |
| P16 | Fresh creation uses current book-local today; edits retain stored dates; Continue retains the saved date. Both date fields support minus/plus/T, including midnight and date limits.                                                                                                                                                                                                                                                                                                                                                                                                                             | J02 passed. The focused Windows date test passed typing, rejected input, and correction for both date fields.                                                                                                                                 |
| P17 | Delete preview uses the source dialog's gray summary card and simple posting rows. Show the date, then payee and italic description on one wrapping line; omit the separator when either is empty. Account/C/Debit/Credit headings directly introduce the rows. C is blank for Uncleared, R for Reconciling, and a checkmark for Cleared; expose full names through tooltips and accessibility. Do not show a currency column or separate “Journal entry lines” heading. Use a red Delete button labeled Delete. Cancel starts focused; cancellation changes nothing and confirmation removes all entry effects. | J07 passed with delete preview evidence. The focused Windows journey passed cancellation and confirmed deletion.                                                                                                                              |
| P22 | Check screen-reader names, visible focus, popup focus, long paths/splits, scrolling and two-decimal amount blur formatting at 100%, 150%, and 200% scaling.                                                                                                                                                                                                                                                                                                                                                                                                                                                      | J08 records an overall pass and results at 100% and 200%. The owner closed the separate 150% and Payee/Description screen-reader checks without individual results.                                                                           |

## Run the automated cases

Close the running application before building its normal output. Supply the separate synthetic
maintenance/runtime SQL credentials described in [testing.md](../../../docs/testing.md).
From the repository root in PowerShell:

```powershell
dotnet build FatStacks.slnx
dotnet test --project tests/FatStacks.WindowsChecks/FatStacks.WindowsChecks.csproj --filter 'FullyQualifiedName~Journal|FullyQualifiedName~RegisterSummaryRendersReadOnly|FullyQualifiedName~CloseShortcut|FullyQualifiedName~AccountTypeCanBeSelectedByTypingItsNamePrefix|FullyQualifiedName~DeleteFailureTrace'
```

Record Windows/SDK/SQL versions, test totals and individual failures in this file or the US3
report. Correct observed failures and rerun relevant cases. Missing credentials or runner
prerequisites remain unverified and must not count as passing.

## Manual checks and visual evidence

The [US3 manual test checklist](manual-us3.md) records setup, actions, and expected results for J01–J08. Use the overview below when these cases are run again.

1. Capture the source editor/delete baseline and the current dialogs at the same scale. Explain
   the added bank date and separate Debit/Credit fields; record approved visual departures.
2. Create a 1,000 Bank/Equity opening, Continue into a 25 expense, then create a split. Use the
   keyboard for account selection and posting changes. Verify Date receives focus after Continue.
3. Type `exp` in the Accounts Type selector while creating an account. Verify Expense is selected
   and existing account types remain fixed.
4. Try new references to closed accounts and accounts that open after the entry date. Edit a
   historical closed reference before and on its closure date. Check the displayed field/line
   reasons and that an invalid save preserves the draft and changes no stored data.
5. Enter `25`, `25.5`, trailing zeros, invalid text, and `1.000000000000000000000000000001` in
   an amount field. Tab away and save directly. Exact inputs format to two places; invalid
   precision is retained and must never dispatch a write.
6. In a synthetic fixture with reconciled lines, make a financial edit and confirm its notice
   names the reset posting(s), for example `Line 1 (Assets:Checking)`. Verify unchanged lines
   retain state. Status-editing controls belong to US4.
7. Edit expense 25 to 30; cancel and then confirm deletion. Verify exact balances, full delete
   preview, safe Cancel focus, stable remaining selection, and the same results after restart.
8. Repeat entry and popup navigation with long account paths and at least 30 postings at 100%,
   150%, and 200% display scaling. Inspect accessible names with a screen reader and retain
   screenshots and notes. Check ordinary typing is unaffected by window/journal shortcuts.

## Phase 15 verification status

The posting rows, totals footing, inline errors, and amber reset markers are implemented.
The owner completed the manual review with the evidence summarized above.
The [US3 report](us3.md#manual-acceptance-closeout) records the closeout and the limits of the results.

## Phase 23 story evidence

The earlier P07 and P10–P17 journal results and the owner's P22 closeout still apply. The rows below link the remaining controls to their observed behavior.

| Row | Evidence and limits                                                                                                                                                                                                                                                                |
| --- | ---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------- |
| P01 | M01 recorded the reference layout screenshot. M03 checked minimum dimensions and the splitter. M04 recorded a scaling observation without additional screenshots. [Manual US2](manual-us2.md)                                                                                      |
| P02 | M01 checked the shell. The two-profile Windows journey verified the active book before and after a switch and restart. [US1](us1.md)                                                                                                                                               |
| P03 | M06 checked tab order, icons, group overrides and empty tabs. The investment-only regression now verifies that a populated book gives navigation guidance on Banks and its investment account is reachable. [US2](us2.md)                                                          |
| P04 | The full-history SQL register case checked a closed child's contribution to its parent. The Windows register journey followed the historical closed-account link. [US2](us2.md)                                                                                                    |
| P05 | SQL register tests checked the 90-day cutoff, inclusion of earlier balances, the exclusion of future entries and deterministic same-day ordering. [US2](us2.md)                                                                                                                    |
| P06 | M01 covers the shell appearance. J02 and the manual US4 run cover populated posting selection and badges. The owner completed M25, including amounts, currency, selection, color, individual markers and hover text. Scale and paired screenshots were not recorded. [US4](us4.md) |
| P08 | The SQL reference case checked description and counter-account case matching, literal metacharacters and unchanged balances. The Windows register journey searched and cleared the filter. [US2](us2.md)                                                                           |
| P09 | The SQL reference case checked all split lines. The Windows register journey followed the closed posting and preserved the entry ID. The reconciliation journey checked individual posting markers after reload. [US2](us2.md) · [US4](us4.md)                                     |
| P18 | Windows connection journeys verified selection, failure, profile rename, reassociation and restart. M09 checked Ctrl+O. [US1](us1.md) · [Manual US2](manual-us2.md)                                                                                                                |
| P19 | WindowBehaviorTests covers warning dismissal. The failed-switch journey checks recovery and emptying the previous book. Phase 23 records endpoint-specific warning results and redaction checks. [US1](us1.md)                                                                     |
| P20 | The Windows holding journey checked opening, transfer, and locked currency. The SQL tests checked independent currency and quantity scales in USD, EUR and JPY books. [US5](us5.md)                                                                                                |
| P21 | RegisterDesktopTests checked stable selected entry identity through navigation and refresh. The journal journey edited and reopened the persisted entry. [US2](us2.md) · [US3](us3.md)                                                                                             |

### Phase 8 reconciliation of M21–M26

The [manual record](manual-us2.md) now marks all six checks complete. Its earlier sample
blocked report predates the updated cases. M21 and M22 cover historical balances and the
closed child. M23 covers search. M24 covers all split lines, navigation and the long-split
viewport. M25 checks rendering and separate markers. M26 checks stable reload. Per-posting
balances of 1,085 then 1,075 replace the obsolete net-zero/Mixed display. The two movements
must keep their own statuses for reconciliation.

The [owner's summary](manual-tests-essential.md) records the essential manual checks and an
explicit decision to defer the exhaustive P01–P22 comparison, repeated captures at every
scale, and the broad remaining screen-reader and long-path observations. These deferrals are
accepted as unperformed checks, not passes. T064/SC-002 remain partial. M02/M32 and M21–M26
are covered by their checked manual cases and retests; they do not need another run.

The owner passed the packaged first-book workflow and P09 visual checks (C01–C04).
The focused Windows run passed T152 and T157. P09 clipping and selected-link contrast
are resolved at 100% and 150%. Minimum-width header truncation remains a known
baseline limitation. Broad 150%/200% comparisons, full Narrator coverage, and
30-posting parity remain deferred. Automated SQL and control-value assertions do not establish
physical rendering or spoken output.

## 19 December UAT spot checks (partial)

P01–P03 and P05–P09 spot observations, screenshot paths and limitations are recorded in [acceptance](acceptance.md). These are not a complete matrix or new parity passes.

P10/P11 partial: F5 reloaded 0-Groceries with the Randalls detail restored. In the search field, N and E entered text and Delete removed the selected query without opening command dialogs. Outside text focus, N opened a new entry, E opened the selected entry, and Delete opened its confirmation; all were canceled. This was not a complete keyboard-only, changed-record refresh or restart walkthrough.

P12–P14 partial: in a canceled new-entry draft, the first status cycled from blank to R to checked while the second stayed blank. Debit 25 and credit 25 showed balanced; changing credit to 30 showed debits short by 5. Tab then added a third line; X removed it but left two lines at the minimum. Typing "american" showed account suggestions; Down+Enter chose American Express. Shift+Tab back selected its text, "salary" replaced it, and Tab accepted Income:Salary. This did not cover every navigation, eligibility, visual or accessibility case.

150% and 200% spot checks (partial): On the UAT book, the two-line new-entry dialog fit on display 1 with its fields and buttons visible. At both scales, typing `american` in the second account field displayed suggestions; Down and Enter selected `American Express`. At 200%, the register and details showed horizontal scrollbars and the visible category path was clipped. Both dialogs were canceled without saving. Captures: `.workspace/ph01-us02/screenshots/p10-journal-150-2026-12-19.png` and `.workspace/ph01-us02/screenshots/p10-journal-200-2026-12-19.png` (the latter includes the parent window and overlay). Display 1 was restored to 100% (Recommended). These checks do not cover long paths, 30-posting navigation, screen-reader behavior, or a baseline comparison.

P15–P17 partial (100%, synthetic UAT): Saving an incomplete new entry showed red amount/account borders, red line-number pills and field messages. Selecting an account and entering 1.25 debit/credit cleared the field messages and pills and showed Balanced; the generic "Correct the fields below" remained until retry. Continue saved a 12/18/2026 entry named "Manual verification P15" and returned focus to the retained date with blank posting rows and "Entry saved". A fresh dialog after canceling that next draft defaulted to 12/19/2026. The saved entry appeared in 0-Groceries; its first line was then set to R and saved. Delete preview showed both postings and the R status, with Cancel initially focused. Enter canceled and retained the entry. Confirming delete removed the test entry from 0-Groceries (five transactions, balance USD -956.10); American Express showed only its opening-balance transaction afterward. These observations do not establish database atomicity, failed-save draft retention, screen-reader behavior, device-zone changes, or full parity.

P07/P08 partial (synthetic UAT): the payee-only Randalls row was visible in 0-Groceries; searching `randall` returned no rows. The tooltip and P08 baseline specify description/counter-account search, so this is not classified as a failure. Capture: `.workspace/ph01-us02/screenshots/p07-uat-payee-search-2026-12-19.png`. A temporary description-only entry, `QA description probe` (1.25 debit to 0-Groceries, 1.25 credit to American Express), displayed as a 1.25 Deposit; uppercase `PROBE` returned that row and its -954.85 running balance remained unchanged by the filter. After deleting the agent-created entry, clearing the filter restored five rows and USD -956.10. This is a spot check, not full P07/P08 visual parity or historical-window coverage.

P18/P19/P22 spot checks (synthetic UAT, current desktop build): Ctrl+W from a new-entry Payee field closed the unsaved draft and left the owner window; Ctrl+W from the main search field closed the main window. Relaunch displayed "Opening the last successful profile" and automatically reopened UAT — uat with 87 accounts, selecting 0-360 Checking. Ctrl+W in a Connections friendly-name field closed that dialog and left the owner; reopening retained the unsaved field draft, not a saved profile. Testing an unsaved localhost port 1 / fake database connection returned "Database access failed. Check the server, database, permissions, and connection settings." The UAT window remained open, and New profile cleared the test fields without saving. Failed-profile startup fallback, cancellation, in-flight write guards and accessibility names remain unverified.

P14 partial (synthetic UAT): Added blank postings to an unsaved 30-row entry at 100% and scrolled to rows 26-30. Tab from row 29 Credit moved to row 30 Account; Shift+Tab returned to Credit. After changing display 1 to 200% with the editor open, the last rows, totals, Add posting and footer buttons remained visible. On row 30, `american` showed four suggestions; Down+Enter chose `1-Schwab Checking:CC-American Express` and moved focus to C, then Tab moved through Debit and Credit to Add posting with the line incomplete. Capture: `.workspace/ph01-us02/screenshots/p14-journal-30-200-2026-12-19.png` (includes the overlay). Canceled the draft and restored display 1 to 100% (Recommended). This is not a populated 30-posting save, exhaustive keyboard traversal, screen-reader check, or baseline comparison.

P21 partial (synthetic UAT): Selected Randalls, Journal entry 26, in 0-Groceries. Edit, Cancel, and Edit again showed the same 11/26/2026 date, payee, USD 250 credit to 0-Groceries and 250 debit to CC-American Express. F5 retained that selection and detail; reopening again showed the same fields. Canceled without changes. This spot check does not prove all unsupported-source cases or absence of file-path dependencies.

P04 spot check (synthetic UAT, current desktop build): The Banks tree showed 1-Schwab Checking at USD 1,510.00. Its visible children showed -956.10, -78.70, -166.60, 1,201.40 and a Hold subtree of 1,510.00, which sum to 1,510.00; Hold's child Paycheck - ePayPolicy also showed 1,510.00. Selecting the parent showed its own current balance as USD 0.00 and no recent transactions. Collapsing and re-expanding it hid and restored the descendants while retaining the parent selection. This is a partial hierarchy/roll-up observation, not a verification of hidden closed-account contributions or a visual baseline comparison.

P04/P09 closed-account spot check (synthetic UAT): Temporarily set 0-Groceries' close date to 12/19/2026. The rail labeled it closed but still displayed it and -956.10; its parent retained 1,510.00. From CC-American Express, Randalls' detail link navigated to the closed account, showing five rows, -956.10 and the retained Randalls detail. Clearing the date and saving removed the closed label. A second temporary close date of 12/18/2026 likewise remained visible in the rail after selecting the parent and F5. Cleared and saved the date again; the open account returned with five rows and -956.10. These spot checks do not establish a hidden-closed-child case or resolve the separate automated UIA failure.

Reference follow-up: the local Beancount Viewer source copy built and opened its empty shell, then began reading a remembered `main.beancount` of unverified provenance. It was closed without edits or screenshots. No source-ledger comparison was established; a clearly synthetic reference fixture or supplied baseline remains needed.

M02 defaults (2026-12-19, synthetic UAT, current desktop build): After restart the main window selected Banks and opened 0-360 Checking. A fresh Accounts dialog selected Tree; switching to Alphabetical showed the flat list. Closing and reopening Accounts selected Tree again and loaded the hierarchy. The build initially retried locked DLLs while the prior UAT window was open; closing that window allowed startup to continue.

P14 keyboard spot check (2026-12-19, synthetic UAT, current desktop build, 100%): In a new, unsaved two-line Journal draft, Tab moved from Description to row 1 Account, C, Debit, Credit, then row 2 Account, C, Debit and Credit. Shift+Tab reversed row 2 Credit to Account and, from row 2 Account, row 1 Credit, Debit, C, Account and Description. The active-row highlight followed focus. Canceled the draft without saving. This does not establish full split-entry accessibility or visual comparison.

P01 reference spot comparison (2026-12-19, 100%): Launched the separate Beancount Viewer project with its documented samples/example.beancount fixture. At the initial approximately 1360x860 window, its light shell had a header and actions, icon rail, account tree, register and bottom status; the earlier UAT default capture had the corresponding shell areas with profile/book identity and database actions. The fixtures and selected data differ, so this is a structural spot comparison only. After constraining both source edges with the Windows Size menu, the source Description and Category headers and row text were truncated; the separately captured UAT minimum also truncated Payee / Description and Category. Source captures: .workspace/ph01-us02/screenshots/p01-source-example-default-2026-12-19.png and .workspace/ph01-us02/screenshots/p01-source-example-minimum-2026-12-19.png; UAT captures: p01-uat-default-2026-12-19.png and p01-uat-minimum-2026-12-19.png in the same folder. This does not establish full P01 or source-side high-DPI parity.

P09 detail-link recheck (2026-12-19, synthetic UAT, current desktop build after the link-control change, 100%): In 0-Groceries, selected the 11/26 Randalls entry (journal entry 26, USD 250). Tab traversed the register cells into the detail grid and then the CC-American Express account button; its dotted focus cue appeared. Enter opened CC-American Express (12 transactions, USD 1,201.40) and retained the Randalls detail. Clicking the 0-Groceries detail link returned to its five rows and USD -956.10 with the same detail. The account-link text appeared vertically clipped within both detail rows, and dark text on the blue selected row was difficult to read. Capture: `.workspace/ph01-us02/screenshots/p09-detail-links-uat-2026-12-19.png` (after returning; includes the task overlay). This is a spot check, not a screen-reader, full keyboard, closed-account, or source-side parity pass.

P10 source structural spot comparison (2026-12-19, 100%): in Beancount Viewer with synthetic samples/example.beancount, New transaction opened with date, transaction-level Status, Payee, Narration, two Account/Amount rows, Add posting, an append-to path, and Cancel/Continue/Save. The current synthetic UAT Journal draft instead showed bank post date, line-level C, separate Debit/Credit, row numbers and balance totals, while retaining the two-row and footer workflow. Both drafts were canceled without saving. Source capture: `.workspace/ph01-us02/screenshots/p10-source-example-new-2026-12-19.png`; UAT scale captures are recorded above. This is a structural observation of the supplied source and adapted target, not a full P10/P11 visual, keyboard or accessibility pass.

P09 source spot comparison (2026-12-19, 100%): In the separate Beancount Viewer with its documented synthetic `samples/example.beancount`, selecting the 11/10 Restaurant entry in Checking showed `Assets:Bank:Checking` and `Expenses:Dining` as underlined, legible links with -64.00 and 64.00 USD. Clicking Dining opened its register and retained the entry detail; clicking Checking returned to Checking and retained it. Capture: `.workspace/ph01-us02/screenshots/p09-source-example-detail-2026-12-19.png`. The UAT fixture and detail columns differ, so this is a structural/navigation spot comparison, not a full P09 pass. The current-build link text clipping noted above remains unresolved.

P03 source/target spot comparison (2026-12-19, 100%): in the synthetic example Viewer, Right Arrow from Banks moved through Credit Cards, Investments, Expenses, Other and All, with selected styling and corresponding content. In UAT, the adapted Loans Payable tab showed Chase Mortgage and Honda Financing; Other included Loans Receivable, Other Assets, Equity, Income and Expenses. The UAT five-tab keyboard spot check is recorded in acceptance.md. The fixtures differ; this does not establish every override route or full accessibility parity.

P06 signed-balance visual spot comparison (2026-12-19, 100%): In the synthetic Beancount Viewer example, Liabilities:CreditCard showed a 24.50 Payment and -24.50 current and running balance in red; its rail displayed USD. In synthetic UAT, 0-Groceries showed five alternating rows with right-aligned Payments and red negative running balances, and a red USD -956.10 current balance. UAT Expenses:Groceries separately showed six alternating rows with right-aligned Deposits and positive USD 1,299.93. The source negative fixture has only one row and differs from UAT, so this is a limited styling comparison, not a full P06 or same-fixture parity pass. Captures: `.workspace/ph01-us02/screenshots/p06-source-negative-2026-12-19.png` and `.workspace/ph01-us02/screenshots/p06-uat-negative-2026-12-19.png`.

P01/P09 150% shell spot comparison (2026-12-19): With Windows scaling temporarily at 150%, the synthetic Beancount Viewer example and UAT shells fit on the display with their headers, actions, register and footer visible. The source CreditCard detail links were legible; UAT 0-Groceries category paths were truncated and the Randalls detail-link text remained vertically clipped. The fixtures differ, so this is not a complete parity or accessibility pass. Captures: `.workspace/ph01-us02/screenshots/p01-source-shell-150-2026-12-19.png` and `.workspace/ph01-us02/screenshots/p01-uat-shell-150-2026-12-19.png`. The UAT capture includes the task overlay and a Snipping Tool notification over its lower-right edge. Windows scaling was restored to 100% (Recommended).

P09 post-clipping-fix UAT spot recheck (2026-12-19): In synthetic UAT, Randalls entry 26 in 0-Groceries showed both unselected detail account links vertically legible at 100% and 150%. At 100%, Tab/Enter on CC-American Express opened its 12-row register (USD 1,201.40) with detail retained; clicking 0-Groceries returned to five rows (USD -956.10). At 150%, clicking the CC link also opened its register with detail retained. Dark text on the blue selected detail row still looked low contrast. Windows scaling was restored to 100% Recommended. These observations are limited, not full P09, screen-reader, contrast or parity acceptance. The new focused 1.0/1.5 WPF regression failed before its geometry assertions and is being repaired; see acceptance.md for automated results.

## Phase 24 comparison index

The December observations above and [shell captures](acceptance.md) supplement the earlier
journeys. The owner’s US3 closeout stands. Open comparisons concern the indicated cases only.

| Row | Evidence and remaining comparison |
|---|---|
| P01 | Default, minimum and 150% shell pairs. Both minimum layouts truncate headers. Record this baseline defect separately from vertical clipping. Check long paths at scale. |
| P02 | UAT restart showed profile and book. Database identity replaces source file identity, so verify both labels after switching. |
| P03 | Source rail and UAT Loans Payable/Other checks reflect the five database groups. Check remaining overrides. |
| P04 | Parent sums and closed link observed. Hidden child contribution has SQL coverage only here. |
| P05 | SQL cutoff and balances covered. Compare the visible date boundary. |
| P06 | Negative pair and positive UAT deposits observed. Compare matched amounts and alignment at scale. |
| P07 | Randalls and description probe observed. Compare combined Payee and italic Description on long rows. |
| P08 | Description matched, payee alone did not, consistent with search scope. Compare long counter paths. |
| P09 | Source links and UAT recheck above. Buttons support keyboard activation and automation. See C03 results below. |
| P10 | F5 retained Randalls. Compare after another writer changes it. |
| P11 | N/E/Delete respected search focus. Check keyboard-only edits through restart. |
| P12 | Source New and UAT 150/200 captures. Separate debit/credit and per-line C reflect accounting rules. Compare each status and bank date. |
| P13 | Replacement and suggestion selection observed. Check long names, popup focus and eligibility. |
| P14 | Two-row traversal and partial 30-row traversal at 100/200%. Verify full populated split traversal both ways. |
| P15 | Validation, balance and Continue observed. Compare focus after failed save. |
| P16 | Fresh and retained dates observed. Check device-zone change. |
| P17 | R preview and default Cancel observed. Compare long split preview. |
| P18 | Startup and failed connection observed. Check failed startup recovery. |
| P19 | Ctrl+W observed in text fields. Verify delayed reads and pending writes separately. |
| P20 | Prior holdings journey only. Compare currency lock and quantity display. |
| P21 | Randalls retained identity across F5. Database IDs replace paths, so check identity after switching back. |
| P22 | Focus and scale spot checks only. Use Narrator on long paths, Payee, Description, links and posting statuses at 100/150/200%. |

For P09 the updated detail grid shares register selection brushes. Calculated contrast for
#23384E on active #DDEBFA is 9.92:1 and on inactive #E8EEF5 is 10.29:1.
The owner passed [C03](manual-tests-essential.md#phase-24-candidate) at 100% and 150%.
Both names and underlines fit. Active and inactive selection remained readable.
Keyboard focus was visible, and Enter and click preserved entry identity in both directions.
The [focused Windows run](acceptance.md#phase-24-execution) verified geometry at both scales, UI Automation name and ID, and closed-account navigation. The broader
comparisons above remain subject to the recorded owner deferrals.

## Option 01 desktop redesign verification

The earlier parity observations were made before Option 01. The redesigned window and dialog
need an interactive Windows run to verify rendering, resizing, and focus.

1. Open a synthetic book at 100% and 150% display scaling. Check the compact header, four menus,
   command bar, and split layout at the default and minimum window sizes. Use N, E, Delete,
   F5, and Ctrl+F, then exercise the corresponding menu commands. Verify search focus and that
   typing N, E, or Delete in search does not act on an entry.
2. Enter a bank payment and a credit-card purchase or repayment. Compare Debit and Credit to the
   journal postings. Search by payee only and verify the result count and unchanged running
   balance. Select an entry and check its ID, account links, and both C columns for clipping.
3. Open a profile that yields a SQL warning. Check the amber button, warning text, current metadata,
   and copied Book ID. Close the card using Close, the trigger, an outside click, and Escape.
   Try a connection test for another profile and close the connection dialog. Reopen the card
   and verify it still describes the active profile.
4. Edit a cleared posting. Check the inline reset pill and the line-number and C tooltips, then
   restore the original amount and check that the pill clears. Edit again and verify the reset
   result after both Save and Continue. Compare the register grid height before and after the
   status message appears. In a separate changed draft, verify Ctrl+O and Ctrl+Shift+D offer
   the existing save/discard/cancel choices.
