# Veridex ADA - Project Status

**Status:** COMPLETE, FULLY TESTED, AND PRODUCTION-READY (`ui-admin-dashboard` branch)

## Summary

Veridex ADA is an enterprise website accessibility auditing platform with site-wide crawling, user-scoped MongoDB persistence, live scan & export progress tracking, detailed PDF/CSV reporting, and an embeddable remediation widget with telemetry and admin domain governance.

- **Backend (.NET 10):** JWT Bearer + rotating refresh-token authentication (`AuthService`), PBKDF2 password hashing, seeded administrator bootstrap, user-scoped audit storage (`ScanService`), live in-memory scan progress (`ScanProgressTracker`), Playwright + embedded offline `axe-core` scanning, BFS multi-page crawler (up to 50 pages with `/sitemap.xml` discovery), standards filtering (WCAG 2.1 AA, WCAG 2.2 AA, Section 508), SSRF defense, Chromium vector PDF + RFC 4180 CSV export engines, widget telemetry & domain blocking cache (`WidgetAccessCache`).
- **Frontend Dashboard (Vue 3 + TypeScript):** Rebranded VeriDex visual identity (`VD / VeriDex` logo, `#0e0a09` / `#15100f` espresso-obsidian surfaces, `#c64e27` terracotta copper, `#d4a359` antique gold, `Cormorant Garamond` + `Plus Jakarta Sans` + `IBM Plex Mono`), authentication gate (`Login.vue`), single-page or 50-page crawl scope selection (`NewAudit.vue`), live stage/page scan progress (`ScanResults.vue`), streaming 2-stage PDF/CSV download progress (`DownloadProgressBar.vue`), private per-user scan history (`History.vue`), `data-site-key` snippet generator + live site telemetry (`InstallWidget.vue`), and Admin Governance dashboard (`AdminDashboard.vue`).
- **Embeddable Widget (IIFE):** Standalone Shadow DOM bundle (`veridex-ada.js`, ~106 KB) providing 18+ instant accommodations, voice screen reader, and 5 accessibility profiles, plus automatic `data-site-key` config verification, admin domain-block enforcement, and non-blocking telemetry (`WidgetTelemetry.ts`).
- **Mobile & Desktop Client (`veridex_ada_app`):** Feature-complete Flutter client matching auth, per-user scans, live scan progress banner, streaming download progress, `data-site-key` widget installation & analytics, Admin Governance tab, and matching terracotta/espresso branding.
- **Storage & Persistence:** Durable MongoDB persistence (`MongoScanRepository`, `MongoUserRepository`, `MongoWidgetRepository`) surviving redeployments, with automatic local/in-memory fallbacks when `MONGODB_URI` is unset.
- **Documentation:** Updated `README.md`, `MANUAL.md`, `PROJECT_STATUS.md`, `PROJECT_ANALYSIS.md`, `APPROACH_AND_METHODOLOGY.md` (+ PDF), `criterion.md` (+ PDF), and `licenses.md`.
- **Test Verification:** `41/41` backend xUnit tests passing + `9/9` Vitest web tests passing + `5/5` Flutter tests & `flutter analyze` passing.

---

## What's Built & Verified

### Backend (`veridex_ada_server/`)
- **API & Auth (`AuthController`, `AuthService`, `Program.cs`):** JWT access tokens, rotating hashed refresh tokens, user registration/login, admin seeding via `.env`, `[Authorize]` ownership checks on `/api/scans`.
- **Scanning & Live Progress (`AccessibilityScanner`, `ScanService`, `ScanProgressTracker`):** Detached background execution (`CancellationToken.None` + 10m timeout), automatic browser reconnect on disconnect, BFS crawler with `/sitemap.xml` discovery, subpage lifecycle isolation, in-memory `axe-core` caching, and thread-safe monotonic live progress reporting.
- **Widget & Admin Governance (`WidgetController`, `AdminController`, `WidgetAccessCache`):** Public `/api/widget/config` & `/api/widget/telemetry` endpoints with cached domain block checks and `/api/admin/*` user & widget-site controls.
- **Reporting (`PdfReportGenerator`, `ScansController`):** Vector A4 PDF reports + RFC 4180 CSV exports with `Content-Length` headers for streaming download progress.
- **Security (`UrlValidator`):** Multi-layer SSRF defense (loopback, RFC 1918 private subnets, carrier-grade NAT, link-local, cloud metadata, redirect validation).
- **Tests:** 41 passing xUnit unit & integration tests.

### Frontend & Widget (`veridex_ada_client/`)
- **SPA Views:** `Overview.vue`, `Login.vue`, `NewAudit.vue`, `ScanResults.vue`, `History.vue`, `InstallWidget.vue`, `AdminDashboard.vue`, `Methodology.vue`.
- **Brand Assets:** `public/veridex-logo.png`, `public/favicon.png`, synced alongside built SPA & `veridex-ada.js` into `VeridexAda.Api/wwwroot/`.
- **Tests:** 9 passing Vitest unit tests (`npm.cmd run test:run`) and clean `vue-tsc --noEmit` + Vite SPA + Widget builds.

---

## Verification Commands

```bash
# Backend Tests (41 passed, 0 failed)
cd veridex_ada_server && dotnet test

# Frontend Tests (9 passed, 0 failed) & Production Build
cd veridex_ada_client && npm run test:run && npm run build

# Full Monorepo Build & Staging
./scripts/build-all.sh
```
