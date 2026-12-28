# Existing UI Parity Baseline

**Feature**: [Phase 1 specification](spec.md)
**Review date**: 2026-11-14
**Evidence**: Static inspection of the supplied source, not a running Windows application.

Source paths below are relative to `.workspace/dotnet-beancount/src/`. `Core/` abbreviates
`BeancountViewer.Core/`; unqualified UI filenames are in `BeancountViewer/`. “Retain” preserves
behavior/design, “Adapt” changes it for the requested accounting model, and “Replace” removes
a file-specific interaction. No row is an assertion that the new application has been built.

| ID | Source capability and evidence | Phase-1 disposition | Acceptance evidence needed |
|---|---|---|---|
| P01 | WPF shell, Segoe UI, light palette, 1360×860 default, 960×600 minimum; `BeancountViewer/MainWindow.xaml:1` | Retain visual hierarchy and sizing baseline; rebrand Fat Stacks.NET | Screenshots at default/minimum dimensions and usable high-DPI layout |
| P02 | Header, primary actions, bottom status, split account rail and register; `MainWindow.xaml:40` | Adapt to the File, Entry, View, and Book menus, a compact book/profile header, a combined register command bar, and a fixed-height status strip with Book & Connection | Verify command routing, keyboard access, and copyable current Book ID |
| P03 | Banks, Credit Cards, Investments, Expenses, Other, All tabs; `MainWindow.xaml.cs:33` | Adapt the sidebar to Banks, Credit Cards, Investments, Loans Payable, and Other in that order. Give payable accounts a dedicated tab and keep the remaining types reachable under Other. Retain icons, selected styling, and keyboard reachability | Compare the five tabs, inspect type sections in Other, and verify that display-group overrides route accounts correctly |
| P04 | Hierarchical account tree, expanded groups, descendant balances; `MainWindow.xaml.cs:123` | Retain; default group from explicit account type, with stored group override | Parent/child fixture with hidden closed contributions |
| P05 | Current selected-account balance and default 90-day register; `MainWindow.xaml.cs:172`, `Core/Ledger.cs:98` | Retain; use book-local today and deterministic order | Older opening entry plus current entries with expected balances |
| P06 | Dense alternating rows, numeric alignment, negative coloring; `MainWindow.xaml:66`, `App.xaml:7` | Retain visual density; display explicit currency | Side-by-side visual review with signed reference balances |
| P07 | Date, Description, Category, C, Payment, Deposit, Balance columns; `MainWindow.xaml:72` | Display Payee / Description with payee first and optional italic description, including payee-only and description-only rows. Use Counter-Account and Debit / Credit in that order, with the selected posting's reconciliation status in C | Check on bank and credit-card accounts and verify complete badge rendering |
| P08 | Case-insensitive description/counter-account search; `Core/Ledger.cs:111` | Include payee along with description and individual counter-account paths | Search a later entry by each field and compare its balance before/after filtering |
| P09 | Entry selection shows all postings and clickable accounts; `MainWindow.xaml.cs:250` | Adapt to stable journal/line IDs, debit/credit, and line reconciliation | Follow both sides of a transfer and a closed account link |
| P10 | Reload/F5, selection restored after edits/deletion; `MainWindow.xaml.cs:85`, `201` | Retain intent; restore by stable identity rather than file offset or row index | Refresh after adding, renaming, and deleting records |
| P11 | New entry via button/menu/N; edit by double-click/E; delete by Delete; `MainWindow.xaml.cs:48`, `187` | Retain shortcuts with typing guards | Keyboard-only walkthrough including text-input focus |
| P12 | Date, status, payee, narration, dynamic postings; `NewTransactionWindow.xaml:6` | Retain layout style; move status to each line; separate debit/credit | Balanced split and independent reconciliation in editor |
| P13 | Account substring suggestions, Up/Down/Enter/Tab/Escape, mouse selection; `AccountComboBox.cs:94` | Retain tested interaction; validate refreshed account eligibility. Select all account text on focus so typing starts a replacement search | Type without caret jumps, accept suggestion, advance to amount |
| P14 | Add/remove lines; Tab adds a line when unbalanced; minimum two lines; `NewTransactionWindow.xaml.cs:72`, `120` | Retain intent for debit/credit editor. Show 1-based line numbers, continuous `#F0F8FC` alternate-row striping, `#DDEBFA` hover/focus row bands with white input backgrounds, and shared scrollbar-gutter alignment across header, rows, and footing. Tab from Description enters the first account input, then traverses Account, C, Debit, Credit before moving to the next row's Account; Shift+Tab reverses that exact sequence. Keep split changes keyboard accessible | Keyboard-only two-line and split entry; explicitly verify Description → first Account, forward Account → C → Debit → Credit order across rows, exact reverse Shift+Tab navigation, row-tracking cues, and vertical alignment with/without scrollbar |
| P15 | Save, Continue, Ctrl+Enter, Cancel; draft retained on save failure; `NewTransactionWindow.xaml.cs:143` | Retain; show column-aligned Debit/Credit totals in the footing with a bold `Totals:` prefix, `Balanced` or `<Credits|Debits> short by <difference>`, red over-side total, and no repeated currency or column labels in the footing cells. Mark invalid inputs with a 2px red border, tooltip/accessibility state, and a red pill on the line number; show a reset pill beside Add posting and amber line-number badges with explanatory tooltips; clear validation errors live as fields are fixed. After successful Continue, focus Date with the saved date retained; a fresh creation dialog starts at book-local today | Failed save, live error clearing, accessible inline error/warning cues, column-aligned totals footing, and successful save-and-continue cases |
| P16 | Remember date between entries and launches; `ViewerSettings.cs:6` | Adapt: retain during batch-entry session; new session defaults to book-local today | Entry continuation, new session, and device-zone change |
| P17 | Delete confirmation previews entry, Cancel initially focused; `DeleteTransactionWindow.xaml.cs:8` | Retain; disclose reconciled lines and delete whole entry atomically | Cancel and confirm with balances checked afterward |
| P18 | File picker/Ctrl+O, file title, last file, startup file argument, drag/drop; `MainWindow.xaml.cs:42`, `80`, `297` | Replace picker/Ctrl+O with connection dialog and saved profiles; automatically reopen last successful profile; omit file argument/drop | Restart into last successful book; verify failed/missing-profile fallback and cancellation; no accidental file-edit/import capability |
| P19 | Reader warning banner, details, dismiss; `MainWindow.xaml.cs:290` | Adapt to a persistent amber indicator and non-modal popover with current session warnings. Put operational feedback in the status strip | Verify warning persistence across dismissal and unrelated tests, plus dismissal and keyboard focus |
| P20 | Multiple commodities and foreign-currency icons; `Core/Ledger.cs:15` | Adapt to one currency per book; show security quantities separately | USD and EUR in separate books; reject within-book mismatch |
| P21 | Source file/line label and unsupported-syntax edit restrictions; `MainWindow.xaml.cs:257`, `Core/TransactionEditor.cs:12` | Replace with stable entry identity; remove text-format restrictions | Reopen same entry; no file-path dependencies |
| P22 | Accessibility names, tab focus styling, virtualized grids; `MainWindow.xaml:9`, `31`, `66` | Retain and complete gaps during port. Ctrl+W closes the active window through its normal close path, including from text fields; preserve write guards and owner windows | UI automation plus manual keyboard/focus review, including Ctrl+W in dialogs and the main window |

The supplied source has no account or security management screen. Minimal setup screens are
phase-1 additions, not claims of existing parity. A full statement reconciliation screen is
also absent and remains deferred.

Visual acceptance must use the source app as the reference on Windows with synthetic data.
Source inspection establishes intended layout and handlers but does not prove their runtime
behavior. Record any baseline defect separately so parity does not require reproducing it.
