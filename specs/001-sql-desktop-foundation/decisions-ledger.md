# Decisions Ledger: Fat Stacks.NET — SQL Desktop Foundation

## 2026-12-19 20:44:46 -06:00: Approve Phase 1 for release

**Files Updated:** validation/acceptance.md, tasks.md, decisions-ledger.md

The owner approved Fat Stacks.NET 1.0.0 for Windows x64 with the
[documented limitations and deferrals](validation/acceptance.md). The packaged
walkthrough and focused Windows runs complete the agreed release checks.
T155 and T158 close the earlier acceptance and packaging tasks. Deferred parity
checks and skipped transport cases retain their recorded status.

---

## 2026-12-19 20:43:11 -06:00: Complete focused Windows verification

**Files Updated:** tasks.md, validation/acceptance.md

The owner reported 39 passing register, account and reconciliation cases and three
passing journal tests. Recommend the candidate for owner review. Keep T153 partial
under the existing visual and accessibility deferrals. The two focused runs do not
replace the historical full-suite result.

---

## 2026-12-19 20:36:54 -06:00: Accept the packaged manual walkthrough

**Files Updated:** tasks.md, validation/manual-tests-essential.md, validation/acceptance.md, validation/ui-parity.md

The owner confirmed C01–C04 passed, closing T154 and T158 and the visual and navigation
checks for T157. Keep release acceptance open for Windows automation and final evidence
review. The existing manual deferrals stand.

---

## 2026-11-24 12:00:00 -06:00: Backport journal editor footing, row-tracking, and inline validation design from mock-up

**Files Updated:** [spec.md](spec.md), [contracts/desktop-ui.md](contracts/desktop-ui.md),
[ui-parity.md](ui-parity.md), [mockups/README.md](mockups/README.md),
[mockups/index.html](mockups/index.html), [mockups/assets/mock.css](mockups/assets/mock.css),
and [mockups/assets/mock.js](mockups/assets/mock.js).

Adopt the reviewed HTML mock-up refinements for the journal entry editor so convergence can
schedule their WPF implementation:

- Align a totals footing directly under the posting grid with shared scrollbar-gutter space
  so the header, scrollable posting rows, and footing stay vertically aligned with or without
  a vertical scrollbar.
- Display a semi-bold `Totals:` prefix in the footing followed by `Balanced` or
  `<Credits|Debits> short by <difference>` in red, put only the right-aligned numeric totals
  under the Debit and Credit columns (omitting repeated `Debit`/`Credit` labels and currency
  codes while keeping currency in the header), and color only the over-side total red while
  unbalanced.
- Number posting rows `1..N`, apply continuous `#F0F8FC` striping to even rows and `#DDEBFA`
  highlighting to hovered or focused rows, and keep posting text inputs white (`#FFFFFF`).
- Highlight line numbers in bold amber (`#A16207`) when editing a Cleared or Reconciling line
  would reset it to Uncleared.
- Mark invalid posting inputs with a 2px red (`#B42318`) border, invalid accessibility state,
  and field error tooltip, and style the row's line number as a solid red pill badge with
  white text so error identification does not depend on color alone. Clear field and balance
  validation errors immediately as the user corrects the input.

---

## 2026-11-23 01:15:10 +00:00: Clarify journal amount entry and balance feedback

**Files Updated:** [spec.md](spec.md), [US3 manual checklist](validation/manual-us3.md),
[US3 parity evidence](validation/ui-parity.md), [US3 validation](validation/us3.md), the
journal editor view and view model, and its regression checks.

Clear the opposite amount when Debit or Credit receives nonempty text. Right-align amount
inputs and move the read-only status marker between Account and Debit. Show debit and credit
totals and their difference as the draft changes. Disable Save and Continue while the totals
are unequal, including the keyboard save path. Preserve field validation for invalid amounts.

---

## 2026-11-22 22:38:28 +00:00: Put delete-preview payee and narration on one line

**Files Updated:** [spec.md](spec.md), [US3 parity evidence](validation/ui-parity.md),
[US3 manual checklist](validation/manual-us3.md), the Desktop delete dialog, and its Windows
rendering checks.

Put the payee and italic description on one wrapping line in the gray summary card. Show a
separator only when both values exist. Remove the “Journal entry lines” heading because the
Account, C, Debit, and Credit column headings identify the posting list.

---

## 2026-11-22 16:17:17 +00:00: Compact status in the journal delete preview

**Files Updated:** [spec.md](spec.md), [US3 parity evidence](validation/ui-parity.md),
[US3 manual checklist](validation/manual-us3.md), the Desktop delete dialog, and its Windows
rendering regression.

Place status between Account and Debit in the delete preview. Use the register's blank,
R, and checkmark markers for Uncleared, Reconciling, and Cleared. Keep the full status name
available through a tooltip and accessibility text. Remove the currency column from the
preview; the journal still stores and validates each line's currency.

---

## 2026-11-22 16:01:32 +00:00: Align the journal delete dialog with the source layout

**Files Updated:** [spec.md](spec.md), [US3 parity evidence](validation/ui-parity.md),
[US3 manual checklist](validation/manual-us3.md), the Desktop delete dialog, and a Windows
rendering regression.

Use the source dialog's gray summary card and compact posting rows. Show separate Debit and
Credit values, line status, and currency for each journal posting. Make the Delete action red
and label it Delete. Keep Cancel focused and safe by default. The earlier J07 screenshot showed
the current grid layout differed from the supplied source, so J01/J07 visual review must run
again on Windows.

---

## 2026-11-22 04:10:17 +00:00: Warn before journal reconciliation resets and confirm after Save

**Files Updated:** [spec.md](spec.md), [US3 parity evidence](validation/ui-parity.md),
[US3 manual checklist](validation/manual-us3.md), journal editor and register presentation,
and reset-notice regressions.

Show a yellow warning when an edit to a Cleared or Reconciling posting would reset it to
Uncleared. Update the warning as the draft changes. Show a dismissible confirmation above
the register after Save closes the editor. Continue keeps its result in the editor. This
addresses a manual J06 failure where the existing status-bar notice was clipped.

---

## 2026-11-22 02:39:41 +00:00: Complete US3 precision, diagnostics, and eligibility corrections

**Files Updated:** [tasks.md](tasks.md), [US3 validation](validation/us3.md),
[US3 parity evidence](validation/ui-parity.md), journal Core/editor/picker and diagnostic code,
reset-notice presentation, and portable/SQL/Windows regression sources.

Check source amount precision before decimal conversion on every save path. Complete safe
journal failure tracing, resolve historical closed references against the stored original entry,
and keep account choices eligible for each line/date. Identify reset postings with visible line
orders and account paths. Production SQL and dependencies are unchanged.

Record the clean cross-build, 99 portable passes, and 13 isolated SQL passes separately from
Windows acceptance. The Linux WindowsChecks host cannot start; keep target-run and rendered
notice evidence open under T105/T106 and the overlapping US3 validation tasks.

---

## 2026-11-22 02:01:53 +00:00: Improve account and journal keyboard entry

**Files Updated:** [spec.md](spec.md), [desktop UI contract](contracts/desktop-ui.md),
[ui-parity.md](ui-parity.md), [tasks.md](tasks.md), [US3 validation](validation/us3.md),
Desktop Accounts/journal views, posting view model, and related tests.

Enable account-Type name-prefix selection, return successful Continue to the Date input while
retaining the saved date, select posting account text on focus, and format amounts to two
places on focus loss. Preserve blank/invalid amounts and nonzero excess precision. Fresh
creation dialogs use book-local today; edits retain stored dates. Record Windows validation
separately from portable tests and cross-build results.

---

## 2026-11-21 23:35:01 +00:00: Show payees with optional italic descriptions in the register

**Files Updated:** [spec.md](spec.md), [desktop UI contract](contracts/desktop-ui.md),
[service contract](contracts/application-services.md), [ui-parity.md](ui-parity.md),
[tasks.md](tasks.md), [US3 validation](validation/us3.md), [database guide](../../database/README.md),
register SQL/model/mapping, Desktop summary template, and register/journal tests.

Display the payee first and the description in italic text when supplied, using a separator
only when both fields are present. Apply the same summary to the selected-entry details header.
Return Payee from the read procedure and document its explicit deployment to existing books.
Keep the existing dense register, search scope, ordering, and full-history financial calculations.

---

## 2026-11-21 22:46:17 +00:00: Add journal date keyboard shortcuts

**Files Updated:** [spec.md](spec.md), [desktop UI contract](contracts/desktop-ui.md),
[tasks.md](tasks.md), [US3 validation](validation/us3.md), Desktop journal editor and book scope,
and journal editor tests.

Support minus/plus day stepping and case-insensitive T for current book-local today in both
journal date inputs. Read today from the book calendar on each use, retain independent dates,
and handle blank/invalid inputs and date limits. Record portable and Windows checks separately.

---

## 2026-11-21 22:38:38 +00:00: Apply journal keyboard and presentation fixes

**Files Updated:** Desktop journal editor view/view model and window tests,
[desktop UI contract](contracts/desktop-ui.md), [tasks.md](tasks.md),
[US3 validation](validation/us3.md).

Apply the specified Description-to-posting focus order and reverse navigation. Keep layout
containers out of Tab navigation and add Ctrl+Shift+Delete for focused posting removal with
a two-line minimum. Make the Remove posting glyph readable and show the validation scrollbar
only when needed. Keep reconciliation read-only for US3. Cross-build and portable validation
are separate from pending interactive Windows verification.

---

## 2026-11-21 22:35:36 +00:00: Close active application windows with Ctrl+W

**Files Updated:** [spec.md](spec.md), [desktop UI contract](contracts/desktop-ui.md),
[ui-parity.md](ui-parity.md), [US3 validation](validation/us3.md), Desktop App/WindowShortcuts,
and Windows window-behavior tests.

Add Ctrl+W across application windows, including the journal editor and focused text fields.
Use normal window closing so existing pending-write, cancellation, and disconnect behavior
remains in effect. Closing a dialog leaves its owner open and does not save the draft.

---

## 2026-11-21 22:33:36 +00:00: Specify journal editor keyboard order

**Files Updated:** [spec.md](spec.md), [desktop UI contract](contracts/desktop-ui.md),
[ui-parity.md](ui-parity.md), [tasks.md](tasks.md), [US3 validation](validation/us3.md).

Require Tab from Description to enter the first posting account input, followed by Account,
Debit, Credit across posting rows, with reverse Shift+Tab navigation. Preserve keyboard access
to split changes and saving. Track implementation and Windows focus verification in T098.
Record the owner's screenshot review and the two observed presentation defects separately from
executed acceptance evidence. Reconciliation editing remains US4.

---

## 2026-11-21 02:21:44 +00:00: Use .NET trace for Phase 1 diagnostics

**Files Updated:** [tasks.md](tasks.md).

Send redacted account and register failure events through the app's existing .NET trace
output in Phase 1. Defer the persistent rolling log file to Phase 2.

---

## 2026-11-21 02:12:23 +00:00: Approve the five-tab US2 sidebar

**Files Updated:** [spec.md](spec.md), [ui-parity.md](ui-parity.md),
[accounting-model.md](accounting-model.md), [data-model.md](data-model.md),
[tasks.md](tasks.md), [manual US2](validation/manual-us2.md), [US2 validation](validation/us2.md).

Approve Banks, Credit Cards, Investments, Loans Payable, and Other as the register tabs.
Give Loan Payable accounts with the stored Other group a dedicated tab. Keep the remaining
Other and Expenses accounts reachable through type sections in Other. The stored group and
account type catalogs stay as documented. Retest tab order, routing, and group overrides
in the revised M06.

---

## 2026-11-17 12:06:01 +00:00: Use migrations as authoritative table definitions

**Files Updated:** [constitution](../../.specify/memory/constitution.md), [spec.md](spec.md),
[plan.md](plan.md), [research.md](research.md), [data-model.md](data-model.md), [tasks.md](tasks.md),
[requirements checklist](checklists/requirements.md), [database guide](../../database/README.md).

Amend the constitution from 2.0.1 to 3.0.0 at the owner's request. Remove the requirement to
maintain separate current table definitions. One-time creation and alteration migrations are
authoritative for tables. Applied migrations remain immutable. Repeatable SQL objects retain
one current executable definition in the grate package.

Remove database/tables and its ten review-only SQL files. Align active artifacts and future
verification tasks with this rule. No migration scripts, stored database objects, application
behavior, or schema-version values change. Existing databases need no migration for this cleanup.

---

## 2026-11-16 03:49:46 +00:00: Refine connection dialogs and fix the close path

**Files Updated:** [desktop UI contract](contracts/desktop-ui.md), [US1 validation](validation/us1.md).

Disable SQL credentials when Windows integrated credentials are selected. Make the shell TLS
warning dismissible. Replace setup actions with Close after successful initialization; retain
retry controls after failure. These changes implement the user's connection-screen feedback.

Defer the final main-window Close until its original Closing event returns. A synchronous
disconnect could otherwise call Close during that event. Stop startup completion from reopening
a dialog after closing starts. Add Windows regression checks; record that their execution still
requires Windows. Ignore generated grate output in the shared gitignore.

---

## 2026-11-16 03:30:30 +00:00: Deliver implementation through US1

**Files Updated:** [tasks.md](tasks.md), [quickstart.md](quickstart.md), [US1 validation](validation/us1.md).

Deliver the .NET solution, shared grate schema, profile storage, connection/setup services,
session switching, WPF connection dialogs, and service/SQL/Windows test projects. Mark completed
tasks through US1. Keep T018 open for the dedicated transport matrix and T027 open for Windows
execution. Do not mark unexecuted checks as passing.

Separate maintenance and runtime SQL credentials. Verify the runtime login can open a prepared
book while SQL denies DDL. Inject a deployment error to verify schema/version rollback. Record
actual checks, target-environment limitations, and the implementation self-review in validation.

---

## 2026-11-16 03:27:22 +00:00: Run maintenance scripts in the schema transaction

**Files Updated:** [database package](../../database/README.md), [testing guide](../../docs/testing.md).

Run grate permissions and afterMigration in the schema transaction. The first live SQL test
waited because autonomous permission scripts needed locks held by the same migration. The
setup and repeated-initialization test passes after this change. Publish version 1 from
`database/afterMigration/999_SetSchemaVersion.sql` after all preceding scripts succeed.

Read local maintenance credentials from the ignored `fatstacks_maintenance.udl`. Keep runtime
credentials in a separate file. The maintenance login creates and owns isolated test databases.

---

## 2026-11-16 02:16:19 +00:00: Generate implementation tasks

**Files Updated:** [tasks.md](tasks.md), [plan.md](plan.md), [spec.md](spec.md).

Create 68 dependency-ordered tasks across setup, shared foundation, the five user stories, and
release validation. Include the required financial, SQL Server, and Windows checks, exact schema
constraints, independent story checkpoints, and parallel work examples. Link the task list from
the plan and mark the spec ready for implementation.

Preserve the current scope: StoredProcedureRepository contains all procedure calls, EF handles
reconciliation and metadata, and schema compatibility uses a stored integer with a hardcoded
expected version. Securities remain required. The tasks add no journal outcome-verification
protocol. This workflow generates documents; implementation checks remain unexecuted.

---

## 2026-11-15 23:30:45 +00:00: Identify research decisions consistently

**Files Updated:** [research.md](research.md).

Assign D-001 through D-008 to the research decisions. Use D for decisions because R already
identifies architecture-review findings. Keep decision IDs stable when wording or order changes,
and give new decisions the next unused ID.

---

## 2026-11-15 23:28:16 +00:00: Name the shared stored-procedure repository

**Files Updated:** [plan.md](plan.md), [research.md](research.md), [application-services.md](contracts/application-services.md).

Rename JournalRepository to StoredProcedureRepository. The name reflects the constitution's
requirement that one service or repository contain all application stored-procedure calls.
Keep parameter binding, execution, and result mapping in this repository. Application services
own business workflows.

---

## 2026-11-15 23:18:19 +00:00: Remove journal outcome verification

**Files Updated:** [spec.md](spec.md), [plan.md](plan.md), [research.md](research.md), [data-model.md](data-model.md), [application-services.md](contracts/application-services.md), [desktop-ui.md](contracts/desktop-ui.md), [quickstart.md](quickstart.md), [accounting-model.md](accounting-model.md), [architecture-review.md](architecture-review.md).

Remove the FR-017 sentence that requires uncertain journal outcomes to be identified and
verified before retrying, as requested by the owner. Remove the planned JournalOperation table,
operation IDs, receipts, local pending marker, verification service, retry protocol, restart
blocking, and their validation scenarios. Align the related edge case, SC-004, and source-review
recommendation so they do not restore the removed requirement.

Keep stale-version detection, atomic journal changes, draft retention, and prevention of repeated
submissions while a save is pending. Whole-entry saves and deletes still use procedures;
reconciliation still uses an EF transaction. This changes planning documents only.

---

## 2026-11-15 22:27:39 +00:00: Plan the simpler single-user implementation

**Files Updated:** [plan.md](plan.md), [research.md](research.md), [data-model.md](data-model.md), [quickstart.md](quickstart.md), [application-services.md](contracts/application-services.md), [desktop-ui.md](contracts/desktop-ui.md), [accounting-model.md](accounting-model.md), [architecture-review.md](architecture-review.md), [spec.md](spec.md).

Regenerate the plan against constitution 2.0.1 and the updated functional requirements. Use
three production projects, ordinary EF setup operations, grate deployment, and a simple exact
schema-version check. Record a requirement or concrete current risk for each mechanism. Align
the source review's transport advice with FR-030 and correct the spec's branch and planning status.

Use procedures for journal saves, deletes, and register reads, following the owner's support
for that boundary. Use EF for line reconciliation after the owner questioned the need for a
procedure. Limit versions and outcome receipts to FR-017 journal operations. A receipt can record
Applied or terminal NotApplied so a late command cannot run after negative verification. Keep
holding-history checks for FR-025 and omit general recovery, permission, and schema frameworks.

Add a runnable validation guide for the planned implementation and record the current evidence
limits. No application, database, UI, or performance test ran during this planning workflow.

---

## 2026-11-15 16:00:41 -06:00: Clarify monetary validation boundaries

**Files Updated:** [constitution.md](../../.specify/memory/constitution.md), [plan.md](plan.md), [quickstart.md](quickstart.md), [research.md](research.md), [data-model.md](data-model.md), [spec.md](spec.md), [requirements.md](checklists/requirements.md), [application-services.md](contracts/application-services.md), [accounting-model.md](accounting-model.md), [functional-requirements-safety-review.md](../../.workspace/functional-requirements-safety-review.md), [decisions-ledger.md](decisions-ledger.md).

Clarify the constitution as version 2.0.1 and align FR-014 and the planning guidance.
Validate monetary inputs and final persisted values before narrowing conversions. Permit extra
precision in intermediate decimal calculations and value-preserving trailing zeros. Use typed
decimal SQL parameters instead of a numeric-text parsing protocol. No per-assignment checks,
custom money types, or duplicate SQL parsing are required. Keep independent security quantity
scales, wider totals, explicit rounding policies, and range checks. Update C08 and the report's
source fingerprint. This changes documentation only; implementation remains pending.

---

## 2026-11-15 15:51:12 -06:00: Require explicit procedure/view definition merges

**Files Updated:** [spec.md](spec.md), [plan.md](plan.md), [quickstart.md](quickstart.md), [requirements.md](checklists/requirements.md), [research.md](research.md), [functional-requirements-safety-review.md](../../.workspace/functional-requirements-safety-review.md), [decisions-ledger.md](decisions-ledger.md).

Add FR-033 requiring one current SQL definition per procedure/view and Git -merge attributes
on their grate folders. Keep text diffs. Concurrent edits to one file require deliberate
resolution even when lines do not overlap. This addresses C07 merge review for the solo project,
without claiming to detect cross-file object redefinitions or replace grate ownership,
immutable applied migrations, or consistent current definitions. Configuration and fixture
validation remain implementation work; no Git attribute settings were changed here.

---

## 2026-11-15 15:45:42 -06:00: Keep schema compatibility to a fatal version comparison

**Files Updated:** [spec.md](spec.md), [data-model.md](data-model.md), [plan.md](plan.md), [contracts/application-services.md](contracts/application-services.md), [research.md](research.md), [quickstart.md](quickstart.md), [checklists/requirements.md](checklists/requirements.md), [safety review](../../.workspace/functional-requirements-safety-review.md), [decisions-ledger.md](decisions-ledger.md).

Add FR-032 for a lightweight exact schema-version comparison. A mismatch, missing version, or
failed version read is fatal to that connection attempt, with the app disconnected and dialog
available. Remove custom manifests, object inventories, schema-level locking, tightly coupled
runner/book bootstrap, and automatic migration recovery. Keep grate ownership, normal migration
history/checks, current definitions, safe explicit setup, and separate FR-017 journal recovery.

---

## 2026-11-15 15:39:09 -06:00: Adopt approved single-user security exceptions

**Files Updated:** [constitution.md](../../.specify/memory/constitution.md), [plan.md](plan.md), [quickstart.md](quickstart.md), [research.md](research.md), [data-model.md](data-model.md), [spec.md](spec.md), [requirements.md](checklists/requirements.md), [application-services.md](contracts/application-services.md), [desktop-ui.md](contracts/desktop-ui.md), [functional-requirements-safety-review.md](../../.workspace/functional-requirements-safety-review.md), [decisions-ledger.md](decisions-ledger.md).

Approve constitution 2.0.0 and FR-030/FR-031: warn without blocking for no TLS and self-signed
or expired SQL certificates. Use TLS when available and preserve ordinary connection failures.
Exclude application-required backup/encryption/classification/key-management/log-encryption
infrastructure while the desktop app remains single-user. Keep saved-credential protection,
FR-029, and migration/recovery documentation. Operator-managed backups/protection are optional.
Review these exceptions before introducing multi-user access.

---

## 2026-11-15 15:36:30 -06:00: Prohibit sensitive values in logs

**Files Updated:** [spec.md](spec.md), [plan.md](plan.md), [checklists/requirements.md](checklists/requirements.md), [decisions-ledger.md](decisions-ledger.md).

Add FR-029 to prohibit sensitive financial data, account numbers, passwords, tokens, and
secret-bearing connection strings in logs, SQL diagnostics, and exception output. Keep EF
sensitive-data logging disabled. This makes existing constitution protections explicit.
TLS-warning behavior and infrastructure exclusions are not adopted by this entry; their
conflict with Principle IV requires a separate approved constitutional adjustment.

---

## 2026-11-15 14:53:23 -06:00: Require parameterized access and a restricted runtime identity

**Files Updated:** [spec.md](spec.md), [plan.md](plan.md), [quickstart.md](quickstart.md), [checklists/requirements.md](checklists/requirements.md), [functional-requirements-safety-review.md](../../.workspace/functional-requirements-safety-review.md), [decisions-ledger.md](decisions-ledger.md).

Promote report recommendation R02 to FR-028. Require EF query APIs or parameterized SQL,
including parameter binding for raw SQL through EF. Prohibit concatenating user values into
SQL text. Normal access uses a non-administrator identity without schema-change permissions;
initialization and grate migrations use separate explicit maintenance privileges.

Add literal-input acceptance and validation coverage. Move the report item into its required
safeguards section. These are ordinary database practices, not a new recovery subsystem.

---

## 2026-11-15 13:20:23 -06:00: Limit FR-017 to journal entries and lines; clarify atomic deletion

**Files Updated:** [spec.md](spec.md), [contracts/application-services.md](contracts/application-services.md), [data-model.md](data-model.md), [research.md](research.md), [plan.md](plan.md), [contracts/desktop-ui.md](contracts/desktop-ui.md), [quickstart.md](quickstart.md), [accounting-model.md](accounting-model.md), [checklists/requirements.md](checklists/requirements.md), [decisions-ledger.md](decisions-ledger.md).

Limit stale-version checks and durable uncertain-outcome recovery to JournalEntry and
JournalEntryLine operations. Preserve journal receipts, pending-operation recovery, and line
reconciliation conflict handling. Remove setup receipts, setup expected-version requirements,
and protected EF metadata recovery records from the current design. Account, book, and security
setup keep ordinary validation, atomic transactions, and cross-record locks where needed.

FR-018 explicitly deletes the journal entry and every line in one atomic transaction. This
clarifies an existing atomic-delete requirement. No runtime implementation or test was changed.

---

## 2026-11-15 10:37:50 -06:00: Align active feature documents with constitution 1.1.0

**Files Updated:** [spec.md](spec.md), [plan.md](plan.md), [research.md](research.md), [data-model.md](data-model.md), [accounting-model.md](accounting-model.md), [contracts/application-services.md](contracts/application-services.md), [contracts/desktop-ui.md](contracts/desktop-ui.md), [architecture-review.md](architecture-review.md), [ui-parity.md](ui-parity.md), [quickstart.md](quickstart.md), [checklists/requirements.md](checklists/requirements.md), [decisions-ledger.md](decisions-ledger.md).

Apply the constitution's technology constraints, naming and key conventions, dependency
injection boundaries, and document rules to this feature. Refresh the compliance review and
validation guide. Document reasons for every stored-procedure write path. Clarify that logical
book identity is separate from the local numeric key and that identifier formats are defined
for phase 1, while API/CLI contract design remains deferred.

Keep current rationale in research and planning documents. Move requirement-change narratives
and follow-up notes into this ledger. Preserve source findings, migration guidance, and limits
of verification evidence. This is a documentation change; no runtime test result is claimed.

---

## 2026-11-15 10:37:50 -06:00: Backfill: use Autofac property injection

**Files Updated:** [plan.md](plan.md), [research.md](research.md), [quickstart.md](quickstart.md).

Backfill recorded at the datetime above. The original change datetime could not be
ascertained. File links identify the affected current documents, not an exact edit chronology.

Select Autofac property injection in place of manual dependency wiring. Keep registration and
resolution at the App composition boundary, with mandatory properties supplied before use.
Define application, workflow, and operation lifetimes and disposal. Core contracts remain plain
C# without Autofac types. This records the owner's dependency-injection preference.

---

## 2026-11-15 10:37:50 -06:00: Backfill: rename the intermediate reconciliation state

**Files Updated:** [spec.md](spec.md), [data-model.md](data-model.md), [accounting-model.md](accounting-model.md), [contracts/desktop-ui.md](contracts/desktop-ui.md), [architecture-review.md](architecture-review.md), [quickstart.md](quickstart.md).

Backfill recorded at the datetime above. The original change datetime could not be
ascertained. File links identify the affected current documents, not an exact edit chronology.

Rename Clearing to Reconciling. Keep Uncleared and Cleared unchanged. Preserve the non-null
tinyint mapping 0, 1, 2, the Uncleared default, and line-level reconciliation. This is a naming
change, not a fourth state or a change to accounting effects.

---

## 2026-11-15 10:37:50 -06:00: Backfill: use numeric relational keys and date names without Utc

**Files Updated:** [plan.md](plan.md), [research.md](research.md), [data-model.md](data-model.md), [accounting-model.md](accounting-model.md), [contracts/application-services.md](contracts/application-services.md), [quickstart.md](quickstart.md).

Backfill recorded at the datetime above. The original change datetime could not be
ascertained. File links identify the affected current documents, not an exact edit chronology.

Replace general GUID record keys with bigint identities and use tinyint for small enum tables.
Use single-column primary and foreign keys with separate combined UNIQUE constraints. Name
UTC timestamp columns CreateDate, UpdateDate, and RecordDate. Retain GUIDs only for specific
uses: logical book identity, command correlation before key allocation, and local profile IDs.

Database-assigned IDs require create results and receipts to return assigned keys. Recover a
pending create by OperationId without requiring its unreceived target ID. JournalEntryId also
provides deterministic equal-date ordering, without a second entry sequence column.

---

## 2026-11-15 10:37:50 -06:00: Backfill: select hybrid EF Core and procedure access with grate ownership

**Files Updated:** [plan.md](plan.md), [research.md](research.md), [data-model.md](data-model.md), [accounting-model.md](accounting-model.md), [contracts/application-services.md](contracts/application-services.md), [quickstart.md](quickstart.md), [checklists/requirements.md](checklists/requirements.md).

Backfill recorded at the datetime above. The original change datetime could not be
ascertained. File links identify the affected current documents, not an exact edit chronology.

Use EF Core for reads and ordinary atomic metadata writes. Use stored procedures for guarded
accounting writes without forcing complex operations through EF. Put all application procedure
calls in one repository. Financial procedures retain aggregate validation and operation receipts;
EF metadata updates use concurrency checks and read-back/review for uncertain outcomes.

Select grate instead of the earlier DbUp proposal. Require grate for all database definitions
and schema changes, including tables. The owner's final decision removes the earlier option
of EF table migrations. Keep current definitions alongside immutable migration scripts so
concurrent changes meet in the same object definition and deployed schemas can be checked.

---

## 2026-11-15 10:37:50 -06:00: Backfill: protect uncertain operations and immutable session routes

**Files Updated:** [plan.md](plan.md), [research.md](research.md), [data-model.md](data-model.md), [contracts/application-services.md](contracts/application-services.md), [quickstart.md](quickstart.md).

Backfill recorded at the datetime above. The original change datetime could not be
ascertained. File links identify the affected current documents, not an exact edit chronology.

Require terminal NotCommitted records when outcome resolution overtakes a delayed command.
Receipt absence alone does not prove non-commit. Keep immutable connection snapshots for active
operations and protect each pending operation's original recovery route outside main settings.
These rules address delayed writes, profile edits during operations, and settings corruption
without silently redirecting or replaying financial writes.

---

## 2026-11-15 10:37:50 -06:00: Backfill: separate connection-profile and logical-book identities

**Files Updated:** [spec.md](spec.md), [accounting-model.md](accounting-model.md), [plan.md](plan.md), [research.md](research.md), [data-model.md](data-model.md), [contracts/application-services.md](contracts/application-services.md), [checklists/requirements.md](checklists/requirements.md).

Backfill recorded at the datetime above. The original change datetime could not be
ascertained. File links identify the affected current documents, not an exact edit chronology.

Give saved profiles stable identities independent of friendly names and connection details.
Pin the expected logical book identity and require explicit reassociation for a different book.
Prepare stable targeting for future API/CLI use without implementing those interfaces. Future
automated writes require an explicit target, rather than the desktop's last-opened profile.

---

## 2026-11-15 10:37:50 -06:00: Backfill: reopen the last successfully activated connection

**Files Updated:** [spec.md](spec.md), [accounting-model.md](accounting-model.md), [ui-parity.md](ui-parity.md), [contracts/desktop-ui.md](contracts/desktop-ui.md), [checklists/requirements.md](checklists/requirements.md).

Backfill recorded at the datetime above. The original change datetime could not be
ascertained. File links identify the affected current documents, not an exact edit chronology.

Automatically open the last successfully activated profile on startup. Renames preserve that
preference; failed switches and connection tests do not replace it. First use, cancellation,
and missing or failed connections lead to the connection dialog without opening another book
or creating a schema automatically.

---

## 2026-11-15 10:37:50 -06:00: Backfill: preserve Payment and Deposit register labels

**Files Updated:** [spec.md](spec.md), [accounting-model.md](accounting-model.md), [ui-parity.md](ui-parity.md), [contracts/desktop-ui.md](contracts/desktop-ui.md), [checklists/requirements.md](checklists/requirements.md).

Backfill recorded at the datetime above. The original change datetime could not be
ascertained. File links identify the affected current documents, not an exact edit chronology.

Retain Payment/Deposit in the register while storing and editing explicit Debit/Credit values.
A selected account's net credit appears as Payment and net debit as Deposit, including credit
cards. Keep signed balances as Debit minus Credit. This preserves the preferred UI behavior
without changing the double-entry model.

---

## 2026-11-15 10:37:50 -06:00: Backfill: define account types separately from accounting classes

**Files Updated:** [spec.md](spec.md), [accounting-model.md](accounting-model.md), [architecture-review.md](architecture-review.md), [checklists/requirements.md](checklists/requirements.md).

Backfill recorded at the datetime above. The original change datetime could not be
ascertained. File links identify the affected current documents, not an exact edit chronology.

Add an explicit eleven-type catalog, including Bank, Credit Card, Loan Receivable, Loan Payable,
and Investment/Brokerage. Derive class and default display group from type and allow a stored
group override. Preserve all five accounting classes. Securities remain holdings, not a sixth
class. Specialized card/loan workflows and existing-account type changes remain deferred.

---

## 2026-11-15 10:37:50 -06:00: Backfill: start with new books and one currency per book

**Files Updated:** [spec.md](spec.md), [accounting-model.md](accounting-model.md), [ui-parity.md](ui-parity.md), [checklists/requirements.md](checklists/requirements.md).

Backfill recorded at the datetime above. The original change datetime could not be
ascertained. File links identify the affected current documents, not an exact edit chronology.

Defer Beancount import and start with new databases. Replace the initial general multicurrency
scope with one currency per book, defaulting to USD. Reject mismatched line currencies, lock
currency after the first saved entry, and defer conversion. This follows the owner's preference
for the simplest useful phase-1 scope.

---

## 2026-11-15 10:37:50 -06:00: Backfill: preserve meaning while simplifying documents

**Files Updated:** [architecture-review.md](architecture-review.md), [plan.md](plan.md), [research.md](research.md), [data-model.md](data-model.md), [quickstart.md](quickstart.md), [contracts/application-services.md](contracts/application-services.md), [contracts/desktop-ui.md](contracts/desktop-ui.md).

Backfill recorded at the datetime above. The original change datetime could not be
ascertained. File links identify the affected current documents, not an exact edit chronology.

Target approximately 80% of ASD-STE100 through direct sentences and consistent terminology,
without claiming formal compliance. Preserve conditions, qualifications, and failure behavior.
Keep acceptance criteria focused on distinct observable outcomes, and distinguish document
review from unexecuted runtime checks. The constitution incorporates this writing guidance.

---


## 2026-11-24 — Implement the Phase 15 US3 editor contract

Implemented the posting row numbers, contract colors, aligned totals footing, live field errors,
and amber reconciliation-reset markers in the WPF editor. Reused the existing Core validation
rules and retained SQL behavior. Added portable behavior cases and a Windows layout/accessibility
regression. Implementation was restricted to US3. Windows acceptance and SQL fixture execution
remain unverified; see the Phase 15 section in validation/us3.md.

## 2026-12-19 — Phase 8 Windows candidate

Keep 1.0.0 from the SDK-generated manifest as the candidate version with schema 2.
The framework-dependent win-x64 package uses the .NET 10 Desktop Runtime and grate 2.3.0.
The package upgraded a disposable version 1 schema and a repeat deployment retained version 2.
The NuGet audit found no known vulnerable packages in the restored solution. Package notices
are bundled. See [release guidance](../../docs/releases/phase-1.md) and
[acceptance evidence](validation/acceptance.md).

Carry forward the owner's Run 4 timings and completed manual smoke checks. Leave final
acceptance open until the current Windows journeys, packaged startup, guided first-book run
and outstanding comparisons have evidence or the applicable scope is explicitly revised.
The earlier plaintext endpoint limitation remains recorded separately.

## Phase 24 — hold release

Retain Run 4, T146 and the US3 owner closeout. The revised selection colors and account
read cancellation require interactive Windows checks. Earlier package launch evidence
does not cover this candidate. Keep acceptance open for the [remaining checks](validation/acceptance.md),
including the owner’s first-book walkthrough and packaged restart.

## 2026-12-25 — Adopt Option 01 for the desktop shell and journal editor

Adopt the revised menu and register command bar, compact book/profile header, and bottom-right
Book & Connection popover. Keep SQL transport warnings visible for the active session through
the corner indicator. Use the bottom strip and inline editor cues for reconciliation feedback.

Supersede the earlier Payment and Deposit label choice with Debit and Credit, in the same order
as the editor and entry details. Label the other side Counter-Account and add payee to the
existing search. Balance calculations continue to use all applicable history.
