# Urban Dry Clean CRM - native Windows app

A true native Windows desktop app - WPF, .NET 8, C#. No browser engine, no Chromium, no
Electron: real Win32 windows rendered by WPF. It talks to the backend in
[kumarrahul2908/urban-dry-clean-crm-node](https://github.com/kumarrahul2908/urban-dry-clean-crm-node)
over its existing `/api/mobile/*` REST API - the same API the Android app already uses - so no
business logic is duplicated or rewritten here. **This repo contains only the Windows client.**
The backend (Node/Fastify, TypeScript) and its database schema live in, and are built from, that
other repo; `scripts/prepare-backend.cjs` clones and builds it at packaging time.

The backend runs locally on each shop PC (bundled, with its own portable Node.js runtime so
nothing extra needs installing), all pointed at the same central MySQL database as the web app
and the Android app.

An earlier Electron-based prototype (a Chromium+Node wrapper around the web UI) was tried first
and then dropped in favor of this true native UI.

## Phase plan

| Phase | Scope | Status |
|---|---|---|
| 1 Foundation | Solution scaffold (`Udc.Client` testable class library + `Udc.App` WPF UI); `AppConfig`/`ConfigStore`/`TokenStore` (DPAPI-encrypted); `BackendProcessManager` (bundles + launches a portable Node runtime); `DbConnectionTester` (native MySQL connection test, no backend needed); `ApiClient` (typed wrapper over `/api/mobile/*`); Setup window (first-run DB config + test), Splash window, Login window, main shell window (menu, sidebar) with a real **Dashboard** screen (stat cards + 7-day sales) backed by live data from `dashboard_summary`; CI build (`windows-latest`, self-contained `dotnet publish` + portable Node bundling + backend clone-and-build) | **done - confirmed green on `windows-latest` CI** (run [#6](https://github.com/kumarrahul2908/CRM_urban_windows/actions/runs/41279323189)): tests pass, `Udc.App` compiles, backend clones/builds/bundles, artifact produced |
| 2 Customers + Orders (view) | **Customers:** list (search + pagination), detail (contact info, price list, wallet balance, outstanding), create. **Orders:** list (search + pagination), detail (items, payments, status, balance due), Record Payment (single payment line). Sidebar navigation wired up (Dashboard / Customers / Orders). | **done - confirmed green on CI** (run [#8](https://github.com/kumarrahul2908/CRM_urban_windows/actions/runs/41281236864), after one real compile-error fix CI caught - a model property the UI referenced but the DTO never defined) |
| 3 POS / order creation (piece mode) | `NewOrderWindow`, opened from Orders ("+ New Order"): customer search/select (pulls their price list + wallet/outstanding via `pos_customer_summary`), store picker when the user has no fixed store, garment/service catalog from `products` (price-list-aware rates in one call), a cart, due date/urgent level/discount/home delivery/notes, a clearly-labeled client-side estimate (excludes tax/urgent charge - those are server-computed), submits to `pos_orders_create`. Laundry/per-weight order creation, collecting payment at order-creation time, and rate overrides are explicitly out of scope here - see Known gaps. | **done - confirmed green on CI** (run [#9](https://github.com/kumarrahul2908/CRM_urban_windows/actions/runs/41282863270), first try - no compile errors this time) |
| 4 Workshop (piece items) + Barcode | `WorkshopView`: ready-to-send queue (multi-select + send to a workshop via a challan), in-progress queue, and the accept/return-to-store/store-receive queues, each with their own action. Double-clicking an in-progress item opens `WorkshopItemActionsWindow`, exposing all 11 lifecycle actions (start processing through QC/ironing/packaging, accept/return/receive, mark/resolve unprocessed) - the server is the single source of truth for which one is actually valid from the item's current state, same discipline as every other screen. `BarcodeLookupView`: scan or type a barcode, see the garment/order/customer/status. Laundry (per-weight) queues, workshop schedule/report, and workshop billing are explicitly out of scope - see Known gaps. | **done - confirmed green on CI** (run [#11](https://github.com/kumarrahul2908/CRM_urban_windows/actions/runs/41283747344), first try) |
| 5 Reports | `ReportsView` (tab strip over three sub-screens): **Summary** (`reports_summary` for a date range - sales/payments/customers/workshop operations, with by-service/top-garments/top-customers breakdowns), **Outstanding** (`outstanding_list` - ageing buckets, searchable, per-customer totals), **Daily Collection** (`daily_collection` - by payment method, with the day's payment list). "Admin" (users/roles/settings) turned out not to be achievable from this app at all - see Known gaps. | **done - confirmed green on CI** (run [#13](https://github.com/kumarrahul2908/CRM_urban_windows/actions/runs/41284803320), first try) |
| 6 Packaging polish | **Done, confirmed on CI** (session persistence + background jobs: run [#15](https://github.com/kumarrahul2908/CRM_urban_windows/actions/runs/41288841771); installer: run [#17](https://github.com/kumarrahul2908/CRM_urban_windows/actions/runs/41289531613)): session persistence (`TokenStore`'s saved token is now validated via `GET /api/mobile/me` on startup and silently restores the session - no more signing in on every launch), background jobs (`BackgroundJobRunner`: WhatsApp worker every minute, photo cleanup/nightly backup/WhatsApp marketing daily, standing in for the server deploy's crontab), and a real installer (`installer/setup.iss`, Inno Setup - produces `UrbanDryCleanCRM-Setup.exe` with Start Menu/optional desktop shortcuts, per-user install by default so a shop-counter standard account doesn't need an admin prompt). **Not achievable by this app alone:** code signing (needs a purchased certificate only the business owner can buy) and true auto-update (needs a decision on where releases are hosted) - see Known gaps. | **done** |
| 7 Laundry (per-weight) mode | `NewLaundryOrderWindow`, opened from Orders ("+ New Laundry Order"): customer search/select (same as piece orders), a batch builder (one weight-priced service from `products`' new `universal_services` + a weight + the individual garments tagged into it), a batches cart, the same order details/estimate pattern as piece orders, submits to `laundry_orders_create`. `WorkshopView` gained Laundry "ready to send" (multi-select garments -> `create_laundry_challan`) and "in progress" queues from `workshop_queue`'s `laundry_pending`/`laundry_in_progress`; double-clicking an in-progress Laundry garment opens the same `WorkshopItemActionsWindow` piece items use (workshop_item_id-based actions don't distinguish piece from laundry server-side), so no new lifecycle UI was needed there. The Accept/Return/Store-Receive queues already mixed piece and laundry items server-side (a `kind` field), so they needed no client changes beyond a Type column. A floating-store account (no fixed store) cannot create a Laundry order at all - `laundry_orders_create` never reads a `store_id` from its payload, unlike `pos_orders_create` - see Known gaps. | **done - confirmed green on CI** (run [#19](https://github.com/kumarrahul2908/CRM_urban_windows/actions/runs/41299026929), first try) |
| 8 CRM completeness | **Customer edit**: `CustomerFormWindow` now also handles edit (opened from Customer detail's new Edit button), loading `customers_edit_detail` and submitting to `customers_update` - fields the form doesn't show (State, Membership ID, Birthday, Anniversary, Marketing Source, Price List, GSTIN, Referral Code) are carried through unchanged from the loaded record rather than silently blanked, since the backend treats every field in the update payload as the new value. **Split payments**: `RecordPaymentWindow` can now add multiple payment-method lines (Add Line) for one payment, submitted together via `payment_lines[]` - a single fill-and-submit still works exactly as before for the common case. **New report screens**: `DormantCustomersView` (`dormant_customers`, min-days threshold) and `AuditLogView` (`audit_logs`, module/action/date filters, before/after diff panel - Super Admin/Admin only, same gating as Workshop) added as Reports tabs; `CustomerHistoryWindow` (`customer_history` - a combined ledger plus orders/payments/garments/wallet/deliveries/feedback, each its own tab) opened from Customer detail's new History button. | **done - confirmed green on CI** (run [#21](https://github.com/kumarrahul2908/CRM_urban_windows/actions/runs/41301198887), first try) |
| 9 Workshop management | `WorkshopView` is now a tab strip (Queue / Schedule / Report / Billing) - the old single-page content moved unchanged into a new **Queue** tab (`WorkshopQueueView`); `MainWindow`'s own call site didn't need to change. **Schedule** (`WorkshopScheduleView`): today/tomorrow's due orders by store plus everything overdue, from `workshop_schedule`. **Report** (`WorkshopReportView`): pieces sent out per store over a period (week/15/30 days/custom), with a per-store garment breakdown and customer list, from `workshop_report`. **Billing** (`WorkshopBillingView` + `WorkshopBillingDetailWindow`): the bills list, a Generate Bill form (store - including a combined "all stores" bill - workshop, period, GST mode, basis) for accounts that can manage bills, and a bill detail view with items/payments and a Mark Paid action, from `workshop_billing_list`/`_detail`/`_generate`/`_mark_paid`. Same `workshop.manage`/`workshop.billing` permission gating as the backend - a Workshop Staff login not linked to a workshop sees an empty, disabled Billing tab, same as `wsBillingScope()` intends. | **done - confirmed green on CI** (run [#23](https://github.com/kumarrahul2908/CRM_urban_windows/actions/runs/41310695621), first try) |
| 10 Order creation completeness | **Payment at order-creation time**: both `NewOrderWindow` and `NewLaundryOrderWindow` gained a Payment (optional) card - the same Add Line multi-method pattern `RecordPaymentWindow` uses, plus a wallet amount checked client-side against the customer's available balance before submit - sent via `pos_orders_create`/`laundry_orders_create`'s existing `payments`/`wallet_amount` fields. **Rate overrides**: a "Manual rate override" checkbox + rate field per cart line in `NewOrderWindow`, sent as `manual_override`/`rate_override` together or not at all (see Known gaps for a related backend permission-check gap this app is careful not to exercise). **Per-item brand/color/remarks**: Brand and Color pickers (new `pos_brands`/`pos_colors` lookups) plus a remarks field, shown in the cart grid. Laundry batches don't expose any of these three (per-garment brand/color/rate-override isn't a backend concept for weight-based batches) - only payment collection applies to `NewLaundryOrderWindow`. | **done - confirmed green on CI** (run [#25](https://github.com/kumarrahul2908/CRM_urban_windows/actions/runs/41311806437), first try) |
| 11 Workshop polish + tag printing | **State-aware workshop actions**: `WorkshopItemActionsWindow` now greys out (rather than always enabling) each of the 11 lifecycle buttons based on the item's actual `workshop_status`/`item_status`/`current_status`, mirroring `workshopService.ts`'s own from-state checks as closely as the data this app has access to allows (see Known gaps for where that falls short for Laundry items, and for one deliberate judgment call on Accept's gate). After any successful action the whole button set disables itself rather than risk showing a now-stale state - reopen from the refreshed queue to continue. **Tag printing**: a new `Code39Encoder` (in `Udc.Client`, unit-tested against a known-good external reference table) plus a Print Tag button on `BarcodeLookupView` that renders the looked-up barcode as a Code 39 graphic and sends it to a Windows printer via `PrintDialog.PrintVisual` - reprints a tag for a garment already in the system, not a way to generate a brand-new barcode value. | **done - confirmed green on CI** (run [#27](https://github.com/kumarrahul2908/CRM_urban_windows/actions/runs/41318645624), first try) |
| 12 Backend-unblocked follow-ups | 4 backend gaps closed in `urban-dry-clean-crm-node` (PR [#3](https://github.com/kumarrahul2908/urban-dry-clean-crm-node/pull/3)) unblocked 2 real client features, done here: **`NewLaundryOrderWindow`** no longer blocks floating-store accounts - it shows the same store picker `NewOrderWindow` already had (now that `laundry_orders_create` accepts `store_id`) instead of refusing the whole form. **`WorkshopItemActionsWindow`** now gates Start/Complete Processing for Laundry items the same way it already did for piece items (now that `workshop_queue` exposes `workshop_status` for them too), instead of leaving those two buttons always enabled. The other 2 backend fixes (server-side Laundry rate resolution, the `rate_override` permission-check gap) needed no client change - this app was already careful not to exercise either gap - see Known gaps' "Resolved in Phase 12". | **done - build and tests green on CI** (runs [#29](https://github.com/kumarrahul2908/CRM_urban_windows/actions/runs/42371802347) and [#30](https://github.com/kumarrahul2908/CRM_urban_windows/actions/runs/42374397841) passed every step up to the backend staging, but were marked failed at the artifact upload by GitHub's storage quota - see the Phase 12 note below) |
| 13 Estimate fix + Admin + WhatsApp admin | **Estimate total now includes tax and urgent charge**: `OrderEstimate.Compute()` (new, in `Udc.Client`) mirrors `OrderService.computeTotals()` exactly (per-line proportional tax split on the post-discount, post-urgent-charge taxable base), so `NewOrderWindow`/`NewLaundryOrderWindow`'s running total is no longer just subtotal+discount - still labelled an estimate since a server-side discount cap isn't replicated client-side. **Admin and WhatsApp admin, previously listed as "not achievable from this app at all"** (see Known gaps), turned out to only need new backend endpoints - `urban-dry-clean-crm-node` gained `/api/mobile/admin_*` and `/api/mobile/wa_*` routes mirroring the existing web pages exactly (same validation, same permission gating), and this phase is the client side of that: a new **Admin** nav item (Users - create/edit/toggle-active; Settings - business fields, logo upload, per-store order-code prefix; Print Settings - tag/invoice/delivery paper config per store) and a new **WhatsApp** nav item (Accounts, Templates, Analytics, Marketing automation rules, Rate List send, Campaigns - including an optional image/PDF attachment, Inbox template reference). Roles/permissions themselves are still not a CRUD feature anywhere in this app (by design - see Known gaps), so the Users form's Role field is a fixed lookup, not an editable list. | **done - confirmed green on CI** (run [#31](https://github.com/kumarrahul2908/CRM_urban_windows/actions/runs/46804910084)); the new backend routes still need merging to the backend's `main` before a built installer can use these screens - see the Phase 13 note below |
| 14 Auto-update check | `UpdateChecker` (in `Udc.Client`, unit-tested) asks GitHub for the latest release of the public, releases-only repo `kumarrahul2908/urban-dry-clean-releases` and compares its tag (`v0.1.<run number>`) with the running app's version; links are only ever opened if they are https on GitHub's own hosts. The app checks quietly at startup (a note in the status bar) and from **Help > Check for updates...**, which offers to open the installer download. CI now stamps every build `0.1.<run number>` (app, installer and tag agree) and can publish the installer as a release there - **only on a manual "Run workflow"**, deliberately, so a docs-only or broken commit never reaches the shop PCs on its own. It notifies, it does not install silently, and the installer is still unsigned. Needs the one-time setup below before it does anything. | pending CI confirmation |

## Architecture

```
.
├── Udc.sln
├── src/
│   ├── Udc.Client/            class library, plain net8.0 - builds and tests on any OS
│   │   ├── AppConfig.cs / ConfigStore.cs / Paths.cs   local config (%APPDATA%\UrbanDryCleanCRM)
│   │   ├── TokenStore.cs                              DPAPI-encrypted bearer token on disk
│   │   ├── BackendProcessManager.cs                   starts/stops the bundled Node backend
│   │   ├── DbConnectionTester.cs                       MySQL connection test (MySqlConnector)
│   │   ├── ApiClient.cs + Models/                      typed wrapper over /api/mobile/*
│   │   └── ApiException.cs
│   ├── Udc.Client.Tests/      xunit tests for all of the above (`dotnet test`)
│   └── Udc.App/                net8.0-windows, WPF - the actual UI (Windows-only to build)
│       ├── App.xaml(.cs)                               boot sequence / window orchestration
│       └── Views/               SetupWindow, SplashWindow, LoginWindow, MainWindow, DashboardView
├── scripts/
│   └── prepare-backend.cjs     clones + builds urban-dry-clean-crm-node, bundles a portable Node
└── installer/
    └── setup.iss                Inno Setup script - packages publish/win-x64/ into Setup.exe
```

**Why a separate repo from the backend?** The backend (Node/Fastify/TypeScript, plus the DB
schema and the web UI) is actively developed in `urban-dry-clean-crm-node` with its own CI. This
app is a client of that backend's existing mobile REST API, not a fork of its code, so it lives
on its own with its own fast CI loop - a broken/red check here is always about this client, never
about unrelated backend work, and vice versa. `prepare-backend.cjs` clones and builds the backend
repo (pinned to `BACKEND_REF`, default `main`) purely to produce the `dist/`/`public/`/`db/` this
app bundles and runs locally - it is never edited from here.

**Why split `Udc.Client` out of `Udc.App`?** Everything that isn't actual UI (config, the API
client, the backend process manager, the DB connection test) lives in a plain `net8.0` class
library with no WPF dependency, so it builds and unit-tests on any OS - this repo's CI (and the
sandbox this was first built in) can verify it without a Windows machine. Only the WPF project
itself (`net8.0-windows`, `UseWPF=true`) needs Windows to build, because the WPF compiler
toolchain (`Microsoft.NET.Sdk.WindowsDesktop`) isn't available on Linux/macOS SDKs at all -
confirmed while building this: `dotnet build`/`dotnet restore` on anything that includes
`Udc.App` (including `Udc.sln` itself) fails immediately with the WindowsDesktop SDK pack
missing, before anything else runs.

**Bundled backend:** `BackendProcessManager` spawns
`<install dir>/backend/node/node.exe <install dir>/backend/dist/server.js` as a child process on
app startup, waits for `/health`, then shows the UI. `backend/node/node.exe` is a portable
official Node.js Windows build (just the one `.exe`, nothing else from the zip) staged by
`scripts/prepare-backend.cjs` - so the shop PC never needs Node.js installed separately. Every
backend runtime dependency (mysql2, fastify, bcryptjs, zod, ...) is pure JavaScript, so the
production `node_modules` staged alongside it run unmodified.

**Config & secrets:** `AppConfig` (DB host/port/name/user/password, app secret key, local port)
is collected by the Setup window, connection-tested directly from .NET via `MySqlConnector`
(no need to start the backend first), and saved as JSON to
`%APPDATA%\UrbanDryCleanCRM\config.json`. The bearer token from `POST /api/mobile/login` is
saved separately, encrypted at rest with Windows DPAPI (`TokenStore`, current-user scope), and
validated against `GET /api/mobile/me` on every startup so a returning user skips straight past
the login screen into a restored session.

**Existing PHP/web app secret key:** if this PC points at the same database the web app already
uses, paste the exact same `APP_SECRET_KEY` into Setup so encrypted values (WhatsApp tokens,
etc.) stay decryptable from both places.

## Verification

**Phase 1 is confirmed**: [CI run #6](https://github.com/kumarrahul2908/CRM_urban_windows/actions/runs/41279323189)
is fully green on `windows-latest` - `Udc.Client.Tests` (13/13), `Udc.App` compiles and
publishes, the private backend repo clones/builds, the portable Node runtime bundles, and the
`urban-dry-clean-crm-native-win-x64` artifact was produced. Getting there took two real,
Windows-only bugs a Linux sandbox could never have caught by review alone (see git history:
`BACKEND_REPO_TOKEN` auth and `execFileSync` needing `shell:true` for `npm` on Windows) - both
now fixed.

**Phase 2 is confirmed**: [CI run #8](https://github.com/kumarrahul2908/CRM_urban_windows/actions/runs/41281236864)
is green, after one real fix along the way - `OrderDetailWindow.xaml.cs` read `OrderHeader.Color`
to tint the status badge, but `OrderModels.cs` never defined that property, and only a real
compiler catches a missing-model-property bug like that (the Linux sandbox's `dotnet build` can
build `Udc.Client` alone, so it has nothing that references `Udc.App`'s own code to check
against).

**Phase 3 is confirmed**: [CI run #9](https://github.com/kumarrahul2908/CRM_urban_windows/actions/runs/41282863270)
went green on the first try - 27/27 tests, and `NewOrderWindow` (the largest screen so far)
compiled cleanly. The hand cross-check against model definitions and the well-formed-XML
validation adopted after Phase 2's miss paid off.

**Phase 4 is confirmed**: [CI run #11](https://github.com/kumarrahul2908/CRM_urban_windows/actions/runs/41283747344)
went green on the first try - 33/33 tests, and `WorkshopView`/`WorkshopItemActionsWindow`/
`BarcodeLookupView` all compiled cleanly. The added repo-wide x:Name cross-check and the
by-hand model-property check both paid off again.

**Phase 5 is confirmed**: [CI run #13](https://github.com/kumarrahul2908/CRM_urban_windows/actions/runs/41284803320)
went green on the first try - 36/36 tests, and all four new Reports screens compiled cleanly.
Five phases in a row now building successfully on real Windows.

**Phase 6 part 1 (session persistence + background jobs) is confirmed**: [CI run #15](https://github.com/kumarrahul2908/CRM_urban_windows/actions/runs/41288841771)
went green - 42/42 tests, `App.xaml.cs`'s session-restore wiring and `BackgroundJobRunner`
compiled cleanly. One real compile error (`Timer` used without `using System.Threading;`) was
caught locally in this sandbox before ever reaching CI this time - `dotnet build` on
`Udc.Client` catches that class of bug directly, since it's plain C#, not a WPF-only issue.

**Phase 6 part 2 (installer) is confirmed**: [CI run #17](https://github.com/kumarrahul2908/CRM_urban_windows/actions/runs/41289531613)
went green on the first try - the runner installed Inno Setup via chocolatey, compiled
`installer/setup.iss` against the published `publish/win-x64/` folder, and uploaded the
resulting `UrbanDryCleanCRM-Setup.exe` (~74 MB, compressed) as its own CI artifact alongside the
raw publish folder. Not locally verifiable beforehand: an attempt to run the Inno Setup compiler
under Wine in this Linux sandbox failed at the very first step (the installer download came back
as an HTML page, not the real `.exe`), so this one relied entirely on the real `windows-latest`
CI run, same as every WPF screen in every earlier phase.

**Phase 7 (Laundry/per-weight mode) is confirmed**: [CI run #19](https://github.com/kumarrahul2908/CRM_urban_windows/actions/runs/41299026929)
went green on the first try - 47/47 tests, and `NewLaundryOrderWindow` plus the `WorkshopView`
additions (the biggest new-screen phase since Phase 3's `NewOrderWindow`) compiled cleanly. The
same review discipline that's caught every real bug since Phase 2 (well-formed-XML check,
repo-wide `x:Name`-vs-code-behind cross-check in both directions, by-hand model-property
cross-check) paid off again - seven phases building successfully now, six of them green on the
very first CI attempt.

**Phase 8 (CRM completeness) is confirmed**: [CI run #21](https://github.com/kumarrahul2908/CRM_urban_windows/actions/runs/41301198887)
went green on the first try - 54/54 tests, and `CustomerFormWindow`'s edit mode, `RecordPaymentWindow`'s
multi-line UI, `CustomerHistoryWindow`, `AuditLogView`, and `DormantCustomersView` all compiled
cleanly. One caveat CI's compile step can't resolve either way: `CustomerHistoryWindow` builds its
`DataGrid` columns in code with plain string `Binding` paths (one `DataGrid` whose columns are
rebuilt per tab, rather than seven near-identical XAML grids) - a typo there compiles fine and
would only show up as a blank column when an actual person clicks that tab on a real Windows
machine, not in CI or this sandbox. Each path was hand-checked twice against its model
(`CustomerHistoryOrder`/`Payment`/`Garment`/`WalletEntry`/`Delivery`/`Feedback`/`LedgerEntry`),
but that tab strip is worth a real click-through the next time this runs on actual Windows.
Eight phases building successfully now, seven of them green on the very first CI attempt.

**Phase 9 (Workshop management) is confirmed**: [CI run #23](https://github.com/kumarrahul2908/CRM_urban_windows/actions/runs/41310695621)
went green on the first try - 61/61 tests, and the `WorkshopView` rename (the entire pre-existing
queue screen moved unchanged into a new `WorkshopQueueView`) plus the three new screens
(`WorkshopScheduleView`, `WorkshopReportView`, `WorkshopBillingView`/`WorkshopBillingDetailWindow`)
all compiled cleanly - the rename in particular was the riskiest part of this phase, since a
mistake there would have silently broken Workshop's single biggest existing screen, not just the
new ones. Nine phases building successfully now, eight of them green on the very first CI
attempt.

**Phase 10 (Order creation completeness) is confirmed**: [CI run #25](https://github.com/kumarrahul2908/CRM_urban_windows/actions/runs/41311806437)
went green on the first try - 65/65 tests, and `NewOrderWindow`'s new per-line controls (Brand/
Color/Remarks/Manual rate override) plus both windows' new Payment cards all compiled cleanly.
The backend finding in this phase's Known gaps entry (`rate_override` honored without
`manual_override` when a price is already configured) was confirmed by reading
`OrderService.priceLine()` directly, not by testing against a live server - worth a deliberate
look if this app's order-creation payloads are ever reused from a different, less careful client.
Ten phases building successfully now, nine of them green on the very first CI attempt.

**Phase 11 (Workshop polish + tag printing) is confirmed**: [CI run #27](https://github.com/kumarrahul2908/CRM_urban_windows/actions/runs/41318645624)
went green on the first try - 80/80 tests, and `WorkshopItemActionsWindow`'s new per-button
gating logic plus `BarcodeLookupView`'s new Print Tag flow (building a `StackPanel` + `Canvas`
visual and handing it to `PrintDialog.PrintVisual`) both compiled cleanly. That confirms the code
builds against the real WPF/printing APIs - it does not and cannot confirm a printed tag actually
scans, since nothing in this project's toolchain (sandbox or CI) has a printer or a barcode
scanner. `Code39Encoder`'s own correctness is the one piece of this phase that *is* genuinely
verifiable without hardware, and its test suite checks exact known-good module strings against
the python-barcode library's reference table, not just "does it run." Eleven phases building
successfully now, ten of them green on the very first CI attempt.

**Phase 12 (backend-unblocked follow-ups): the code built and tested fine on CI, but both of its runs were marked failed.** `Udc.Client`'s tests
(81/81, up from 80) pass locally, including two new ones added specifically for this phase:
`CreateLaundryOrderAsync_SendsStoreIdForFloatingStoreAccounts` (asserts `store_id` is actually
serialized into the POST body - `FakeHttpMessageHandler` needed a `LastRequestBody` property read
eagerly inside `SendAsync`, since the real `ApiClient` disposes its `HttpRequestMessage`/`JsonContent`
right after the call returns, so reading `LastRequest.Content` afterwards throws
`ObjectDisposedException`) and an extended `GetWorkshopQueueAsync_ParsesLaundryPendingAndInProgress`
asserting the new `WorkshopLaundryItem.WorkshopStatus` field parses. Both `Udc.App` changes reuse
already-proven patterns byte-for-byte (`NewLaundryOrderWindow`'s store picker is `NewOrderWindow`'s,
copied field-for-field; `WorkshopItemActionsWindow`'s gating logic for Laundry items was already
written to use a real `workshopStatus` value - only the caller in `WorkshopQueueView.xaml.cs` was
passing `null` - so this phase is narrower and lower-risk than most, but still WPF-only code that
can't be compiled in this Linux sandbox (confirmed again: `Microsoft.NET.Sdk.WindowsDesktop.targets`
is still not found here). On CI, both Phase 12 runs
([#29](https://github.com/kumarrahul2908/CRM_urban_windows/actions/runs/42371802347),
[#30](https://github.com/kumarrahul2908/CRM_urban_windows/actions/runs/42374397841)) passed every step up to and
including the `Udc.App` publish and the backend staging (81/81 tests), then failed only at the artifact upload step with
`Failed to CreateArtifact: Artifact storage quota has been hit` - an account-level GitHub Actions storage limit, not a
code problem. Phase 13's run below uploaded fine once the quota had recalculated, and it also re-compiled all of
Phase 12's code.

**Phase 13 (estimate fix + Admin + WhatsApp admin) is confirmed green**:
[CI run #31](https://github.com/kumarrahul2908/CRM_urban_windows/actions/runs/46804910084) passed end to end - 117/117
`Udc.Client` tests, the `Udc.App` publish (the first time any of the new Admin/WhatsApp XAML was actually compiled; this
Linux sandbox can't), backend staging, the installer build and both artifact uploads. That confirms the code compiles,
not that the screens work: nobody has run them against a live backend yet. They also depend on the new
`/api/mobile/admin_*` and `/api/mobile/wa_*` routes, which so far live on the backend repo's branch
`ccr-3aae42f7-ouhq3b` and not on `main` (the packaging step clones `main`), so an installer built today would show these
screens but get 404s from its bundled backend until that branch is merged.

## Building

### One-time setup: a token to read the backend repo
`kumarrahul2908/urban-dry-clean-crm-node` is **private**, so CI's own `GITHUB_TOKEN` (scoped only
to this repo) can't clone it, and an anonymous `git clone` fails outright. Add a repo secret
named `BACKEND_REPO_TOKEN` here (Settings > Secrets and variables > Actions > New repository
secret) holding a token with read access to that repo - a fine-grained PAT scoped to just
`urban-dry-clean-crm-node` with "Contents: Read" is enough. Without it, the "Stage the backend"
step fails with a git auth error.

### One-time setup: auto-update releases feed
The in-app update check and the CI release step both point at a **separate, public, releases-only repo** so the
source repos can stay private. Once:
1. Create a public repo named `urban-dry-clean-releases` under `kumarrahul2908` (tick "Add a README" - a repo with no
   commit cannot hold a release). Keep it free of source code; it only holds installers.
2. Create a fine-grained personal access token limited to **that repo only**, permission **Contents: Read and write**,
   and add it to *this* repo as the secret `RELEASES_REPO_TOKEN` (Settings > Secrets and variables > Actions).
3. To ship an update: Actions > "Build native Windows app" > **Run workflow**. Pushes to `main` still build and test,
   but only a manual run publishes a release (tag `v0.1.<run number>`), which the apps then offer as an update.

If you use a different repo name, change it in two places: `UpdateChecker.DefaultRepo` and `RELEASES_REPO` in
`.github/workflows/build.yml`.

### CI (recommended - works without a Windows machine)
`.github/workflows/build.yml` tests `Udc.Client`, then publishes `Udc.App` self-contained for
`win-x64` and stages the bundled backend (cloning and building
`kumarrahul2908/urban-dry-clean-crm-node`, using the `BACKEND_REPO_TOKEN` secret above) next to
it, on a `windows-latest` runner. Trigger it from the Actions tab (needs this workflow file to
exist on `main` first - GitHub only lists workflows that are present on the default branch) or
push to `main`. Two artifacts come out of each run: `UrbanDryCleanCRM-Setup` (download, unzip,
run `UrbanDryCleanCRM-Setup.exe` - a normal Windows installer with Start Menu/optional desktop
shortcuts) and `urban-dry-clean-crm-native-win-x64` (the raw published folder, for anyone who'd
rather copy it over manually without installing).

### Locally, on Windows
`urban-dry-clean-crm-node` is private, so the clone needs a token too - use a
[personal access token](https://github.com/settings/tokens) with read access to it (same kind as
`BACKEND_REPO_TOKEN` in CI), or use `BACKEND_LOCAL_PATH` instead (see below) if you already have
it checked out locally.
```powershell
dotnet test src/Udc.Client.Tests/Udc.Client.Tests.csproj
dotnet publish src/Udc.App/Udc.App.csproj -c Release -r win-x64 --self-contained true -o publish/win-x64
$env:BACKEND_REPO_TOKEN = "<your PAT>"
node scripts/prepare-backend.cjs publish/win-x64
# run publish/win-x64/Udc.App.exe
```
To build against a local backend checkout instead of cloning (e.g. both repos checked out
side by side), set `BACKEND_LOCAL_PATH` instead of `BACKEND_REPO_TOKEN`:
```powershell
$env:BACKEND_LOCAL_PATH = "..\urban-dry-clean-crm-node"
node scripts/prepare-backend.cjs publish/win-x64
```

### Locally, on Linux/macOS
Only `Udc.Client` (+ tests) can be built/run here - `Udc.App` needs Windows (see Verification):
```bash
dotnet test src/Udc.Client.Tests/Udc.Client.Tests.csproj
```

## Known gaps

- **Tag printing renders a Code 39 barcode this app cannot verify a scanner can actually read.**
  `BarcodeLookupView`'s Print Tag button draws the barcode graphic from a hand-ported encoding
  table (copied from the independently-maintained python-barcode library, not reconstructed from
  memory) - correct per that external reference, but there's no printer or scanner anywhere in
  this project's toolchain (sandbox or CI) to physically confirm a printed tag scans. Worth a real
  test print + scan before relying on it in a shop.
- **Roles/permissions themselves are still not a CRUD feature anywhere in this app.** The web app
  never exposed role/permission management either (checked: no role-CRUD page exists anywhere in
  `urban-dry-clean-crm-node`'s web UI) - roles and their permission sets are fixed, managed out of
  band (directly in the database or by a developer), so Admin > Users' Role field is a lookup of
  existing roles, not something you can add to from here.
- **The Inbox tab is a template reference, not a live chat.** `wa_inbox_templates` returns the
  active WhatsApp templates a reply composer would offer, but there is no mobile API for inbound
  message history/conversation threads - that part of the web's Inbox page genuinely isn't
  exposed to the mobile API surface this app and the Android app consume.
- **The Audit Log tab will 403 for most signed-in accounts, and that's correct, not a bug.**
  `audit_logs` requires `audit.view` plus a Super Admin/Admin role check (see auditViewer.ts) -
  ordinary counter-staff logins were never meant to see it, same gating as Workshop's
  `workshop.manage`.
- **No code signing, and this isn't something a later phase can just add.** It requires a
  code-signing certificate purchased from a CA (or a Microsoft Trusted Signing subscription),
  which only the business owner can buy - no amount of further coding here produces one. Without
  it, Windows SmartScreen will keep warning on first run ("Windows protected your PC" > "More
  info" > "Run anyway").
- **Auto-update is a notification, not a silent self-install, and it needs one-time setup before it does
  anything.** The app checks for a newer release (quietly at startup, and via Help > Check for updates)
  and offers to open the installer download; the user then closes the app and runs the installer, which
  upgrades in place. It cannot replace itself silently, and because the installer is unsigned Windows
  SmartScreen still warns when it runs. Until the releases repo and the `RELEASES_REPO_TOKEN` secret exist
  (see "One-time setup: auto-update releases feed" below) the check just reports that no update has been
  published.
- **`nightlyBackup.js`'s `mysqldump`-on-PATH requirement** (see `DatabaseBackupService` in the
  backend repo) is no longer hypothetical now that `BackgroundJobRunner` actually runs it nightly
  - if this PC doesn't have the MySQL/MariaDB command-line client installed, check the log
  (`File > Open logs folder`) rather than assuming backups are happening silently.

### Resolved in Phase 12 (backend fixes in `urban-dry-clean-crm-node`)

Four gaps listed above as "not fixable from a client-only repo" were closed on the backend side
(PR [#3](https://github.com/kumarrahul2908/urban-dry-clean-crm-node/pull/3)), and this phase
updated the client to actually use two of them:

- **Floating-store accounts can now create Laundry orders.** `laundry_orders_create` accepts a
  `store_id` the same way `pos_orders_create` already did. `NewLaundryOrderWindow` no longer blocks
  the form for a floating-store account - it shows the same store picker `NewOrderWindow` already
  had, and sends the chosen store's id.
- **Laundry workshop items are now state-gated like piece items.** `workshop_queue`'s
  `laundry_in_progress` now exposes `workshop_status` (the raw `workshop_items.status` column), so
  `WorkshopItemActionsWindow` gates Start/Complete Processing for a Laundry item exactly the way it
  already did for piece items, instead of leaving them always enabled.
- **`laundry_orders_create` now resolves the batch rate server-side** from the price list, instead
  of trusting the client-supplied `rate`. No client change was needed - `NewLaundryOrderWindow`
  already only ever sent the price-list-resolved rate - but this is worth knowing if the API is
  ever called from anywhere else.
- **The `rate_override` permission-check gap in `priceLine()` is fixed** - it's no longer honored
  without `manual_override: true`. `NewOrderWindow` was already careful to never exercise the old
  gap, so no client change was needed here either.

### Resolved in Phase 13

- **The New Order / New Laundry Order estimate now includes tax and the urgent-level surcharge**,
  not just subtotal and discount - see the Phase 13 row above. A server-side discount cap (a
  counter user's permission-limited max discount) still isn't replicated client-side, so the
  estimate can still differ from the real total in that one specific case.
- **Admin and WhatsApp admin are no longer "not achievable from this app."** Both needed new
  backend mobile API routes first (`/api/mobile/admin_*`, `/api/mobile/wa_*` in
  `urban-dry-clean-crm-node`, mirroring the existing web pages' validation and permission gating
  exactly), which this phase added alongside the client screens - see the Phase 13 row above for
  what's actually on screen now.
