# Phase 1 desktop mock-up

Open `index.html` in a browser. The HTML screens also work through a static HTTP server.
Run the following from the repository root, then open `http://localhost:8765/index.html`.

```bash
python3 -m http.server 8765 --directory specs/001-sql-desktop-foundation/mockups
```

Open **Mock controls — not part of design** to switch review states or simulate an outcome.
The main window is `main.html`, and the journal editor is `journal.html`.
Edit the shared review-state list and fixtures in `assets/mock.js`. The two screen scripts
live beside it, and the HTML pages open directly with no build step.
The fixed review date is November 23, 2026 in a USD book using UTC. All fixtures are synthetic.
Reload keeps status changes made on the register page. Navigating to another page restores the
fixtures. Journal saves demonstrate the resulting feedback with synthetic data.

## Desktop references

The [UI contract](../contracts/desktop-ui.md), [feature specification](../spec.md), and current
WPF views define the review. The mock-up includes the File and Book menus, the account rail,
90-day register, line reconciliation, entry details, and journal posting grid. The register
contains a synthetic opening holding to show Security and Quantity at the declared scale,
with the carrying amount shown in USD. The Holdings editor, delete confirmation, setup and
connection dialogs, and database operations are outside these two screens.

The C control cycles through Uncleared, Reconciling, and Cleared. In the register, focus a row
to use Up and Down Arrow or R, C, and U. Space cycles a focused C button. The lower details
pane displays read-only status markers. In the journal, Tab follows Account, C, Debit, and
Credit. A financial edit to a saved Cleared or Reconciling line forces Uncleared and shows a
warning. Restoring the original values restores the saved status. Status changes to new or
previously Uncleared lines survive financial edits.

In the main window, the **SQL certificate trust warning** appears below the entry details.
The **Reconciling posting reset after editing** state shows the save confirmation above the
register. Compare it with **Same-account split lines** to see the affected posting move from
Reconciling to Uncleared while the other Checking posting stays Cleared.

The editor uses ISO date text and the browser's account suggestions. Compare native WPF
calendars, shortcuts, focus, screen reader output, and high-DPI rendering in Windows acceptance.
Material Symbols approximate the desktop's Fluent icons. Their stylesheet and font load from
`fonts.googleapis.com` and `fonts.gstatic.com`.

The December 19, 2026 Chromium review exercised all 22 linked states and checked register
selection, reconciliation, date shortcuts, live validation, reset warnings, and posting removal.

This folder is a disposable review artifact. The tracked copy can be reset through Git.
