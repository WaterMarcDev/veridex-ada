# Veridex ADA — Comprehensive System Analysis & Architecture

**Document Type:** Project Study & Technical Architecture Breakdown  
**Author:** VeriDex Solutions Engineering  
**Scope:** `veridex-ada` (Backend Engine, Auth & Admin API, Frontend Client & Embeddable Widget)  
**Status:** Complete, Verified, and Production-Ready (`ui-admin-dashboard`)

---

## 1. Executive Summary & Mission

**Veridex ADA** is an enterprise-grade web accessibility platform engineered to automate compliance verification, generate detailed legal-grade audit reports, and deliver client-side accessibility remediation. It addresses the practical, technical, and legal challenges of WCAG (Web Content Accessibility Guidelines) and ADA (Americans with Disabilities Act) Title III compliance for web properties.

The repository encapsulates two complementary products:
1. **Veridex ADA Auditing Platform**: An automated diagnostic service that runs headless browser automation (Playwright Chromium) and executes `axe-core` accessibility audits on target URLs. It enforces user-scoped JWT authentication, supports **Single Page** and **Site-Wide Multi-Page Crawling** (up to 50 pages with `/sitemap.xml` discovery), exposes live stage/page scan progress, calculates a transparent severity-weighted score, generates element-level violation reports, and exports downloadable **PDF** and **CSV** reports with streaming progress.
2. **Veridex ADA Embeddable Widget**: A lightweight, standalone IIFE JavaScript bundle (`veridex-ada.js`, ~106 KB) embedded with `data-site-key` on customer websites. Rendered inside a Shadow DOM to isolate styles, it verifies domain access against the Admin Governance blocklist (`GET /api/widget/config`), sends privacy-safe telemetry (`POST /api/widget/telemetry`), and offers visitors 18+ accessibility accommodations, voice screen reader, and 5 one-click profiles.

---

## 2. System Architecture & Topology

```
┌─────────────────────────────────────────────────────────────────────────────────────────┐
│                                   Host Web Ecosystem                                    │
└─────────────────────────────────────────────────────────────────────────────────────────┘
        │                                                                   ▲
        │ Target URL to scan (Single or Multi-Page)                         │ Embeds widget script
        ▼                                                                   │ (<script src="..." data-site-key="...">)
┌───────────────────────────────────────────────┐           ┌─────────────────────────────┐
│              Veridex ADA Server               │           │      Veridex ADA Client     │
│             (.NET 10 Web API)                 │           │     (Vue 3 / TypeScript)    │
├───────────────────────────────────────────────┤           ├─────────────────────────────┤
│ 1. Security & Auth Layer                      │           │ 1. Dashboard Application    │
│    • UrlValidator.cs (SSRF & redirect guard)  │           │    • Login & Auth Store     │
│    • AuthService.cs (JWT + Refresh + PBKDF2)  │           │    • Overview               │
│    • [Authorize] ownership & Admin roles      │           │    • NewAudit (1 or 50 pgs) │
│                                               │           │    • ScanResults (Progress) │
│ 2. Scanning, Crawling & Live Progress         │           │    • History (PDF/CSV Bar)  │
│    • AccessibilityScanner.cs & Playwright     │           │    • InstallWidget (Sites)  │
│    • ScanProgressTracker.cs (In-memory live)  │           │    • AdminDashboard         │
│    • BFS crawler + /sitemap.xml discovery     │           │                             │
│    • In-memory axe-core & reconnect guard     │           │ 2. Embeddable Widget (IIFE) │
│                                               │           │    • Shadow DOM + Telemetry │
│ 3. Reporting & Governance                     │           │    • Config & Block Check   │
│    • PdfReportGenerator.cs & CSV export       │           │    • WidgetButton/Panel.vue │
│    • WidgetAccessCache.cs & AdminController   │           │    • WidgetPreferences.ts   │
│                                               │           └─────────────────────────────┘
│ 4. Storage & Persistence                      │                          ▲
│    • MongoScan / User / Widget Repositories   │                          │
│    • Local/In-Memory fallback repositories    │                          │
│                                               │                          │
│ 5. REST Controller API                        │                          │
│    • AuthController (/api/auth)               │                          │
│    • ScansController (/api/scans)             │                          │
│    • WidgetController (/api/widget)           │                          │
│    • AdminController (/api/admin)             │                          │
│    • HealthController & Static SPA Hosting ───┼──────────────────────────┘
└───────────────────────────────────────────────┘  Serves compiled SPA and widget
```

---

## 3. Backend Deep Dive (`veridex_ada_server`)

### 3.1 Security & SSRF Protection (`UrlValidator.cs`)
To prevent the headless browser from being exploited as a Server-Side Request Forgery (SSRF) proxy against internal cloud infrastructures or local services, `UrlValidator` implements strict multi-tier validation:
- **Protocol Enforcement:** Only `http` and `https` schemes are permitted.
- **Loopback Blocking:** Rejects `localhost`, `127.0.0.1`, `::1`, and equivalent loopback representations.
- **Private IP Range Inspection:** Resolves hostnames via DNS and validates that none of the resulting IP addresses belong to RFC 1918 private subnets (`10.0.0.0/8`, `172.16.0.0/12`, `192.168.0.0/16`), Carrier-Grade NAT (`100.64.0.0/10`), link-local ranges (`169.254.0.0/16`), or IPv6 site/link-local blocks.
- **Cloud Metadata Defense:** Blocks `169.254.169.254` and `metadata.google.internal`.
- **Redirect Validation:** Every redirect destination encountered by Playwright is checked prior to continuing navigation.

### 3.2 Authentication & Authorization (`AuthService.cs`)
- **Password Storage:** PBKDF2 (`PasswordHasher`) salted password hashing.
- **Stateless + Stateful Token Lifecycle:** Short-lived HMAC-SHA256 JWT access tokens paired with rotating SHA-256 hashed refresh tokens.
- **Bootstrap Admin:** Seeded automatically on startup from `ADMIN_EMAIL` and `ADMIN_PASSWORD` if no admin account exists.
- **Ownership & Role Enforcement:** All `/api/scans` endpoints enforce ownership (`scan.UserId == CurrentUserId` or `admin`); all `/api/admin` endpoints require `admin` role.

### 3.3 Scanning, Crawling & Live Progress (`AccessibilityScanner.cs`, `ScanProgressTracker.cs`)
- **Detached Background Execution & Timeout Guard:** `ScanService` executes scans detached from `HttpContext.RequestAborted` with an internal 10-minute safety timeout and automatic Chromium reconnect if `!_browser.IsConnected`.
- **Browser Concurrency Limiter:** Employs `SemaphoreSlim(3, 3)` allowing up to 3 concurrent scans simultaneously, reporting queue state if all workers are busy.
- **Embedded Offline Asset:** Pre-bundles `axe.min.js` as an embedded assembly resource within `VeridexAda.Api.dll`.
- **BFS Multi-Page Crawler:** Evaluates same-origin internal links plus `/sitemap.xml` discovery, filters static assets, re-validates links for SSRF, isolates each page in a fresh `IPage`, and tags selectors with route prefixes (`[/about] button.cta-btn`).
- **In-Memory Live Progress:** `ScanProgressTracker` maintains monotonic progress (`stage`, `message`, `percent`, `pagesCompleted`, `pagesDiscovered`, `currentUrl`) in memory so `GET /api/scans/{id}` delivers real-time feedback with zero extra MongoDB write load.
- **Transparent Severity-Weighted Scoring (v1.0.0):**
  - Starts at 100 points; per-rule deduction = $(\text{Impact Weight}) \times \min(N_{\text{nodes}}, 5)$ (Critical `10.0`, Serious `5.0`, Moderate `2.0`, Minor `0.5`) plus $N_{\text{incomplete}} \times 0.2$.
  - Multi-page aggregate score averages all crawled route scores: $\text{Domain Score} = \text{round}\left(\frac{1}{P} \sum_{i=1}^P \text{Score}_i\right)$.

### 3.4 Executive Reporting & Admin Governance
- **`PdfReportGenerator.cs` & CSV Export:** Renders A4 vector PDFs and RFC 4180 CSVs, setting `Response.ContentLength` so web and mobile clients display accurate 2-stage download progress.
- **`WidgetAccessCache.cs` & `AdminController.cs`:** Caches site config & domain block lookups (30s TTL with O(1) version invalidation on block/unblock) and empowers administrators to review usage analytics, suspend/restore users, and block/unblock domains globally or per site key.

### 3.5 REST Endpoints
- **Auth (`/api/auth`):** `POST /register`, `POST /login`, `POST /refresh`, `POST /logout`, `GET /me`
- **Scans (`/api/scans`, `[Authorize]`):** `POST /api/scans`, `GET /api/scans/{id}`, `GET /api/scans/{id}/report.pdf`, `GET /api/scans/{id}/report.csv`, `GET /api/scans`, `DELETE /api/scans/{id}`, `DELETE /api/scans`
- **Widget (`/api/widget`):** `GET /api/widget/config`, `POST /api/widget/telemetry`, `GET /api/widget/my-sites`
- **Admin (`/api/admin`, `[Authorize(Roles = "admin")]`):** `GET /overview`, `GET /users`, `POST /users/{id}/status`, `GET /widget-sites`, `POST /widget-sites/block`, `POST /widget-sites/unblock`
- **Health:** `GET /api/health`

---

## 4. Frontend Client Dashboard (`veridex_ada_client`)

Built with Vue 3 and TypeScript using the rebranded VeriDex editorial palette (`#0e0a09` / `#15100f` espresso-obsidian surfaces, `#c64e27` terracotta copper, `#d4a359` antique gold; `Cormorant Garamond`, `Plus Jakarta Sans`, and `IBM Plex Mono` fonts):
- **Login (`Login.vue`):** Sign-in / registration and persistent JWT + refresh token store (`stores/auth.ts`).
- **Overview (`Overview.vue`):** Executive summary of platform metrics and workflow links.
- **New Audit (`NewAudit.vue`):** Target URL input, compliance standard selector, and scope toggle (Single Page or Full Website up to 50 pages).
- **Scan Results (`ScanResults.vue`):** Resilient 1s polling, live progress bar (`percent`, stage, page counter, current URL, elapsed timer), score breakdown, violation inspector, and streaming PDF/CSV download progress (`DownloadProgressBar.vue`).
- **History (`History.vue`):** Per-user audit log with score indicators, deletion controls, and streaming PDF/CSV exports.
- **Install Widget (`InstallWidget.vue`):** Snippet builder with automatic `data-site-key` injection plus live **My Deployed Websites** telemetry table.
- **Admin Dashboard (`AdminDashboard.vue`):** Platform overview KPIs, user status controls, and live widget domain blocking/unblocking.

---

## 5. Embeddable Widget (`veridex-ada.js`)

A zero-dependency standalone bundle compiled via Vite into a single distribution script:
- **Shadow DOM Encapsulation:** Shields widget styles from host CSS collisions.
- **18+ Accommodations & 5 Profiles:** Voice Screen Reader (Web Speech TTS), Reading Mask, Large Cursor, 5 one-click profiles, text scaling, contrast/grayscale modes, heading highlighter, dyslexia-friendly font, reduced motion, and hide images.
- **Domain Verification & Telemetry (`WidgetTelemetry.ts`):** Verifies host permission on startup (`403`/blocked domains automatically abort or tear down DOM mount) and tracks usage per `data-site-key`.
- **LocalStorage State:** Retains visitor preferences across page visits.

---

## 6. Verification & Test Suite

- **Backend Unit & Integration Tests:** 41 xUnit tests passing with 0 failures (`dotnet test`).
- **Frontend Unit Tests:** 9 unit tests in Vitest covering API client operations, export URLs, and widget services (`npm run test:run`).
- **Build Automation (`scripts/build-all.sh`):** End-to-end automated script compiling backend, running tests, compiling frontend, building widget, and staging static distribution to `wwwroot/`.
