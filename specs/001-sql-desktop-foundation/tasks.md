# Tasks: SQL Desktop Foundation

**Release status** — The owner [approved Phase 1 version 1.0.0](validation/acceptance.md)
with documented limitations and deferrals. T155 and T158 provide the final acceptance
and package evidence. T153 remains partial under the agreed scope.

**Input:** [spec.md](spec.md), [plan.md](plan.md), [research.md](research.md),
[data-model.md](data-model.md), [application services](contracts/application-services.md),
[desktop UI](contracts/desktop-ui.md), and [quickstart.md](quickstart.md).

**Organization:** Shared setup, shared foundation, five user stories, then release validation.
Each checkbox is one implementation task. IDs remain stable once work starts.

**Tests:** The spec calls for automated write checks and acceptance evidence. Constitution III
also requires business-rule and SQL boundary tests. Write the listed tests before the related
implementation. Confirm they fail for the missing behavior, then make them pass. A test project
that cannot build is not evidence of a failing behavioral test.

**Format:** `- [ ] Tnnn [P] [USn] Description with file paths`. `[P]` marks work that can run
beside the explicitly named tasks in the parallel examples. It does not bypass prerequisites.
All paths are relative to the repository root. Referenced source files are planned outputs.

**Scope:** Follow research decisions D-001–D-008. Put all procedure calls in
`StoredProcedureRepository`. Use EF for metadata and line reconciliation. Use one hardcoded
expected schema version and one stored integer. Journal controls cover stale-version detection
and atomic writes under FR-017.
Securities remain required by US5. Add no safeguards without a requirement or concrete current risk.

## Phase 1: Setup

**Purpose:** Establish the .NET 10 projects, required tools, and Windows build checks.

- [x] T001 Create `FatStacks.slnx`, `src/FatStacks.Core/FatStacks.Core.csproj`, `src/FatStacks.Infrastructure/FatStacks.Infrastructure.csproj`, and `src/FatStacks.Desktop/FatStacks.Desktop.csproj`. Target Core/Infrastructure at `net10.0` and WPF at `net10.0-windows`. Keep references consistent with the three boundaries in D-001.

- [x] T002 Pin a supported .NET 10 SDK patch in `global.json`. Enable nullable references and repository analyzer settings in `Directory.Build.props` and `.editorconfig`. Select the Microsoft.Testing.Platform runner used by quickstart commands.

- [x] T003 Pin EF Core 10 SQL Server, SqlClient, Autofac, grate, and MSTest versions in the project files and `.config/dotnet-tools.json`. Record purpose, license, transitive footprint, support, and security findings in `docs/dependencies.md` before adoption (D-008).

- [x] T004 Create `tests/FatStacks.Tests/FatStacks.Tests.csproj`, `tests/FatStacks.SqlTests/FatStacks.SqlTests.csproj`, and `tests/FatStacks.WindowsChecks/FatStacks.WindowsChecks.csproj`. Configure MSTest and platform UI Automation references without adding a wrapper framework.

- [x] T005 [P] Copy the required WPF resources, icons, and Fluent license from `.workspace/dotnet-beancount/src/BeancountViewer/` into `src/FatStacks.Desktop/Assets/` and `src/FatStacks.Desktop/App.xaml`. Retain the baseline styles and remove file-parser dependencies.

- [x] T006 [P] Add a Windows restore/build/analyzer/service-test job in `.github/workflows/ci.yml`. Add a SQL Server test job using isolated test credentials, and document the interactive-session requirement for UI tests in `docs/testing.md`. Missing SQL/UI prerequisites must remain visible.

- [x] T007 [P] Document Windows 11 x64, SQL Server 2022+, .NET desktop workload/runtime, restore/build/test/run commands, and external credential setup in `README.md` (Principle II; D-008).

**Checkpoint:** The empty solution restores, builds, and runs its test harnesses on compatible runners.

## Phase 2: Foundation

**Purpose:** Provide shared storage and platform boundaries before user-story work.
The schema tasks reproduce field constraints from the data model verbatim. They also require
single-column keys, bigint identity defaults except singleton rows, tinyint catalogs, date-only
accounting dates, and UTC `CreateDate`/`UpdateDate` columns.

- [x] T008 Create the grate package layout in `database/README.md`, `database/up/`, `database/sprocs/`, `database/views/`, and `database/types/`. Use one-time migrations as the authoritative table definitions; keep no separate copies. Keep applied scripts immutable. Configure `text -merge` for procedure/view definitions in `.gitattributes`. Add `database/permissions/RuntimeRole.sql` for a non-administrator runtime role with required table DML and procedure EXECUTE rights, but no DDL. Apply it explicitly with maintenance privileges after schema deployment. Do not use EF migrations or schema creation (FR-028/033; D-006).

- [x] T009 Create catalogs, Book, and SchemaVersion in `database/up/001_CreateBookAndCatalogs.sql`.

  Catalog constraints:
  “AccountClass | AccountClassId tinyint PK; unique Name; five rows: Assets, Liabilities, Equity, Income, Expenses”;
  “DisplayGroup | DisplayGroupId tinyint PK; unique Name; Banks, Credit Cards, Investments, Expenses, Other”;
  “AccountType | AccountTypeId tinyint PK; unique Name; AccountClassId FK; DefaultDisplayGroupId FK”;
  “Currency | CurrencyId tinyint PK; unique Code char(3); Name; FractionalDigits tinyint”;
  “Bank | Assets | Banks”;
  “Cash | Assets | Banks”;
  “Credit Card | Liabilities | Credit Cards”;
  “Loan Receivable | Assets | Other”;
  “Loan Payable | Liabilities | Other”;
  “Investment/Brokerage | Assets | Investments”;
  “Other Asset | Assets | Other”;
  “Other Liability | Liabilities | Other”;
  “Equity | Equity | Other”;
  “Income | Income | Other”;
  “Expense | Expenses | Expenses”.

  Book constraints:
  “BookId | bigint PK, assigned 1 without IDENTITY; CHECK BookId = 1 permits only one book”;
  “StableIdentifier | uniqueidentifier, NOT NULL, UNIQUE; permanent logical identity”;
  “Name | nvarchar(200), required”;
  “CurrencyId | tinyint FK, required; defaults to USD during setup”;
  “TimeZoneId | nvarchar(100), required; valid Windows TimeZoneInfo ID”;
  “CurrencyLocked | bit, default 0; becomes 1 with the first saved journal entry”;
  “CreateDate, UpdateDate | UTC datetime2(7)”.

  SchemaVersion constraints:
  “SchemaVersion has SchemaVersionId bigint PK, assigned 1 without IDENTITY, with CHECK value = 1.”;
  “Its Version is int NOT NULL.” Seed the five classes, five stored groups, eleven type mappings, USD (2), EUR (2), and JPY (0). Publish schema version 1 only at successful package completion; never seed a user Book in SQL. CurrencyLocked remains true after entries are deleted (FR-007/020/024/032).

- [x] T010 Create Account in `database/up/002_CreateAccounts.sql`.

  Field constraints:
  “AccountId | bigint PK”;
  “BookId | bigint FK”;
  “ParentAccountId | nullable bigint FK to Account”;
  “Name | nvarchar(200), trimmed and nonempty”;
  “AccountTypeId | tinyint FK; fixed after creation in phase 1”;
  “DisplayGroupId | tinyint FK; defaults from type, may be changed”;
  “OpenDate, CloseDate | date; CloseDate nullable”;
  “CreateDate, UpdateDate | UTC datetime2(7)”. Preserve “UNIQUE(BookId, ParentAccountId, Name)” under a case-insensitive collation;
  “CHECK ParentAccountId differs from AccountId.”;
  “CHECK CloseDate is null or later than OpenDate.” Keep foreign keys restrictive (FR-008).

- [x] T011 Create journal tables in `database/up/003_CreateJournal.sql`.

  Header constraints:
  “JournalEntryId | bigint PK; stable identity and equal-date ordering key”;
  “BookId | bigint FK”;
  “AccountingDate | date, required”;
  “BankPostingDate | nullable date, independent of AccountingDate”;
  “Payee | nvarchar(200), optional”;
  “Description | nvarchar(1000), required; may be empty”;
  “EntryKind | tinyint: 0 ordinary, 1 security opening, 2 security transfer”;
  “Version | rowversion”;
  “CreateDate, UpdateDate | UTC datetime2(7)”.

  Line constraints:
  “JournalEntryLineId | bigint PK; preserved on edits”;
  “JournalEntryId | bigint FK”;
  “AccountId | bigint FK”;
  “LineOrder | int, positive; UNIQUE(JournalEntryId, LineOrder)”;
  “Debit, Credit | decimal(10,2), NOT NULL”;
  “ReconciliationStatus | tinyint, NOT NULL, default 0; CHECK value in (0,1,2)”;
  “SecurityId | nullable bigint FK”;
  “Quantity | nullable decimal(18,8), signed movement”;
  “Version | rowversion”;
  “CreateDate, UpdateDate | UTC datetime2(7)”. Enforce “CHECK requires Debit > 0 and Credit = 0, or Credit > 0 and Debit = 0.” Preserve independent rowversions and restrictive foreign keys. Add the three indexes named in data-model.md; the security FK follows the next migration (FR-014/017/019/021).

- [x] T012 Create Security and finish security-line constraints in `database/up/004_CreateSecurities.sql`.

  Fields:
  “SecurityId | bigint PK”;
  “BookId | bigint FK”;
  “Symbol | nvarchar(32), required; UNIQUE(BookId, Symbol)”;
  “Name | nvarchar(200), required”;
  “QuantityPrecision | tinyint, CHECK 0 through 8”;
  “CreateDate, UpdateDate | UTC datetime2(7)”. Enforce “CHECK requires SecurityId and Quantity together, with nonzero Quantity.” Positive quantity accompanies a debit; negative quantity accompanies a credit. Apply these constraints through the one-time migration. Use the schema-version publication step in `database/afterMigration/999_SetSchemaVersion.sql` (FR-025).

- [x] T013 Implement mapped entities, explicit SQL types/lengths, relationships, and rowversion concurrency tokens in `src/FatStacks.Infrastructure/Persistence/BookDbContext.cs` and `src/FatStacks.Infrastructure/Persistence/Entities/`. Match the preceding schema tasks exactly; use assigned singleton keys and one context per operation. Add sanitized failure-category mapping in `src/FatStacks.Infrastructure/Diagnostics/DatabaseErrors.cs`. Disable sensitive-data and private SQL parameter logging (FR-028/029).

- [x] T014 Define UI-independent typed outcomes and operation contracts in `src/FatStacks.Core/Contracts/`. Add operation-scoped context/connection creation in `src/FatStacks.Infrastructure/Persistence/BookDatabase.cs` and the sole procedure-call class in `src/FatStacks.Infrastructure/Persistence/StoredProcedureRepository.cs`. Limit it to typed parameter binding, execution, and result mapping; keep workflows in services (D-001/002).

- [x] T015 Create isolated grate-deployed SQL fixtures in `tests/FatStacks.SqlTests/Fixtures/BookDatabaseFixture.cs` and Windows launch helpers in `tests/FatStacks.WindowsChecks/Fixtures/DesktopFixture.cs`. Separate synthetic fixtures from production configuration. Verify required constraints and runtime DDL denial in `tests/FatStacks.SqlTests/SchemaTests.cs`; record actual test outcomes.

**Checkpoint:** Grate creates an empty compatible schema. EF maps it without creating it.
SQL constraints and the test fixtures work on SQL Server. No story begins before this foundation passes.

## Phase 3: US1 — Connect to the Right Book (P1)

**Goal:** Initialize explicitly, save named profiles, and open one identified book at a time.

**Independent test:** Initialize two empty databases, open/switch/restart, then try an unreachable
profile, wrong Book identity, and mismatched schema version. Expect no leaked records, automatic
schema changes, or fallback connection. The connection dialog remains available after failure.

### Tests

- [x] T016 [P] [US1] Write profile tests in `tests/FatStacks.Tests/Profiles/ProfileTests.cs`: stable GUIDs, case-insensitive unique nonempty names, rename/remove, corrupt configuration, unavailable credential protection, atomic replacement failure, and last-successful-profile behavior (FR-001/002/003/006).

- [x] T017 [P] [US1] Write real SQL connection/setup tests in `tests/FatStacks.SqlTests/Connections/ConnectionTests.cs`: empty/repeated/unrelated/interrupted setup, separate maintenance privileges, stored-version equality, missing/unreadable/mismatched version, distinct Book IDs, and explicit reassociation (FR-005/028/032).

- [ ] T018 [P] [US1] Write session tests in `tests/FatStacks.Tests/Connections/SessionTests.cs` and transport cases in `tests/FatStacks.SqlTests/Connections/TransportTests.cs`. Cover delayed reads, write-target capture, switch cancellation/failure, and startup cancellation (FR-003/004). The transport verification portion is superseded by T146, with its accepted plaintext-endpoint limitation documented in `validation/us1.md` (FR-030).

### Implementation

- [x] T019 [US1] Implement local profile records and storage in `src/FatStacks.Infrastructure/Configuration/ProfileStore.cs` and `src/FatStacks.Core/Connections/ConnectionProfile.cs`. Preserve “ProfileId GUID”, “unique case-insensitive FriendlyName”, and “ExpectedBookIdentifier GUID” as optional. Store “FormatVersion, Profiles, and LastSuccessfulProfileId” under current-user local application data. Protect secret content with Windows current-user DPAPI and replace settings atomically (FR-001/002/006).

- [x] T020 [US1] Implement EF book setup and explicit grate maintenance in `src/FatStacks.Infrastructure/Connections/DatabaseSetup.cs`. Collect name, currency, and valid Windows time zone; default USD. Use separate transient maintenance credentials. Reject unrelated/incompatible databases and preserve an existing compatible Book on repeated setup. Permit explicit completion when a compatible schema lacks its Book (FR-005/028).

- [x] T021 [US1] Implement `src/FatStacks.Infrastructure/Connections/ConnectionService.cs` and `src/FatStacks.Core/Connections/SchemaCompatibility.cs`. Hardcode expected schema version 1 and compare the stored integer before activation. Fatal version errors leave no active session. Verify expected logical Book identity and require explicit reassociation on mismatch. Keep Test separate from activation (FR-005/032; D-006).

- [x] T022 [US1] Implement SqlClient transport settings and warning results in `src/FatStacks.Infrastructure/Connections/SqlTransport.cs`. Use TLS when available; permit usable plaintext and self-signed/expired-certificate connections with visible non-blocking condition warnings. Preserve authentication/protocol failures; never log secrets (FR-029/030; D-007).

- [x] T023 [US1] Implement `src/FatStacks.Core/Connections/BookSessionCoordinator.cs`: capture connection/book identity per operation, resolve unsaved edits and running writes before switching, cancel old reads, reject old-session results, clear prior UI data, and leave failed switches disconnected. Support save/discard/cancel callbacks without WPF types (FR-003/004).

- [x] T024 [US1] Configure Autofac property injection in `src/FatStacks.Desktop/App.xaml.cs`. Resolve only at composition boundaries, supply required properties before use, own a child scope per active book, and dispose operation contexts and obsolete session resources. Keep WPF updates on the dispatcher (Principles I/V; D-001).

- [x] T025 [US1] Build `src/FatStacks.Desktop/Views/ConnectionWindow.xaml`, `src/FatStacks.Desktop/ViewModels/ConnectionViewModel.cs`, and `src/FatStacks.Desktop/Views/BookSetupWindow.xaml`. Provide profile CRUD, integrated/SQL authentication, Test/Open/Initialize, explicit reassociation, progress/cancel, and non-blocking transport warnings. Show active profile and Book identity in `src/FatStacks.Desktop/MainWindow.xaml` (FR-001–006/030/032).

- [x] T026 [US1] Wire last-successful-profile startup and cancellation in `src/FatStacks.Desktop/ViewModels/StartupViewModel.cs`. Test and failed switches must not replace the remembered ID. Report preference failures independently from a usable connection or committed accounting operation (FR-003/006).

- [ ] T027 [US1] Automate connect/switch/restart/reassociate in `tests/FatStacks.WindowsChecks/ConnectionJourneyTests.cs`. Execute the US1 tests and record SQL/Windows evidence separately in `specs/001-sql-desktop-foundation/validation/us1.md`. Keep unavailable-runner checks marked unverified (SC-001/006).

**Checkpoint:** US1 is a working connection/setup increment. It does not yet provide journal entry editing.

## Phase 4: US2 — Set Up Accounts and Browse the Familiar Register (P1)

**Goal:** Create hierarchical accounts and browse the retained account tree, tabs, register,
search, and details without losing full-history balances.

**Independent test:** Use a synthetic SQL fixture with all five classes, nested/closed accounts,
old openings, equal-date entries, and split lines. Account setup works without journal-editor UI.
Fixture seeding is test-only and does not depend on the US3 procedure implementation.

### Tests

- [x] T028 [P] [US2] Write account/type/calendar tests in `tests/FatStacks.Tests/Accounts/AccountTests.cs` and `tests/FatStacks.Tests/Calendar/BookCalendarTests.cs`. Cover all eleven type mappings, group overrides, stable rename identity, cycles, closure boundaries, daylight-saving transitions, and device-zone independence (FR-007/008/019/024).

- [x] T029 [P] [US2] Write SQL register reference tests in `tests/FatStacks.SqlTests/Register/RegisterTests.cs`. Seed balanced synthetic records directly in a test transaction. Cover older opening balances, description/counter-account case-insensitive search, literal search metacharacters, equal dates, zero-net rows, split details, closed descendants, and aggregate values beyond one-line range (FR-009–012).

### Implementation

- [x] T030 [US2] Implement EF account operations in `src/FatStacks.Infrastructure/Accounts/AccountService.cs` and requests in `src/FatStacks.Core/Accounts/AccountRequests.cs`. Preserve “nvarchar(200), trimmed and nonempty”; disallow colon separators, duplicate siblings, ancestor cycles, and cross-book parents. Keep type fixed, permit group overrides, retain closed history, and reject closure dates invalidating existing lines. Historical edits may keep existing closed references only before closure (FR-007/008).

- [x] T031 [US2] Implement the book calendar and testable clock boundary in `src/FatStacks.Core/Calendar/BookCalendar.cs`. Supply book-local today and the inclusive today-minus-89-days cutoff; keep accounting/bank dates as DateOnly and operational timestamps UTC (FR-019).

- [x] T032 [US2] Implement `database/sprocs/ReadAccountRegister.sql`. Net selected-account lines per entry, calculate full-history running balances before date/search filters, and order by AccountingDate/JournalEntryId. Preserve zero-net rows and return decimal(28,2) monetary aggregates. Keep one current definition (FR-010/011/033; D-004).

- [x] T033 [US2] Add the register procedure call to `src/FatStacks.Infrastructure/Persistence/StoredProcedureRepository.cs`. Implement EF batch balance and detail reads in `src/FatStacks.Infrastructure/Register/RegisterService.cs`. Include every line, closed-account links, and descendant contributions. Map positive net credits to Payment and net debits to Deposit; do not narrow totals (FR-009–012).

- [x] T034 [US2] Build account setup in `src/FatStacks.Desktop/Views/AccountSetupWindow.xaml` and `src/FatStacks.Desktop/ViewModels/AccountSetupViewModel.cs`. Show the type-determined class, parent hierarchy, explicit group override, rename, and close operations. Income and Equity remain reachable under Other (FR-007/008/024).

- [x] T035 [US2] Port the account tree, ordered tabs, register, search, and details into `src/FatStacks.Desktop/MainWindow.xaml` and `src/FatStacks.Desktop/ViewModels/MainWindowViewModel.cs`. Retain P01–P10, P18–P22 from ui-parity.md; show currency and credit/debit tooltips, cancel obsolete searches, and restore selection by identity. Use virtualization and asynchronous reads (FR-009–012).

- [ ] T036 [US2] Automate account creation, register search, closed-account navigation, and refresh in `tests/FatStacks.WindowsChecks/RegisterJourneyTests.cs`. Run the US2 tests and record reference results plus visual comparisons in `specs/001-sql-desktop-foundation/validation/us2.md` (SC-002/003).

- [x] T086 [US2] Fix the Accounts view toggle, preserve the selected account and unsaved draft during filtering and view changes, and sort parent choices by displayed path (M02/M15).
- [x] T087 [US2] Collapse empty connection feedback, alphabetize saved profiles, open a saved profile on double-click, and focus the main register search with Ctrl+F (M05/M09).
- [ ] T088 [US2] Record Windows retest outcomes for M27–M32 in `validation/us2.md` and verify the subsequent fixes in M33–M34.
- [x] T089 [US2] Handle Ctrl+F in the active desktop window before focused controls process it, and add distinct Alt access keys for Connections actions (M32).

**Checkpoint:** US2 can display a correct prepared book and create accounts. Journal-editor actions
become available in US3; disabled actions must not imply an implemented capability.

## Phase 5: US3 — Maintain Balanced Journal Entries (P1)

**Goal:** Create, edit, and physically delete whole balanced entries through the familiar dialogs.

**Independent test:** Enter bank opening 1,000, expense 25, and a split. Edit the expense to 30,
delete it, restart, and compare exact balances. Reject invalid values and stale changes with
no partial writes. Repeated Save while pending sends one request.

### Tests

- [x] T037 [P] [US3] Write financial validation tests in `tests/FatStacks.Tests/Journal/JournalValidationTests.cs`. Cover two positive sides, zero/negative amounts, imbalance, invalid accounts/dates, foreign currency, 99,999,999.99 versus 100,000,000.00, trailing zeros, nonzero excess precision, and totals larger than one line (FR-013–015/019/020).

- [x] T038 [P] [US3] Write procedure and permission tests in `tests/FatStacks.SqlTests/Journal/JournalWriteTests.cs`. Cover exact class reference results, splits, stable IDs, stale header/full-line sets, independent external line changes, literal SQL-like text, create/edit/delete rollback before commit, and runtime success without DDL permissions (FR-015/017/018/028). Use test-controlled SQL failure injection, not a production fault API.

- [x] T039 [P] [US3] Write editor behavior tests in `tests/FatStacks.WindowsChecks/JournalEditorViewModelTests.cs`. Cover field errors, retained drafts, Save busy-state exclusion, Continue date retention, Cancel, and no success for an unconfirmed commit. Test preference-save failure independently from committed accounting (FR-006/016).

### Implementation

- [x] T040 [US3] Implement typed journal requests and boundary validation in `src/FatStacks.Core/Journal/JournalRequests.cs` and `src/FatStacks.Core/Journal/JournalValidation.cs`. Match header/line types and lengths from the foundation tasks. Use decimal and check final values before narrowing parameters; accept value-preserving trailing zeros. Include loaded header/full original-line versions and retain IDs on edits (FR-013–017).

- [x] T041 [US3] Create table-valued parameter definitions in `database/types/JournalEntryLines.sql` and `database/types/JournalEntryLineVersions.sql`. Match final line fields and original line/version sets from the service contract. Deploy types through grate before dependent procedures. Preserve full decimal precision at the service boundary and use typed SQL values (FR-028).

- [x] T042 [US3] Implement ordinary monetary creates/edits in `database/sprocs/SaveJournalEntry.sql`. Use one serializable transaction, validate complete balanced lines, book/account/date rules and loaded versions, preserve line IDs, reset only financially changed line statuses, and lock book currency after first save. Return refreshed versions and reset IDs. Reject security EntryKinds until US5 adds them (FR-014–017/020/023).

- [x] T043 [US3] Implement `database/sprocs/DeleteJournalEntry.sql`. Check the loaded header and complete line set, delete lines before the header in one serializable transaction, and return success only after commit. Use restrictive FKs and physical deletion; do not add soft-delete or retained financial copies (FR-017/018).

- [x] T044 [US3] Add save/delete procedure calls in `src/FatStacks.Infrastructure/Persistence/StoredProcedureRepository.cs` and journal workflows in `src/FatStacks.Core/Journal/JournalService.cs`. Bind every value as a parameter, map conflict/validation/failure results, and keep writes bound to their original session. Refresh successful results without reconstructing identity from row position (FR-003/017/028/029).

- [x] T045 [US3] Implement `src/FatStacks.Desktop/ViewModels/JournalEditorViewModel.cs` and `src/FatStacks.Desktop/Views/JournalEditorWindow.xaml`. Retain account suggestions, split add/remove and Tab behavior, Debit/Credit fields, Ctrl+Enter, Save/Continue/Cancel, busy exclusion, retained drafts, and book-local date defaults. Use field/line errors and stable control IDs (FR-013/016/019; P11–P16).

- [x] T046 [US3] Implement `src/FatStacks.Desktop/Views/DeleteEntryWindow.xaml` and wire journal actions in `src/FatStacks.Desktop/ViewModels/MainWindowViewModel.cs`. Preview date/description/all lines and states with Cancel focused. Restore valid selection after edits/deletes; keep keyboard typing guards (FR-012/018; P10/P11/P17).

- [x] T047 [US3] Automate opening, expense, split, edit, failed save, Continue, and cancelled/confirmed delete in `tests/FatStacks.WindowsChecks/JournalJourneyTests.cs`. Execute service/SQL/UI cases and record exact reference results and rollback evidence in `specs/001-sql-desktop-foundation/validation/us3.md` (SC-003/004/006).

**US3 execution evidence:** [validation/us3.md](validation/us3.md). T037–T047 are complete. The [focused Windows rerun](validation/us3.md#focused-windows-rerun) passed the journal journey. See the [manual closeout](validation/us3.md#manual-acceptance-closeout) for US3 acceptance.

**Checkpoint:** US1–US3 form the first usable monetary-accounting increment. US4 and US5 remain
required for the complete feature.

## Phase 6: US4 — Reconcile Each Account Line (P1)

**Goal:** Change one line's reconciliation status independently while preserving financial values.

**Independent test:** Exercise every pair of Uncleared/Reconciling/Cleared states across a
transfer, then refresh/restart. Check separate rows and balances for repeated selected-account
lines, and ensure financial edits reset only changed lines.

### Tests

- [x] T048 [P] [US4] Superseded by T130 and T133: SQL reconciliation coverage was updated for per-line register behavior; see `validation/us4.md`. The original test scope is retained here for history.

- [x] T049 [P] [US4] Superseded by T129 and T133: per-line rows replace the proposed selected-account Mixed summary; repeated lines are covered by the updated register checks. See `validation/us4.md`.

### Implementation

- [x] T050 [US4] Superseded by T130: the book-scoped EF reconciliation service updates one line and its parent header transactionally, checks both loaded versions, and returns refreshed versions.

- [x] T051 [US4] Superseded by T129 and T132: the register returns individual posting statuses and details show a read-only per-line C marker; no stored or derived Mixed status is needed.

- [x] T052 [US4] Superseded by T131 and T132: the register row has the interactive status control and the lower details pane has read-only status markers. Financial reset explanations remain in the US3 editor flow.

- [x] T053 [US4] Superseded by T133: updated SQL and Windows verification covers per-line status changes, repeated lines, refresh, restart, conflicts, and rollback. See `validation/us4.md`.

**Checkpoint:** Each account line keeps its own durable state; status updates preserve finances.

## Phase 7: US5 — Keep One Currency per Book and Track Basic Securities (P2)

**Goal:** Support distinct book currencies, security definitions, explicit opening holdings,
and same-security internal transfers without a trading engine.

**Independent test:** Open USD/EUR books separately. In USD, open 1.234567 units at 100.00;
transfer 0.234567 units at 20.00. Expect source 1 unit/80.00 and destination 0.234567 units/20.00.
Reject over-transfers and edits/deletes that invalidate a later holding.

### Tests

- [X] T054 [P] [US5] Write currency/quantity boundary tests in `tests/FatStacks.Tests/Securities/SecurityValidationTests.cs` and `tests/FatStacks.SqlTests/Securities/HoldingTests.cs`. Cover USD/EUR/JPY precision, cross-book mismatch, permanent currency lock after deletion, 0–8 quantity scale, fractional units, carrying amounts, over-transfer, backdating, and opening edits/deletes that invalidate later activity (FR-020/024–026).

- [X] T055 [P] [US5] Write metadata/currency-change SQL tests in `tests/FatStacks.SqlTests/Securities/SecuritySetupTests.cs`. Cover unique symbols, required names, precision fixed after use, and currency-change versus first-journal-save atomicity using ordinary EF setup operations (FR-020/025).

### Implementation

- [X] T056 [US5] Implement EF definitions and quantity validation in `src/FatStacks.Infrastructure/Securities/SecurityService.cs` and `src/FatStacks.Core/Securities/SecurityValidation.cs`. Preserve “nvarchar(32), required; UNIQUE(BookId, Symbol)”, “nvarchar(200), required”, “tinyint, CHECK 0 through 8”, and the “9,999,999,999.99999999” maximum magnitude. Keep declared precision fixed after use; retain identity on rename (FR-025).

- [X] T057 [US5] Implement EF book settings in `src/FatStacks.Infrastructure/Books/BookSettingsService.cs`. Check CurrencyLocked and update currency in one serializable transaction; reject unsupported catalogs and post-first-entry currency changes even when all entries were deleted. Expose name/time-zone changes without journal version machinery (FR-019/020).

- [X] T058 [US5] Extend `database/sprocs/SaveJournalEntry.sql` and `database/sprocs/DeleteJournalEntry.sql` for opening and same-security transfer EntryKinds. Validate two-line shapes, Investment/Brokerage holding accounts, Equity opening offset, balanced carrying money, equal/opposite transfer units, and affected old/new holding histories in AccountingDate/JournalEntryId order. Include later entries on edits/deletes. Reject negative positions and stranded zero-unit/nonzero-value positions under the data model rules (FR-025).

- [X] T059 [US5] Implement derived holdings in `src/FatStacks.Infrastructure/Securities/HoldingQuery.cs` and typed opening/transfer workflows in `src/FatStacks.Core/Securities/HoldingService.cs`. Sum by AccountId/SecurityId without a holding table or balance override; return decimal(28,8) units and decimal(28,2) carrying amounts. Route journal procedure execution through `src/FatStacks.Infrastructure/Persistence/StoredProcedureRepository.cs` (FR-024/025).

- [X] T060 [US5] Build `src/FatStacks.Desktop/Views/SecuritySetupWindow.xaml`, `src/FatStacks.Desktop/Views/HoldingEntryWindow.xaml`, `src/FatStacks.Desktop/Views/BookSettingsWindow.xaml`, and their view models under `src/FatStacks.Desktop/ViewModels/`. Display quantity at declared precision, carrying amounts in book currency, and only supported opening/transfer actions. Expose no trades, prices, lots, gains, shorts, or conversion (FR-020/025/026).

- [X] T061 [US5] Automate definition/opening/transfer and currency rejection in `tests/FatStacks.WindowsChecks/SecurityJourneyTests.cs`. Rerun monetary/reconciliation regressions after procedure changes. Record exact unit/value conservation and holding-history rejection results in `specs/001-sql-desktop-foundation/validation/us5.md` (SC-003/007).
  - The owner confirmed the corrected journey passed on Windows. The full local run recorded 291 passed, 0 failed, and 13 skipped. See [US5 validation](validation/us5.md).

**Checkpoint:** All five stories work. Quantities and money retain their separate meaning and precision.

## Phase 8: Cross-Cutting Validation and Release

**Purpose:** Verify the confirmed scope on SQL Server and Windows, then document delivery.
These tasks introduce no new safety subsystem.

- [X] T062 Add diagnostic sentinel tests in `tests/FatStacks.SqlTests/Diagnostics/RedactionTests.cs` and `tests/FatStacks.WindowsChecks/DiagnosticsTests.cs`. Exercise application/SQL/global exception paths and verify passwords, account numbers, financial text, tokens, connection secrets, and SQL parameter values never appear in output. Correct the affected logging paths without adding encrypted logging (FR-029/031).

- [X] T063 [P] Verify SQL-definition `text -merge` behavior in `tests/FatStacks.Tests/Deployment/DefinitionMergeTests.cs` using temporary Git fixtures. Confirm readable diffs and conflicts for non-overlapping edits to one procedure/view. Verify repeatable procedure/view definitions match deployed objects and applied one-time table migrations stay immutable (FR-033).

- [ ] T064 [P] Run the complete P01–P22 matrix and keyboard/high-DPI/focus/accessibility checks on Windows. Store comparisons and per-row results in `specs/001-sql-desktop-foundation/validation/ui-parity.md`. Record reasons and repeatable manual steps for automation gaps; document justified departures and any baseline defects (FR-009/027; SC-002).

- [X] T065 [P] Create the synthetic 100-account/10,000-entry fixture in `tests/FatStacks.SqlTests/Fixtures/RepresentativeBook.cs` and measure selection/search/refresh for 20 runs each on the agreed Windows machine. Record hardware, SQL placement, cache conditions, and each result in `specs/001-sql-desktop-foundation/validation/performance.md`. Require 19/20 within two seconds per operation; retain all required history and behavior (SC-008).

- [X] T066 Run restore, build, analyzers, service tests, SQL tests, and Windows journeys from `specs/001-sql-desktop-foundation/quickstart.md`. Record executed/passed/failed/unverified checks and FR-001–FR-033/SC-001–SC-008 evidence in `specs/001-sql-desktop-foundation/validation/acceptance.md`. Update the source-review disposition and record the constitution self-review (FR-027; Principle III).

- [X] T067 Publish the framework-dependent Windows x64 build with assets, licenses, and grate package using `scripts/Publish-Windows.ps1`. Document desktop-runtime installation, settings location, closed-app file replacement, explicit schema upgrades/version increments, and migration-specific recovery effects in `docs/releases/phase-1.md`. Do not add server provisioning, backup management, or automatic schema recovery (FR-031/032).

- [X] T068 Replace planned commands with verified setup/run guidance in `README.md` and `specs/001-sql-desktop-foundation/quickstart.md`. Record release version, dependency/security review results, remaining validation limits, and final acceptance in `specs/001-sql-desktop-foundation/validation/acceptance.md` and `specs/001-sql-desktop-foundation/decisions-ledger.md`.

Phase 8 evidence is in [acceptance.md](validation/acceptance.md). T064, T066 and T068 retain Windows and acceptance gaps. T067 covers publication and guidance. Interactive package verification remains open under T119.

## Dependencies and Execution Order

```mermaid
graph TD
  Setup[Phase 1: Setup] --> Foundation[Phase 2: Foundation]
  Foundation --> US1[US1: Connections]
  US1 --> US2[US2: Accounts and register]
  US2 --> US3[US3: Journal maintenance]
  US3 --> US4[US4: Reconciliation]
  US3 --> US5[US5: Currency and securities]
  US4 --> Final[Phase 8: Acceptance and release]
  US5 --> Final
```

The graph shows completion order for the application. US2 uses prepared fixtures to test reads
without US3. US3 needs US2 account selection and register refresh. US4 and US5 share journal
procedure/view files; execute their integration changes sequentially even though their separate
test files can be prepared together. Foundation creates the full base schema so US1 deploys a
compatible package without depending on unfinished business workflows.

Within a phase, follow task order except for the parallel groups below. `[P]` test tasks can be
written together after the preceding phase passes. Their implementations still follow the test
contracts. Complete each phase's checkpoint before claiming its story passes. Later phases that
extend a procedure must rerun earlier story tests.

## Parallel Execution Examples

These examples describe optional scheduling. They do not require subagents or extra tooling.

| Phase/story | Tasks that can run together | Prerequisite                                       |
| ----------- | --------------------------- | -------------------------------------------------- |
| Setup       | T005, T006, T007            | Project files and test harnesses exist             |
| US1         | T016, T017, T018            | Foundation passes                                  |
| US2         | T028, T029                  | US1 passes                                         |
| US3         | T037, T038, T039            | US2 passes                                         |
| US4         | T048, T049                  | US3 passes                                         |
| US5         | T054, T055                  | US3 passes; serialize shared edits with US4        |
| Final       | T063, T064, T065            | All stories pass; separate test sessions/databases |

## Implementation Strategy

1. Deliver Setup, Foundation, and US1 as the connection/setup MVP. Validate two-book isolation
   before adding financial workflows. This MVP is not yet a complete accounting application.
2. Add US2 prepared-book browsing, then US3 journal maintenance. This produces the first usable
   monetary-accounting increment. Verify exact reference amounts before adding further workflows.
3. Add US4 reconciliation and US5 required security workflows. Keep securities in scope until
   an explicit requirement change authorizes deferral.
4. Complete cross-cutting checks and release documentation. Keep Windows evidence, SQL behavior,
   synthetic tests, and measured performance distinct. Report unexecuted checks as unverified.

## Requirement Coverage

| Requirement group                                           | Primary phase                                   |
| ----------------------------------------------------------- | ----------------------------------------------- |
| FR-001–006: profiles, session, initialization               | US1                                             |
| FR-007–012: account setup, parity, register/details         | US2                                             |
| FR-013–019: journal validation, atomicity, versions, editor | US3; calendar starts in US2                     |
| FR-020: one book currency and permanent lock                | Foundation, US1 setup, US3 writes, US5 settings |
| FR-021–023: line reconciliation and resets                  | US3 reset behavior; US4 workflow                |
| FR-024–026: separate concepts and basic securities          | Foundation catalogs; US2 account types; US5     |
| FR-027: architecture review and disposition                 | Plan's R01–R14 responses; final acceptance      |
| FR-028: parameterized access and privilege separation       | Foundation, US1, US3, final acceptance          |
| FR-029/030: redaction and non-blocking TLS warnings         | Foundation, US1, final diagnostics tests        |
| FR-031: single-user exclusions                              | Scope rules and final release tasks             |
| FR-032: exact integer schema compatibility                  | Foundation and US1                              |
| FR-033: definitions and deliberate merge resolution         | Foundation and final merge validation           |

## Task Counts and Generation Checks

68 tasks total: 22 shared setup/foundation/release tasks; US1: 12, US2: 9, US3: 11, US4: 6, US5: 8.

Generation review checks task IDs, checkbox format, story labels, paths, dependency order,
and requirement coverage. It does not execute the proposed application or tests.

## Phase 9: Convergence

**Purpose:** Close gaps found by assessing the current implementation against this feature's
specification, plan, tasks, and constitution. This assessment covers all five stories.
US2–US5 remain required even though the first implementation pass stopped at US1.

These tasks reference existing work. If an earlier task closes a gap, verify its result instead
of adding a second implementation. Follow the original dependency order for account, register,
journal, reconciliation, and security work. The two constitution corrections come first.
Use ordinary validation, EF operations, transactions, and SQL constraints where they fit.
Add no new safety subsystem.

- [x] T069 CRITICAL — F01: Validate deserialized profile records in `src/FatStacks.Infrastructure/Configuration/ProfileStore.cs` before reading their fields. A configuration with `Profiles: [null]` currently causes an uncaught NullReferenceException. Return a redacted configuration failure, preserve the file, and prevent accidental replacement. Reset the unreadable state after a successful explicit recovery, including a subsequent missing-file load. Add focused malformed-record and recovery tests in `tests/FatStacks.Tests/Profiles/ProfileTests.cs`. Use ordinary null/shape checks per Constitution IV, FR-001/006, and the corrupt-configuration edge case (contradicts).

- [x] T070 CRITICAL — F02: Prefer TLS in `src/FatStacks.Infrastructure/Connections/SqlTransport.cs` even when the profile permits plaintext fallback. `ConnectionViewModel.Settings` currently selects Encrypt=Optional immediately when that option is checked. Attempt TLS first; allow the required fallback only when encryption is unavailable. Preserve non-blocking self-signed/expired-certificate handling and authentication failures. Add a regression case with fallback permitted and TLS available per Constitution IV, FR-030, plan: TLS warnings, and T022 (contradicts).

- [x] T071 CRITICAL — F03: Complete the absent account operations and setup screen from T028, T030, and T034 in `src/FatStacks.Core/Accounts/`, `src/FatStacks.Infrastructure/Accounts/AccountService.cs`, and the Desktop account setup view/view model. Verify all eleven type mappings, group overrides, stable identity, hierarchy rules, closure boundaries, and retained history with service/SQL tests. Use the existing catalogs and ordinary EF operations per FR-007/008/024 and US2/AC1–5 (missing).

- [ ] T072 CRITICAL — F04: Complete the absent calendar, register read procedure, register service, and account-tree/register/details UI from T028/029/031–036. Implement `BookCalendar`, `database/sprocs/ReadAccountRegister.sql`, `RegisterService`, the procedure binding in `StoredProcedureRepository`, and `MainWindowViewModel`. Verify full-history balances before filtering, book-local dates, Payment/Deposit mapping, deterministic order, closed descendants, complete details, and stable selection. Record reference and Windows results per FR-009–012/019, US2/AC6–10, and plan: register read procedure (missing).

- [x] T073 CRITICAL — F05: Complete the absent monetary journal implementation and tests from T037–047 in `src/FatStacks.Core/Journal/`, `database/types/`, `database/sprocs/SaveJournalEntry.sql`, `database/sprocs/DeleteJournalEntry.sql`, `StoredProcedureRepository`, and the Desktop editor/delete views. Verify boundary precision, balanced atomic writes, complete loaded-version checks, stable line IDs, permanent currency locking, reset statuses, retained drafts, pending-save exclusion, Continue, and confirmed deletion. Keep every procedure call in the shared repository. Use the specified SQL transactions without an uncertain-outcome framework per FR-013–020/023/028/029, US3/AC1–10, and plan: journal save/delete procedures (missing).

- [x] T074 CRITICAL — F06: Superseded by T129–T133. The implemented per-line register and reconciliation flow, plus SQL and Windows evidence, replace the earlier Mixed-summary design. See `validation/us4.md`.

- [x] T075 HIGH — F07: Separate manual Open from incidental profile persistence in `src/FatStacks.Desktop/ViewModels/ConnectionViewModel.cs`. Its current early return after `SaveProfileAsync` prevents opening a usable saved profile when preferences cannot be written. Preserve accurate failure reporting for explicit Save, and report a failed remember/profile write independently from successful activation. Add a view-model regression with a readable profile store whose writes fail; verify active-book usability and the warning per FR-006, US1/AC13, and T026 (partial).

- [ ] T076 HIGH — F08: Complete the US1 behavioral checks omitted from T016/018 and execute T027 on Windows. Cover stable IDs after connection edits, active-profile removal rejection, Test preserving the startup preference, save/discard/cancel outcomes, identity pin retention after reload, and startup cancellation. Run `ConnectionJourneyTests` and `WindowBehaviorTests`, including main-window close with an active book and during startup. Record actual SQL, Windows, DPAPI, keyboard/focus, and close-regression results separately in `specs/001-sql-desktop-foundation/validation/us1.md`. Leave unavailable checks unverified per FR-001–006/032, US1/AC1–13, and SC-001/006 (partial).

- [X] T077 HIGH — F09: Superseded by T146 for the available live endpoint matrix and synthetic plaintext-fallback policy coverage. Trusted TLS, self-signed, and expired-certificate live cases passed; no live endpoint explicitly reporting encryption unsupported was available. See the accepted limitation in `validation/us1.md` per FR-030 and plan: TLS warnings and redacted diagnostics.

- [X] T078 HIGH — F10: Complete the absent book settings, security definitions, derived holdings, opening/transfer workflows, and Desktop screens from T054–061. Implement the planned `Books/`, `Securities/`, and holding-query components. Extend the shared journal procedures and repository bindings, without a separate holding table. Verify declared quantity precision, currency lock after deletion, unit/value conservation, over-transfer rejection, and affected later history on edits/deletes. Run monetary and reconciliation regressions per FR-020/024–026, US5/AC1–6, and plan: currency-change EF transaction and security-history checks (missing).

- [ ] T079 HIGH — F11: Implement the diagnostic sentinel checks from T062 in `tests/FatStacks.SqlTests/Diagnostics/RedactionTests.cs` and `tests/FatStacks.WindowsChecks/DiagnosticsTests.cs`. Exercise application, SQL, and global exception paths. Verify sensitive financial text, passwords, account numbers, tokens, secret-bearing connections, and parameter values are absent from output. Correct only observed logging failures; add no encrypted logging subsystem per FR-029/031 and T062 (missing).

- [ ] T080 HIGH — F12: Execute the P01–P22 parity and accessibility checks from T064 after the required screens exist. Record behavioral results, visual comparisons, keyboard/typing guards, focus, high-DPI layout, and virtualization in `specs/001-sql-desktop-foundation/validation/ui-parity.md`. The current placeholder shell is not evidence of register/editor parity. Document any accepted departures and repeatable manual checks per FR-009/027, SC-002, and T064 (missing).

- [X] T081 HIGH — F13: Complete the feature-wide acceptance report from T066/068 after the dependent work passes. Create `specs/001-sql-desktop-foundation/validation/acceptance.md` with FR-001–FR-033 and SC-001–SC-008 evidence. Execute the documented build, service, SQL, and Windows checks; retain skipped/unavailable results as unverified. Record exact financial references, rollback/conflict results, source-review disposition, and the constitution self-review. The existing US1 report alone does not establish full-feature acceptance per T066/068 and plan: delivery and verification order (missing).

- [ ] T082 MEDIUM — F14: Implement the missing definition-merge checks from T063 in `tests/FatStacks.Tests/Deployment/DefinitionMergeTests.cs`. Use temporary test repositories to verify readable text diffs and deliberate conflicts for non-overlapping edits to one procedure/view. Verify current procedure/view definitions agree with deployed objects and applied one-time table migrations remain immutable. Preserve the existing `text -merge` attributes per FR-033 and T063 (missing).

- [ ] T083 MEDIUM — F15: Create the representative 100-account/10,000-entry fixture and execute the measurements from T065. Record 20 runs each for selection, search, and refresh, with hardware, SQL placement, and cache conditions in `specs/001-sql-desktop-foundation/validation/performance.md`. Check the 19-of-20 two-second target without dropping required history or behavior per SC-008, plan: performance/scale, and T065 (missing).

- [X] T084 MEDIUM — F16: Complete the absent Windows publish script and release guidance from T067/068 in `scripts/Publish-Windows.ps1` and `docs/releases/phase-1.md`. Package the framework-dependent Windows x64 application, assets, licenses, and grate files. Verify the package on Windows and document its version, desktop runtime, settings location, closed-app updates, explicit schema compatibility/maintenance, and migration-specific recovery limits. Update verified README/quickstart guidance per plan: migration, installation, and recovery, FR-031/032, and T067/068 (missing).

- [x] T085 MEDIUM — F17: Refresh the shell's displayed friendly name after the active profile is renamed. `MainWindow.Render` currently reads the immutable name captured when the session opened, while profile Save only updates configuration. Preserve the active connection, profile ID, and logical book identity; update only the displayed profile metadata. Add a Windows/view-model check that renames an active profile, closes Connections, and verifies the new name without reconnecting per FR-001/003, US1/AC6/10/11, and T025 (partial).

## Phase 10: Convergence

- [x] T090 [US2] F18. Record the approved five-tab sidebar in the spec, accounting model, data model, parity baseline, and validation steps. Preserve stored display groups and document the Loans Payable and Other routing. Retest the revised M06 under T094 (FR-007/009/024, US2/AC3–5, T035/P03–P04).
- [x] T091 [US2] CRITICAL — F19 (contradicts). Use the desktop app's existing .NET `Trace.TraceError` pattern for handled failures.
  - Cover account load and save, register refresh and search, and entry detail load.
  - Include a fixed operation name and a safe error category in each event. Keep the existing UI messages. Omit events for routine cancellation.
  - Verify that failure events reach a trace listener. Check that the events contain no raw exception text, search terms, financial data, credentials, or connection strings.
  - Defer the persistent rolling log file to Phase 2.
  - References — Constitution V, FR-029, and the plan's redacted diagnostics decision.
- [x] T092 [US2] HIGH — F20 (partial). Update search in `database/sprocs/ReadAccountRegister.sql`.
  - Match the search term against the description or each counter-account path separately. Keep the joined names for display.
  - Add a SQL regression test for a term that spans two joined names. Verify that this term does not match across names.
  - Verify that literal search matching and full-history balances still work.
  - References — FR-011, US2/AC7, P08, T029, and T032.
- [x] T093 [US2] HIGH — F21 (partial). Preserve transaction selection by stable entry ID during overlapping refreshes in `MainWindowViewModel.cs`.
  - Add a regression test with a delayed read. Select an entry and start two overlapping refreshes.
  - Verify that the latest result restores the selection if the entry still exists.
  - Verify that changing the account or book does not restore an obsolete selection.
  - References — FR-012, US2/AC10, P10, T035, and T072.
- [ ] T094 [US2] HIGH — F22 (partial). Complete US2 validation on Windows.
  - Update `validation/us2.md` with the checked outcomes for M33 and M34. Keep the M32 failure in the test history.
  - Use the Windows UI with a populated synthetic book. Check register search, closed-account links, and refresh.
  - Record the manual results for M21 through M26 when journal entry creation is available.
  - Run the revised M06. Record the outstanding US2 comparisons for appearance, keyboard operation, scaling, and accessibility in the parity evidence. Record approved departures there where applicable.
  - Automate keyboard regression checks on Windows where practical. Record repeatable manual steps for the remaining checks.
  - References — Constitution III, SC-002, SC-003, T036, T072, and T088.
- [x] T095 [US2] MEDIUM — F23 (partial). Complete the register performance checks from T065 and T083.
  - Use the shared fixture with 100 accounts and 10,000 entries on the agreed Windows machine.
  - Measure 20 runs for each operation. Measure account selection, search, and refresh.
  - Record the hardware and SQL Server placement in `validation/performance.md`. For each operation, record how many runs finish within two seconds.
  - References — SC-008 and the plan's performance validation.

## Phase 11: Convergence

- [x] T096 [US2] HIGH - F24 (partial). Preserve the selected account when Reload finds it in a different sidebar tab after a display-group change. Select the destination tab and restore the selected transaction if it still appears in the register. Add a regression that moves the selected account between tabs and verifies both stable IDs after refresh. Follow FR-007, FR-012, US2/AC5, US2/AC10, P10, and T035.
- [ ] T097 [US2] HIGH - F25 (partial). Reconcile the remaining Windows evidence under T036, T072, and T094. Record the revised M06 pass and link the successful benchmark run in `validation/us2.md`. Record results for the populated-book Windows register automation and outstanding visual, keyboard, scaling, and accessibility comparisons. Record M21 through M26 when journal entry creation is available. Keep the deferred checks visible until they run. Follow Constitution III, SC-002, and SC-003.

## Phase 12: US3 desktop follow-up

- [x] T098 [US3] Correct journal-editor keyboard navigation in `src/FatStacks.Desktop/Views/JournalEditorWindow.xaml`, its code-behind, and the account picker as needed. Tab from Description must focus the first posting account input, then traverse Account, Debit, Credit by row; Shift+Tab must reverse the order. Keep add/remove posting and save actions keyboard accessible, preserve suggestion acceptance and Tab-to-add behavior, and skip noninteractive layout/error areas. Add Windows focus-navigation regressions in `tests/FatStacks.WindowsChecks/JournalEditorViewModelTests.cs` and record an interactive Windows keyboard pass in `validation/us3.md`. Follow FR-013, US3 keyboard acceptance, and P13–P15.

T098 is complete. The manual record includes keyboard entry and long-split navigation. See [J02 and J08](validation/manual-us3.md).

- [x] T099 [US3] Add journal date shortcuts for both accounting and bank posting inputs: `-` previous day, `+` next day, and `T`/`t` current book-local today. Use current displayed dates, anchor empty fields at book-local today, preserve the other date, and handle invalid text/date limits without crashing. Inject the book calendar, add portable calendar-boundary/time-zone tests and a Windows text-input regression, and record Windows execution as pending in `validation/us3.md`.

- [x] T100 [US3] Include Payee in `ReadAccountRegister` and its repository/model mapping. Display payee followed by optional italic description in the dense register and selected-entry summary; show either field independently without empty separators, and expose full text through tooltips/accessibility. Add portable presentation, SQL result-mapping/balance, and Windows template regressions; record Windows execution as pending and document deployment of the updated read procedure for existing books.

- [x] T101 [US3] Add account-Type name-prefix selection in the Accounts dialog, return journal Continue focus to Date after confirmed success while retaining the saved date, select all posting-account text on focus, and format exact monetary inputs to two decimal places on focus loss without hiding invalid precision. Add portable formatting cases and Windows prefix/focus/Continue/amount regressions. Record Windows execution separately in `validation/us3.md`.

## Phase 13: Convergence

**Scope:** US3 only, including its shared account-selection, register-display, diagnostic, and Windows-validation obligations. This assessment covers T037–T047, T073, T098–T101, and the US3 portions of shared tasks. It does not add US4 reconciliation controls, US5 security workflows, or feature-wide release work. Assess the resulting behavior when these tasks overlap earlier open tasks; do not create a second implementation.

- [x] T102 [US3] CRITICAL — F26. Reject monetary precision loss before converting journal draft text to decimal in `src/FatStacks.Desktop/ViewModels/JournalEditorViewModel.cs`. `Request()` currently calls `decimal.TryParse` directly, although `FormatAmount()` already recognizes that parsing can round long fractional input. A debit of `1.000000000000000000000000000001` can become 1 before Core validation and balance against a credit of 1. Apply exact-input validation on every Save/Continue path, preserve the original draft and field/line error, and dispatch no write for nonzero excess precision. Continue accepting value-preserving trailing zeros and supported culture-specific separators. Reuse a focused parsing/precision check rather than introducing a money type or another persistence framework. Add editor-to-service regression coverage that proves both amounts and dispatch counts, including direct Save without prior focus loss and the existing two-decimal formatting path. Follow Constitution VI and monetary precision constraints, FR-014, SC-007, US3/AC2/AC11, and T037/T040/T045/T101 (contradicts).

- [x] T103 [US3] CRITICAL — F27. Complete redacted diagnostic coverage for journal operations that fail outside the already traced SQL save/delete calls. Inspect `src/FatStacks.Core/Journal/JournalService.cs`, `src/FatStacks.Desktop/ViewModels/MainWindowViewModel.cs` (`LoadSelectedEntryAsync`), `src/FatStacks.Desktop/ViewModels/JournalEditorViewModel.cs`, and `src/FatStacks.Desktop/Views/DeleteEntryWindow.xaml.cs`. The current catch paths can return failure or show a message without recording the operation. Use the existing .NET trace convention with fixed operation names and safe failure categories. Keep Core independent of Desktop/Infrastructure types, omit routine cancellation events, and avoid duplicate reporting of a failure already traced by the repository. Add focused listener/sentinel tests for journal load, account reads before write dispatch, and handled editor/delete failures. Verify that exception text, financial text, credentials, connection strings, and parameters are absent. Cover only the US3 portion of T062/T079; add no logging framework or persistent-log subsystem. Follow Constitution V, FR-029, plan: redacted diagnostics, and T044/T045/T046 (partial).

- [x] T104 [US3] HIGH — F28. Make posting-account eligibility consistent across the journal picker, application validation, and SQL boundary in `src/FatStacks.Desktop/ViewModels/JournalEditorViewModel.cs`, `src/FatStacks.Desktop/Views/AccountComboBox.cs`, `src/FatStacks.Core/Journal/JournalValidation.cs`, and the journal service as needed. The editor builds every row's suggestions from all accounts, including closed accounts, and Core currently passes `line.LineId is not null` as the existing-reference check without checking the loaded account for that line. Exclude closed accounts from new-reference selection, retain an existing closed reference only on its original line/account before closure, and refresh eligibility when the accounting date changes. Preserve closed historical labels and the SQL procedure's authoritative validation/version checks. Return field/line feedback that distinguishes an unknown account, a date before opening, and an ineligible closed reference. Add regressions for new lines, retained historical references, an existing line reassigned to a different closed account, and date changes; verify rejected requests leave SQL data unchanged. Follow FR-008/013/019, US3/AC2, T040/T042/T045, and plan: account date rules (partial).

- [x] T105 [US3] HIGH — F29. Complete the remaining US3 Windows execution and evidence from T047/T073/T098 and the Windows portions of T099–T101. Run `JournalJourneyTests`, `JournalEditorViewModelTests`, the journal/register-summary/close-shortcut cases in `WindowBehaviorTests`, and the type-prefix case in `AccountSetupWindowTests` on an interactive Windows runner with isolated SQL fixtures. Verify opening, expense, split, edit, failed/conflicting and unconfirmed saves, pending-save exclusion, Continue date retention/focus, date shortcuts, account replacement search, amount formatting, cancelled/confirmed deletion, restart, selection restoration, and payee/italic-description rendering. Fix observed failures and rerun the relevant portable/SQL regressions after implementation changes. Record exact financial results and target-run outcomes in `specs/001-sql-desktop-foundation/validation/us3.md`; record the US3-affected P07, P10–P17, and P22 visual, keyboard, focus, accessibility, long-split, and high-DPI evidence in `validation/ui-parity.md`, with reasons and repeatable steps for automation gaps. Reconcile overlapping task completion only when supported by those results; keep unavailable checks unverified. Follow SC-002/003/004/006, US3/AC1–AC12, FR-009/012/013/016/018/019/023, and plan: Windows acceptance evidence (partial).

- [x] T106 [US3] MEDIUM — F30. Explain financial-edit reconciliation resets using visible account/line context in `src/FatStacks.Desktop/ViewModels/JournalEditorViewModel.cs` and `src/FatStacks.Desktop/ViewModels/MainWindowViewModel.cs`. Current notices join `ResetLineIds` into a string, but those database line IDs are not otherwise visible in the editor. Map returned IDs to the saved line orders and displayed account paths so the owner can identify which lines became Uncleared. Preserve unchanged statuses, stable identities, and the existing SQL reset rules; add no US4 status-editing controls. Add presentation regressions for one reset line, multiple resets, unchanged lines, and Save/Continue notices, then include the rendered result in US3 Windows evidence. Follow FR-023, T042/T045/T073, and plan: financial edit status resets (partial).

**Phase 13 execution status:** T102–T104 have portable and SQL regression evidence. T106
has portable presentation tests and a recorded revised J06 pass. The
[US3 acceptance closeout](validation/us3.md#manual-acceptance-closeout) records the evidence
for T073 and T105.

## Phase 14: Convergence

**Scope:** US3 only. Current code assessment found no additional implementation remediation beyond completing the outstanding Windows acceptance obligations. This task consolidates the remaining evidence from T047/T073/T098/T105/T106; it does not request another implementation of their completed behavior.

- [x] T107 [US3] HIGH — F31 (partial). Complete the remaining acceptance checks on the Windows target platform.
  - Use an interactive Windows runner with the .NET 10 desktop runtime. Use isolated SQL test fixtures with synthetic data.
  - Run the US3 automated tests and manual checks in `specs/001-sql-desktop-foundation/validation/ui-parity.md`. Include all the checks below.
  - Check journal creation, editing, and deletion. Check failed saves, saves with conflicts, and saves whose outcome is unconfirmed. Check the guards that apply while a write is pending.
  - Check that keyboard input reaches the correct control. Check account replacement, the date and focus after Continue, date shortcuts, and amount formatting.
  - Check that the register displays the payee and uses italic text for the description. Check refresh, selection, and restart behavior.
  - Check the reset notices that are already implemented. Make sure each notice identifies the affected line by its order and account path.
  - Record the runner versions, actual test totals, exact financial results, observed failures, and their resolutions in `validation/us3.md`.
  - Record evidence for P07, P10–P17, and P22 in `validation/ui-parity.md`. Include appearance, focus, accessibility, long splits, and high-DPI display checks.
  - Correct observed failures. Run the affected checks again. If code changes, also run the relevant portable and SQL regression tests again.
  - Update the overlapping completion claims for T047, T073, T098, T105, and T106 only when these results support the updates.
  - Do not use the existing cross-build, 99 portable test passes, or 13 real SQL test passes as proof of Windows acceptance. Keep checks that cannot run marked as unverified.
  - Follow SC-002/003/004/006, US3/AC1–AC12, and FR-009/012/013/016/018/019/023. Also follow the FR-023 reset presentation requirement under T106 and the plan's Windows acceptance evidence requirement.

## Phase 15: Convergence

**Assessment:** Review the current implementation against all five stories. The new editor
criteria come from `spec.md`. Apply the detailed presentation rules in
[the desktop UI contract](contracts/desktop-ui.md#entry-editor-and-delete) to T109–T112 and T116.
Use `mockups/journal.html` as a visual reference for those criteria, not as a source of additional requirements.

**Execution:** Complete each remaining obligation once. The tasks below reference earlier
open tasks where the work overlaps. Preserve completed behavior and recorded test results.
Earlier task checkboxes do not establish that the current requirements are satisfied.

**Order:** T109 establishes the row layout used by T110–T112. Complete those editor changes
before T116 verifies them. T130 completes the applicable reconciliation implementation
previously tracked by T108. T134's Windows security-quantity reset verification is recorded in
`validation/us4.md`. Complete T115–T119 as their required implementations become available. Finish the
acceptance report in T117 after the relevant verification and package checks.

**US3 execution status:** T109–T112 are implemented. The owner closed the US3 manual
test pass using the recorded Windows results and observations. See the
[US3 acceptance closeout](validation/us3.md#manual-acceptance-closeout) for T107 and the US3
portion of T116. The manual guide identifies checks without individual results.

- [x] T108 [US4] CRITICAL — F32. Superseded by T129–T133, which implement and verify the current per-line design. The old Mixed-summary and editable-details requirements above were replaced; see `validation/us4.md`.

- [x] T109 [US3] HIGH — F33. Add numbered posting rows and row tracking per FR-013, US3/AC3, and T045 (missing).
  - Update `src/FatStacks.Desktop/Views/JournalEditorWindow.xaml` and `src/FatStacks.Desktop/ViewModels/JournalEditorViewModel.cs`.
  - Show a 1-based line number before Account. Update the displayed sequence after a row is added or removed.
  - Apply a continuous `#F0F8FC` stripe to even-numbered posting rows. Apply a full-row `#DDEBFA` band when the row is hovered or contains keyboard focus.
  - Keep posting text inputs white (`#FFFFFF`) in both states.
  - Keep six columns in this order: line number, Account, C, Debit, Credit, and Remove (`×`). Center the Debit and Credit headings.
  - Keep the read-only C column between Account and Debit. Preserve blank, R, and checkmark markers with full status names in tooltips and accessibility text.
  - Preserve right-aligned amounts and clearing of the opposite amount when nonempty text is entered.
  - Preserve stable control identities and account suggestions. Keep Tab and Shift+Tab in the specified order without stopping on row numbers or status markers.
  - Verify numbering after row changes and keyboard navigation through a long split in `tests/FatStacks.WindowsChecks/JournalEditorViewModelTests.cs`.

- [x] T110 [US3] HIGH — F34. Replace the single balance summary with an aligned totals footing per FR-015/020 and US3/AC4 (partial).
  - Update `src/FatStacks.Desktop/Views/JournalEditorWindow.xaml` and `src/FatStacks.Desktop/ViewModels/JournalEditorViewModel.cs` after T109.
  - Place the footing directly below the posting rows with a top rule. Share column alignment and scrollbar-gutter space across the header, posting rows, and footing. Keep them aligned with and without a vertical scrollbar.
  - Place a semi-bold `Totals:` label in the Account column of the footing. Use `#23384E` for the label.
  - Follow the label with muted `Balanced` text when the totals are equal.
  - When totals differ, show `Credits short by <difference>` or `Debits short by <difference>` in red (`#B42318`).
  - When any amount text is invalid, show muted `Enter valid amounts to check the balance.` text. Hide both numeric totals in this state.
  - Preserve the invalid amount text for correction.
  - When amount text is valid, show only formatted numeric totals beneath Debit and Credit. Omit currency codes and repeated column labels.
  - Align each total with the right text edge of its amount inputs above.
  - Color only the over-side total red (`#B42318`) when totals differ. Clear that emphasis when balance is restored.
  - Keep the book currency visible beside the editor heading. Expose complete debit, credit, and balance status text to assistive technology.
  - Update totals as the draft changes. Keep Save and Continue disabled while totals differ and while a save is pending.
  - Preserve validation before write dispatch, exact monetary precision, and retained drafts on failure.
  - Add behavior checks for balanced, debit-short, credit-short, and invalid-text drafts. Add Windows checks for alignment with short and scrolling splits.

- [x] T111 [US3] HIGH — F35. Add field error cues that clear during correction per FR-013–015, US3/AC5, and T039/T045 (partial).
  - Update `src/FatStacks.Desktop/ViewModels/JournalEditorViewModel.cs`, `src/FatStacks.Desktop/Views/JournalEditorWindow.xaml`, and `src/FatStacks.Desktop/Views/AccountComboBox.cs` as needed.
  - Map each posting validation error to its affected input. Include invalid amount text and account-selection errors.
  - Give invalid inputs a 2px red (`#B42318`) border. Expose the invalid state and error message through accessibility and a tooltip.
  - Mark each affected line number with a compact, solid red (`#B42318`) pill badge and white text. Keep the number readable so color is not the only error cue.
  - Recheck the affected validation when input changes. Immediately remove each resolved error from the error list and its visual markers.
  - Immediately clear resolved errors for both accounting-date and bank-posting-date inputs when the user corrects them. Clear their associated inline markers as well.
  - Clear a balance error when the draft balances. Keep unresolved errors on other fields and rows visible.
  - Keep errors attached to the correct rows after a split line is added or removed. Preserve invalid draft text and reject invalid writes.
  - Reuse the existing validation rules without moving business rules into WPF or duplicating persistence validation.
  - Add regressions for malformed amounts, excess precision, range errors, invalid accounts, and balance correction. Include correction of both date fields, multiple simultaneous errors, and row removal.
  - Verify the tooltip, accessible state, border, and badge on Windows. Do not treat a successful cross-build as proof of accessibility.

- [x] T112 [US3] HIGH — F36. Mark lines affected by reconciliation resets per FR-023, US3/AC11, and T106 (partial).
  - Update `src/FatStacks.Desktop/ViewModels/JournalEditorViewModel.cs` and `src/FatStacks.Desktop/Views/JournalEditorWindow.xaml` after T109.
  - Use the existing reset comparison to display each affected line number in bold amber (`#A16207`). Cover account or monetary changes to Cleared and Reconciling lines.
  - Keep the yellow warning before Save and its line names. Update both cues as edits change.
  - Remove both cues for a line when its original values are restored. Leave unchanged lines unmarked.
  - Keep the red error badge identifiable when the same row also has a reset warning. Retain the reset explanation in the warning text.
  - Preserve the implemented dismissible register confirmation after Save and the reset result in the editor after Continue.
  - Preserve the existing SQL reset rules and unchanged line statuses. Add no status-editing control to the editor's C column.
  - Add regressions for account changes, amount changes, multiple affected lines, and restoration of original values. Verify the rendered cues under T116.

- [X] T113 [US5] HIGH — F37. Complete the remaining book settings and security workflows per FR-019/020/024–026, US5/AC1–AC6, and T054–T061/T078 (missing).
  - Implement the planned services in `src/FatStacks.Infrastructure/Books/`, `src/FatStacks.Infrastructure/Securities/`, and `src/FatStacks.Core/Securities/`.
  - Complete the Desktop settings, security-definition, and holding-entry views specified in T060.
  - Preserve supported currencies and the permanent currency lock after the first entry, including after all entries are deleted.
  - Use the planned serializable EF transaction for currency changes. Verify a currency change racing the first journal save.
  - Preserve the security metadata limits and declared quantity precision in T054–T056. Keep quantities separate from monetary carrying amounts.
  - Extend the shared journal procedures for balanced opening holdings and same-security transfers. Keep every procedure call in `StoredProcedureRepository`.
  - Derive holdings from journal movements without a separate holding table or balance override.
  - Check affected old and new holding histories, including later entries, after backdated changes, edits, and deletes.
  - Reject over-transfers, negative positions, and stranded value with zero units. Preserve total transferred units and carrying amounts.
  - Complete the reference, SQL, and Windows tests from T054–T061. Rerun monetary and reconciliation regressions after procedure changes.
  - Keep trades, pricing, lots, gains, short positions, and conversion outside the interface. Do not label carrying amounts as market values.

- [X] T114 HIGH — F38. Superseded by T146: the available dedicated transport verification and the plaintext endpoint limitation are recorded in `validation/us1.md` per FR-030 and plan: TLS warnings.
  - Run the existing matrix in `tests/FatStacks.SqlTests/Connections/TransportTests.cs` against trusted-TLS, plaintext, self-signed, and expired-certificate fixtures.
  - Retain the implemented fixture checks and encryption assertions. Do not recreate the earlier, weaker matrix.
  - Verify automatic fallback from certificate checking, visible non-blocking warnings, and preserved authentication or protocol failures.
  - Record each fixture and result separately in `specs/001-sql-desktop-foundation/validation/us1.md`. Leave unavailable fixtures unverified.
  - Correct observed failures and rerun the affected cases. Do not add confirmation prompts for the allowed transport conditions.

- [ ] T115 HIGH — F39. Complete diagnostic test coverage per FR-029/031, plan: redacted diagnostics, and T062/T079 (partial).
  - Retain the existing journal diagnostic tests. Add the remaining application, SQL command, and global exception cases in `tests/FatStacks.SqlTests/Diagnostics/RedactionTests.cs` and `tests/FatStacks.WindowsChecks/DiagnosticsTests.cs`.
  - Use synthetic sentinel values for financial text, passwords, account numbers, tokens, connection secrets, and SQL parameters.
  - Verify that none of those values appears in diagnostic or exception output. Verify that failures still identify the operation or a safe error category.
  - Correct only observed failures in the existing diagnostic paths. Add no encrypted logging subsystem or new logging framework.
  - Record executed and unverified checks separately in the acceptance evidence.

- [x] T116 HIGH — F40. Complete Windows acceptance for the revised interface and remaining journeys per SC-001–SC-006, FR-009/013/015/018/023, and T027/T036/T047/T064/T076/T080/T094/T097/T107 (partial).
  - Run the affected Windows checks after T109–T112. Use an interactive Windows runner and isolated synthetic SQL data.
  - Verify numbered rows, stripes on even-numbered rows, hover and focus bands, and the six-column layout.
  - Verify the contract colors, semi-bold totals label, white text on red error badges, and bold amber reset markers.
  - Verify that totals align with the right text edges of their inputs, including when the scrollbar appears.
  - Verify short-side messages and muted balanced or invalid-amount messages. Verify that invalid amount text hides both numeric totals.
  - Verify that correcting posting fields, either date field, or the entry balance immediately clears the resolved errors and their inline markers.
  - Check short and long splits with and without scrollbars. Check keyboard navigation, visible focus, screen-reader output, and high-DPI layouts.
  - Verify the amber reset markers, warning reversion, dismissible register confirmation, and Continue result.
  - Retain the existing delete preview implementation. Verify its gray summary card, wrapping payee and italic description, conditional separator, and Account/C/Debit/Credit columns.
  - Verify blank/R/checkmark status markers with full status names in tooltips and accessibility text. Verify no currency column or extra posting heading appears.
  - Verify the red Delete button, initial Cancel focus, safe default, cancelled deletion, and complete confirmed deletion.
  - Complete outstanding connection and register checks from T076/T094/T097. Complete the remaining journal checks from T107, including pending-write protections and retained failures.
  - Reconcile the recorded J01–J07 passes with the remaining J08 checks in `validation/manual-us3.md`. Do not discard earlier passes or claim that they verify the new editor changes.
  - Record results in `validation/us1.md`, `validation/us2.md`, `validation/us3.md`, and `validation/ui-parity.md` under this feature directory.
  - Record exact reference results, runner details, and observed failures. Fix failures and rerun affected checks.
  - Provide repeatable manual steps and reasons where automation is impractical. Keep unavailable checks unverified.
  - Complete the remaining feature-wide parity rows after the US4 and US5 interfaces exist. Update overlapping completion claims only when the evidence supports them.

- [X] T117 HIGH — F41. Complete the feature acceptance report per FR-001–FR-033, SC-001–SC-008, plan: delivery and verification order, and T066/T068/T081 (missing).
  - Create `specs/001-sql-desktop-foundation/validation/acceptance.md` after the dependent implementation and verification tasks.
  - Map every functional requirement, success criterion, and story acceptance criterion to its result or an explicit unverified status.
  - Record exact financial references, rollback and conflict results, source-review disposition, and the constitution self-review.
  - Run the required restore, build, formatting, analyzer, service, SQL, and Windows checks on compatible runners.
  - Distinguish static review, synthetic tests, real SQL results, Windows execution, and target-environment measurements.
  - Reuse the recorded SC-008 performance pass unless a relevant change requires new measurements. Do not recreate completed work from T065/T083/T095.
  - Reconcile earlier task completion claims with the final evidence. Preserve unavailable checks as unverified and record remaining release limits.

- [ ] T118 MEDIUM — F42. Complete SQL-definition merge verification per FR-033, plan: SQL definition merge attributes, and T063/T082 (missing).
  - Add `tests/FatStacks.Tests/Deployment/DefinitionMergeTests.cs` using temporary test repositories.
  - Verify readable text diffs and deliberate conflicts when two branches change one procedure or view, including non-overlapping edits.
  - Preserve the existing `text -merge` attributes. Verify that current repeatable definitions agree with deployed objects.
  - Verify that applied one-time table migrations remain immutable. Do not add separate table-definition copies.
  - Record the executed checks and any unresolved failures.

- [X] T119 MEDIUM — F43. Complete Windows packaging and release guidance per FR-031/032, plan: migration, installation, and recovery, and T067/T068/T084 (missing).
  - Create `scripts/Publish-Windows.ps1` and `docs/releases/phase-1.md`.
  - Package the framework-dependent Windows x64 application with required assets, licenses, and grate files.
  - Verify the package on Windows. Record the application version and required .NET desktop runtime.
  - Document settings location, installation, and updates while the app is closed. Document explicit schema maintenance and version compatibility.
  - State migration-specific recovery limits. Do not imply that replacing an executable reverses a schema change.
  - Update README and quickstart instructions with verified commands. Add no backup, encryption, or key-management subsystem.

## Phase 16: Convergence

- [X] T120 [US3] HIGH — F44. Revalidate date-dependent service errors in `JournalEditorViewModel.cs` per US3/AC5, FR-013/019, and T104/T111 (partial). Cover an account whose opening date changed after the editor loaded. When the service rejects the old date, retain the draft. Correcting the date must clear the resolved account error and its row badge immediately. Keep unrelated errors visible and use current account eligibility for the retry.

- [X] T121 [US3] HIGH — F45. Associate monetary validation with the affected Debit or Credit input in `JournalValidation.cs` and `JournalEditorViewModel.cs` per US3/AC2/AC5, FR-013/014, and T111 (partial). Cover balanced rows with an out-of-range debit and matching credit on different rows. Verify that each offending input and line number shows the error, each valid opposite input stays clear, and correction removes the resolved feedback. Preserve line-level feedback when the row as a whole is invalid.

- [X] T122 [US3] HIGH — F46. Report a stale register selection when `MainWindowViewModel.LoadSelectedEntryAsync` finds that the requested entry has disappeared per US3/AC10, FR-017, SC-004, and T046 (partial). Cover Edit and Delete after an external deletion. Show an actionable refresh message for the active book and dispatch no write. Preserve ordinary cancellation and the behavior when no entry is selected.

- [X] T123 [US3] MEDIUM — F47. Reject a null entry kind in `database/sprocs/SaveJournalEntry.sql` per T042 and the plan decision to validate the complete monetary entry within the save transaction (partial). Add a SQL integration case that passes a null kind with otherwise valid lines. Verify validation failure, an empty journal, and an unchanged currency lock on a fresh book.

## Phase 17: Convergence

- [X] T124 [US3] HIGH — F48. Replace the read-only C text in JournalEditorWindow.xaml with a focusable three-state control bound to each draft line. Use the white blank, amber R, and green checkmark with full status names for tooltips and accessibility. Support click and Space to cycle, R and C to toggle, and U to clear. Disable C during a pending save. Update the Windows editor tests to verify these actions and forward and reverse Tab through Account, C, Debit, and Credit across rows. Follow the current editor requirement where T108 describes a read-only column, per US3/AC3/AC8 and FR-013/016/021 (contradicts).
- [X] T125 [US3] HIGH — F49. Carry each line's chosen status from JournalEditorViewModel through JournalValidation and SaveJournalEntry.sql. Default new lines to Uncleared and preserve their chosen status through account and amount edits. Save explicit status changes with the journal transaction. Retain version checks and the financial reset rule for saved lines. Verify with service and SQL tests that create and edit round-trip distinct statuses, status-only changes preserve money and produce no reset notice, and stale writes commit nothing per US3/AC3/AC9/AC10, FR-013/015/017/021/023, and T040/T042 (contradicts).
- [X] T126 [US3] HIGH — F50. Show the effective Uncleared marker, tooltip, and accessible name when a saved reconciled line's financial edit triggers a reset in JournalEditorViewModel. Restore its saved status when the original financial values return. Verify both transitions for Cleared and Reconciling alongside the amber line number and warning. Verify that another line retains its status and that editing a new line produces no reset warning per US3/AC11 and FR-023 (partial).

## Phase 18: Convergence

- [X] T127 [US3] HIGH — F51. Show a visible red error notice in the journal editor when saving an explicit status change returns a conflict or an unconfirmed result. Bind the notice to the save outcome in JournalEditorViewModel.cs and JournalEditorWindow.xaml. Preserve the draft and actionable message. Verify both failure paths and ensure a later successful Continue clears the error styling per FR-016/017/021 and US3/AC9–AC10 (partial).
- [X] T128 [US3] HIGH — F52. Run the focused Windows editor checks for reconciliation input, forward and reverse tab order, accessible status names, pending-save disablement, financial reset presentation, and the T127 failure notice. Record the executed cases, results, and any focused reruns in validation/us3.md per SC-002, US3/AC3/AC8/AC10/AC11, T124–T127, and the plan’s Windows verification decision (partial).

## Phase 19: Convergence

Use T129–T133 for the first US4 implementation. They carry forward the applicable work from T048–T053, T074, and T108. Their per-line register and read-only lower details supersede the older Mixed-summary and editable-details instructions. Retain the interactive journal editor delivered by T124–T128. T134 depends on the US5 security-entry path.

- [X] T129 [US4] CRITICAL — F53. Return one register row per selected-account posting from ReadAccountRegister.sql. Carry the entry ID, line ID, loaded versions, and individual status through RegisterModels.cs and RegisterService.cs. Calculate each movement and full-history running balance in deterministic posting order before applying date and search filters. Preserve counter-account search, current balance, and entry-level Edit/Delete. Restore the selected line by identity across refresh, including repeated lines in one account. Replace Mixed-summary expectations in register tests per FR-009–012/022, US4/AC3, and T049/T051 (contradicts).
- [X] T130 [US4] CRITICAL — F54. Implement the Core contract, book-scoped EF reconciliation service, and composition wiring from T048/T050/T108. Update exactly the selected line’s status and touch its parent header in one transaction using both loaded versions. Commit before reporting success and return refreshed versions. Verify conflict rollback and isolation from financial fields per FR-017/021, US4/AC2/AC4, and the plan’s EF reconciliation transaction (missing).
- [X] T131 [US4] CRITICAL — F55. Bind the upper register C control to the selected posting and its versioned update. Click or focused Space cycles states. R and C toggle their respective states and U sets Uncleared on the selected row. Up/Down selects adjacent postings, refreshes lower details, and keeps the selection visible. Preserve text-input shortcuts. Show the neutral white blank, amber R, and green checkmark with accessible names and tooltips. On stale or unconfirmed updates retain the prior displayed state and show an actionable red notice. A status-only change produces no financial reset notice per FR-017/021/022 and US4/AC1–AC4 (missing).
- [X] T132 [US4] HIGH — F56. Replace the lower details grid’s full-word Status column in MainWindow.xaml with a compact read-only C column between Account and Debit. Use the same three markers, colors, full accessible names, and tooltips as the upper control. Refresh all posting details after a confirmed change per FR-009/022 and US4/AC3 (partial).
- [X] T133 [US4] HIGH — F57. Update the T048/T049/T053 verification cases for individual register lines. Exercise all six distinct ordered state pairs on a two-account transfer through refresh and restart. Cover repeated lines in one account with separate balances and stable selection, keyboard and mouse actions, lower-detail accessibility, status-only edits, stale line/header versions, concurrent journal edits, and rollback. Run the SQL and Windows journeys and record outcomes in validation/us4.md per SC-005, FR-017/021–023, and US4/AC1–AC5 (missing).
- [x] T134 [US4] HIGH — F58. Verify that editing a saved security quantity resets only the affected line to Uncleared, preserves unaffected statuses, and persists after reload using the holding editor. SQL and interactive Windows results are recorded in `validation/us5.md` and `validation/us4.md` per FR-023, US4/AC5, and T058/T113.

## Phase 20: Convergence

- [X] T135 [US1] HIGH — F59. Correct the empty-database check in DatabaseSetup.cs before grate runs. Cover an unrelated database containing only a user-created sequence in the real SQL setup tests. Verify initialization is rejected, the sequence survives, and no book or migration objects are created. Preserve empty-database initialization and compatible-book reopening per US1/AC9 and FR-005 (partial).
- [X] T136 [US2] HIGH — F60. Rerun the existing representative Windows register benchmark against the per-posting ReadAccountRegister procedure and current desktop build. Record the 20 measurements each for selection, search, and refresh in validation/performance.md, with fixture, machine, SQL placement, and cache conditions. Confirm the 19-of-20 threshold for each operation and address measured regressions per SC-008 and T065/T095/T117 (partial).
- [x] T137 [US4] MEDIUM — F61. Verify the revised register badges and in-place status updates on Windows. Record the display scale and results in validation/us4.md. Check all three markers in both panes for centering, clipping, and accessible names. Use repeated postings to verify consecutive keyboard changes preserve selection, scroll position, balances, and the matching detail marker. Run the focused reconciliation journey against this build per US4/AC1/AC3, FR-009/021/022, SC-002, and T131–T133.
- [X] T138 [US3] MEDIUM — F62. Update P14 in ui-parity.md to specify forward and reverse tab order through Account, C, Debit, and Credit across posting rows. Align its verification instructions with the existing Windows focus tests and retain their recorded results per US3/AC8, FR-009/013, and T124/T128 (contradicts).

## Phase 21: Convergence

- [X] T139 [US1] HIGH - F63. Correct the pre-migration empty-database check in DatabaseSetup.cs. Detect user-created schema objects without relying on a short list of object kinds, and account for user-defined types recorded separately in SQL Server metadata. Add real SQL cases for a database containing only a synonym and one containing only a user-defined alias type. Verify explicit initialization rejects each database, preserves its original object, and creates no book or grate objects. Retain the empty, compatible-book, unrelated-table, and sequence-only cases per FR-005, US1/AC9, T135, and the plan's explicit initialization decision (partial).

## Phase 22: Convergence

- [X] T140 [US1] HIGH — F64. Extend the pre-migration check in `DatabaseSetup.cs` to reject a database containing only a user-created schema or only a database-scoped DDL trigger. SQL Server records these in `sys.schemas` and `sys.triggers`, outside the existing object/type checks. Distinguish built-in schemas and system triggers from user-created ones. Add both cases to the real SQL connection tests and verify rejection before migration, preservation of the original schema or trigger, and absence of book and grate objects. Retain fresh-database initialization and compatible-book reopening per FR-005, US1/AC9, and the plan’s explicit initialization decision (partial).


## Phase 23: Convergence

Scope covers US1–US5 and their shared behavioral verification. The Windows US5 journey and the quantity-only amendment in T134 have recorded passing results. Carry existing results forward when completing the evidence tasks below.

- [X] T141 [US5] CRITICAL — F65. Change the seven constructor-injected settings, securities, and holdings services/view models registered in BookScopeModule to the project's required property injection. Preserve book-scoped resolution and operation-owned contexts. Extend the composition test to resolve and exercise the dependencies across a book switch per Constitution technology constraints and plan, Lifetimes and Dependency Injection (contradicts).
- [X] T142 [US5] CRITICAL — F66. Thread dialog and session cancellation through settings, definition, account and holding reads in BookSettingsWindow, SecuritySetupWindow and HoldingEntryWindow. Cancel outstanding reads on close and prevent late success or error from updating a closed dialog. Exercise closing during a delayed load and opening another book. Preserve the pending-write close guard per Constitution V, FR-003/004 and the plan's view-owned cancellation sources (partial).
- [X] T143 [US1] HIGH — F67. Wire the actual desktop draft decision into switch and disconnect. ConnectionViewModel and MainWindow currently supply unconditional Discard callbacks and the modal editors provide no switch-with-draft path. Exercise Save, Discard, Cancel and a failed Save through the desktop. Verify Cancel or failed Save preserves the draft and original book, and a confirmed Save completes in the original book before switching per FR-004 and US1/AC8. Windows journey evidence is in `validation/us5.md`.
- [X] T144 [US5] HIGH — F68. Reuse the journal accounting-date behavior in HoldingEntryWindow. Support previous/next day and book-local today, retain invalid text until corrected, and prevent an invalid displayed date from submitting an earlier SelectedDate. Cover blank, invalid, and boundary dates on opening and amendment per FR-019 and US3/AC14. Windows journey evidence is in `validation/us5.md`.
- [X] T145 [US4] [US5] HIGH — F69. Add the pre-save reconciliation warning to holding amendments when an account or carrying-amount edit would clear a saved Cleared or Reconciling posting. Identify each affected posting, clear its warning when its original values are restored, and verify the post-save register confirmation matches the committed reset IDs. Exercise a carrying-amount edit and an account-only edit through the holding editor. Preserve T134's verified quantity-only behavior per FR-023 and US4/AC5. SQL and Windows evidence is in `validation/us5.md`.
- [X] T146 [US1] HIGH — F70. Complete the available dedicated SQL transport matrix for trusted TLS, self-signed certificates and expired certificates; record actual encryption, visible warnings and preserved login failures in validation/us1.md. The plaintext live endpoint was unavailable and its three cases remain explicitly unverified; deterministic policy tests cover the encryption-unsupported fallback. Close with this documented endpoint limitation per FR-030 and T018/T077/T114.
- [X] T147 HIGH — F71. Complete the remaining T115 synthetic sentinel cases across connection, SQL-command and application/global exception paths. Assert sensitive values stay out of captured output while the operation or failure category remains diagnosable. Retain the existing journal checks and record executed cases per FR-029/031 and T062/T079/T115 (partial).
- [ ] T148 [US2] HIGH — F72. Complete the story parity evidence in validation/ui-parity.md. Map each outstanding Retain/Adapt row to its specific existing automated or manual result, including the Windows register, reconciliation and holding journeys. Reconcile the populated-register cases M21–M26 against current evidence, then run uncovered behavioral, visual and accessibility checks. Preserve the owner's US3 closeout and identify any individual checks closed without observation per FR-009, SC-002 and T064/T080/T094/T097/T116 (partial).
- [X] T149 [US2] MEDIUM — F73. Correct MainWindowViewModel.ReadRegisterAsync so a tab containing no selectable account in a populated book explains the empty tab or offers navigation to another tab. Reserve the create-first-account prompt for a genuinely empty book. Test an investment-only book on the Banks tab and verify its investment register is reachable per FR-007/009 and US2/AC3 (partial).


Phase 23 verification status

- T141, T142 and T149 passed portable composition, cancellation and register regressions. T142 also has a compiled Windows close-during-load case.
- T143–T145 are implemented and their focused Windows journeys passed. Desktop and SQL regressions cover draft decisions, date behavior, warning reversion, and committed reset IDs. See `validation/us5.md`.
- T146 passed all available live endpoint cases and deterministic fallback tests. Live plaintext negotiation remains unverified because no endpoint explicitly reporting encryption unsupported was available. This is a documented test limitation, not a pending manual check. [Transport results](validation/us1.md)
- T147 passed the SQL-command and connection failure sentinel checks, the application failure reporter check, and the existing journal diagnostic regressions.
- T148 maps the baseline rows to SQL, Windows and manual evidence. The populated-register visual observations remain open. [Parity results](validation/ui-parity.md)

## Phase 24: Convergence

Use isolated synthetic books for Windows and SQL checks. Carry forward the owner's Run 4 benchmark and the recorded T146 transport limitation. The 128-pass Windows run preceded the detail-row height change.

- [X] T150 CRITICAL — F74. Complete Autofac property injection in `App.xaml.cs` and `BookScopeModule.cs`. Supply the connection and profile services to `BookSessionCoordinator` and the secret protector to `ProfileStore` through required properties. Inject the existing connection service into `DatabaseSetup` and the book-scoped account service into `RegisterService` in place of manually constructing services. Verify startup, repeated initialization, profile persistence and detail reads across a book switch, preserving operation-owned contexts and application and book lifetimes per Constitution technology constraints, plan: Lifetimes and Dependency Injection, and T024/T141 (contradicts).

- [X] T151 [US2] CRITICAL — F75. Allow Close and Ctrl+W during the initial account list read in `AccountSetupWindow.xaml.cs`. Separate the pending-write guard from read activity. Link dialog cancellation with session cancellation in `AccountSetupViewModel.LoadAsync`, pass it through the list read and suppress late UI updates after closure. Test closing during a delayed read, switching books and closing during a pending save per Constitution V, FR-003/004/009, plan: view-owned cancellation and T034/T142 (contradicts).

- [X] T152 [US2] HIGH — F76. Run the current `WindowBehaviorTests.EntryDetailRowFitsTheAccountButton` on interactive Windows at both 1.0 and 1.5. The recorded run failed during row lookup before either measurement. Verify the revised host realizes the account cell and checks the production padding and text height. Repair any remaining fixture failure and rerun the register navigation, scrolling and reconciliation journeys. Record results in `validation/acceptance.md` and retain the successful synthetic P09 click, Enter and legibility observations in `validation/ui-parity.md` per FR-009/012, US2/AC8, SC-002 and T036/T148 (partial).

- [ ] T153 **Partial — remaining comparisons deferred by the owner in [manual scope](validation/manual-tests-essential.md).** HIGH — F77. Complete outstanding Retain/Adapt comparisons in `validation/ui-parity.md` after the detail checks. Map the December synthetic captures and prior journey results to P01–P22. Check remaining long paths, split navigation, focus, spoken names and high-DPI behavior, including Payee, Description and posting statuses. Identify source defects such as minimum-width header truncation and record each accepted departure, reason and verification consequence. Respect the owner's US3 closeout and identify unobserved cases per FR-009, SC-002 and T064/T080/T116/T148 (partial).

- [X] T154 HIGH — F78. Record the owner's guided first-book workflow in `validation/acceptance.md`. Starting with a prepared empty synthetic database, follow README and quickstart through profile creation, initialization, runtime opening, account creation and first balanced entry. Verify persisted lines and balances after reopening. Correct any guide or workflow failure and repeat the affected steps per SC-006 and T066/T117 (partial).

- [X] T155 HIGH — F79. Finalize `validation/acceptance.md` and `decisions-ledger.md` after the dependent checks, including T156–T158. Map every US1–US5 acceptance scenario to its result or explicit verification gap alongside FR-001–033 and SC-001–008. Reconcile the opening summary with the later Windows and package results. Record current restore, build, formatting, analyzer, portable, SQL and interactive Windows results, remaining limitations, self-review and release decision. Preserve prior passes, failed attempts and the benchmark skip with their respective builds per FR-027, SC-001–008 and T066/T068/T081/T117 (partial).

- [X] T156 [US1] MEDIUM — F80. Replace the fixed “application version 1” mismatch message in `ConnectionService.ReadAsync` with the required database schema version from `SchemaCompatibility.ExpectedVersion`. Extend connection tests for an older and newer schema to check the message, disconnected state and explicit maintenance guidance per FR-032, US1/AC9 and T021 (partial).

- [X] T157 [US2] MEDIUM — F81. Check the selected detail row in `MainWindow.xaml` against the synthetic P09 report of dark account text on blue. Use compatible selection foreground and background brushes for readable account names with active and inactive focus. Verify the underline, keyboard focus cue, click and Enter navigation, UI Automation name and ID, and legibility at 100% and 150%. Record observations in `validation/ui-parity.md` per FR-009/012, US2/AC8, SC-002 and T148 (partial).

- [X] T158 MEDIUM — F82. Publish the updated framework-dependent win-x64 candidate with `scripts/Publish-Windows.ps1`. Extend the recorded extracted-package launch and connection test through initialization of an empty synthetic database, runtime reopening, two-book switching and restart from the packaged executable. Record version, runtime, assets, SQL package and results in `validation/acceptance.md`. Reconcile verified instructions in README, quickstart and `docs/releases/phase-1.md` per FR-031/032, plan: Migration, Installation, and Recovery, and T067/T084/T119 (partial).

## Phase 25: Convergence

- [X] T159 [US3] HIGH — F83. Execute the current Windows journal failure/retry and date-input checks. Run `WindowBehaviorTests.JournalCloseShortcutRespectsPendingSaveAndDoesNotSubmitAgain`, `JournalEditorViewModelTests.DateShortcutTextInputUpdatesBothPickersAndRecoversInvalidText`, and `DateShortcutsCrossMonthYearAndLeapDayWithoutChangingTheOtherDate` on an interactive Windows desktop. Verify the failed pending save retains the draft and a close attempt does not submit a duplicate; verify `-`, `+`, and `T` affect only the focused date field, retain invalid text for correction, and respect calendar boundaries. Record per-test results against the current candidate in `validation/acceptance.md`; distinguish compilation from execution per FR-016/017/019, SC-004, US3/AC9 and US3/AC14 (partial).

## Option 01 desktop redesign

- [x] Apply the compact shell and editor design, with live menu actions, register command bar,
  Book & Connection popover, and inline reconciliation reset feedback (FR-003/009/023/030).
- [x] Add payee to register search and display Debit, Credit, and Counter-Account (FR-009/011).
- [ ] Verify the popover, command routing, and register and editor layout on interactive Windows
  using the Option 01 checks in [validation/ui-parity.md](validation/ui-parity.md).
