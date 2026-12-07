# Veridex ADA

**Enterprise Website Accessibility Auditing Platform + Multi-Page Crawler + PDF Reporting + Embeddable Remediation Widget**

Veridex ADA is a comprehensive accessibility solution consisting of two integrated products:

1. **Veridex ADA Audit Platform**: An enterprise web application that audits websites for WCAG 2.1 / 2.2 Level A & AA and Section 508 compliance, performs **Single-Page or Site-Wide Multi-Page Crawls** (up to 50 pages with `/sitemap.xml` discovery), aggregates compliance scores, generates in-depth **PDF Reports** and **Structured CSV Backlog Reports**, and tracks historical compliance records using real browser automation (Playwright Chromium) and an embedded offline axe-core accessibility diagnostics engine.

2. **Veridex ADA Widget**: A lightweight, standalone embeddable accessibility interface (`veridex-ada.js`, ~106 KB) that site owners can deploy on any web application or CMS using a single copy-paste `<script>` tag with `data-site-key`. Rendered inside a Shadow DOM to isolate styles, it offers visitors 18+ instant accessibility accommodations, a native Web Speech screen reader, 5 one-click profiles, privacy-safe usage telemetry, and centralized admin domain blocking.

---

## Technology Stack

### Frontend Dashboard & Client
- **Framework**: Vue 3 with TypeScript
- **Build System**: Vite 5
- **Routing**: Vue Router 4
- **Styling**: Editorial dark design system matching the rebranded VeriDex identity (`#0e0a09` espresso-obsidian surfaces, `#c64e27` terracotta copper, `#d4a359` antique gold; `Cormorant Garamond`, `Plus Jakarta Sans`, and `IBM Plex Mono` typography)
- **Testing**: Vitest with Happy-DOM

### Backend & Scanning Engine
- **Runtime**: .NET 10 (C#)
- **Web API**: ASP.NET Core
- **Browser Automation**: Microsoft Playwright for Chromium
- **Auditing Core**: axe-core accessibility engine (bundled as embedded assembly resource for zero network overhead and 100% offline air-gapped readiness)
- **PDF Engine**: Chromium print pipeline generating vector A4 PDF reports
- **Testing**: xUnit + FluentAssertions (41 unit & integration tests)

### Auth, Storage & Persistence
- **Authentication**: JWT Bearer access tokens + rotating hashed refresh tokens (`AuthController`, `AuthService`), PBKDF2 password hashing, automatic admin account seeding (`ADMIN_EMAIL` / `ADMIN_PASSWORD`), and user-scoped audit history
- **Primary Database**: MongoDB persistence (`MongoScanRepository`, `MongoUserRepository`, `MongoWidgetRepository`) configured via `.env` / environment variables (`MONGODB_URI`, `MONGODB_DB`), preserving audit history, user accounts, and widget telemetry across all redeployments
- **Fallback Storage**: Thread-safe file/in-memory repositories automatically used when `MONGODB_URI` is not set

---

## Quick Start

### Prerequisites
- Node.js 18+ and npm
- .NET SDK 10.0+
- PowerShell or Playwright CLI (for Chromium browser installation)

### Single-Command Build & Staging

```bash
# Build backend, test suite, dashboard, and widget into wwwroot/
./scripts/build-all.sh
```

### Install Playwright Browsers (One-Time Setup)

```bash
pwsh veridex_ada_server/src/VeridexAda.Api/bin/Release/net10.0/playwright.ps1 install chromium
```

### Configure Storage (MongoDB Recommended for Production)

Copy `.env.example` to `.env` (gitignored) or export environment variables on your host:

```bash
cp .env.example .env
# Set MONGODB_URI, MONGODB_DB, JWT_SECRET, ADMIN_EMAIL, and ADMIN_PASSWORD in .env
```

When `MONGODB_URI` is provided, scans, users, and widget telemetry persist in MongoDB (`ada_tool_veridex`). If omitted, the server falls back to local file/in-memory repositories.

### Launch the Platform

```bash
cd veridex_ada_server/src/VeridexAda.Api
dotnet run
```

The unified API server hosts both the REST API, the Frontend SPA Dashboard, and the Widget:
- **Dashboard:** [http://localhost:5000/](http://localhost:5000/)
- **New Audit:** [http://localhost:5000/audit](http://localhost:5000/audit)
- **Audit History:** [http://localhost:5000/history](http://localhost:5000/history)
- **Widget Script:** [http://localhost:5000/widget/veridex-ada.js](http://localhost:5000/widget/veridex-ada.js)
- **PDF Report Download:** [http://localhost:5000/api/scans/{id}/report.pdf](http://localhost:5000/api/scans/{id}/report.pdf)
- **CSV Report Download:** [http://localhost:5000/api/scans/{id}/report.csv](http://localhost:5000/api/scans/{id}/report.csv)

### Development Mode (Hot Reload)

**Terminal 1 - Backend API:**
```bash
cd veridex_ada_server/src/VeridexAda.Api
dotnet run
```

**Terminal 2 - Frontend Dashboard:**
```bash
cd veridex_ada_client
npm run dev
```

- Frontend dev server: [http://localhost:5173](http://localhost:5173)  
- Backend API server: [http://localhost:5000](http://localhost:5000)

---

## Key Features

### Audit Platform
- **Site-Wide Multi-Page Crawling:** Choose between **Single Page** or **Full Website Crawl (up to 50 Pages)** with automatic `/sitemap.xml` ingestion.
- **Compliance Standards Selection:** Choose target standards: **WCAG 2.1 Level AA**, **WCAG 2.2 Level AA**, **Section 508**, or Comprehensive (All Rules).
- **BFS Internal Link Crawler:** Automatically discovers internal same-origin links, filters out static media/documents, and validates every subpage against SSRF security policies.
- **Axe-Core Performance Caching:** Pre-caches axe-core scripts in memory at server startup to eliminate per-page external CDN network latency.
- **SubPage Lifecycle Isolation:** Each audited subpage executes in a fresh `IPage` context and is destroyed immediately after scanning, ensuring zero DOM memory leaks and preventing cross-page JavaScript state pollution.
- **Disambiguated Violations:** Target element CSS selectors are tagged with page routes (e.g. `[/about] button.cta-btn`) for multi-page precision.
- **Heuristic Compliance Scoring:** Transparent scoring (0-100) reflecting WCAG Level A & AA adherence with per-page and domain-wide averages.
- **In-Depth PDF Reports:** Instant vector A4 PDF export available via `GET /api/scans/{id}/report.pdf` or directly from the Scan Results and History dashboards.
- **Live Scan Progress & Non-Blocking Polling:** Real-time in-memory `ScanProgressTracker` exposes stage milestones (single-page) and `pagesCompleted / pagesDiscovered` progress (multi-page crawls), paired with resilient 1s client polling.
- **Two-Stage Report Download Progress:** Streaming PDF and CSV downloads track generation wait and real-time byte transfer progress via `Content-Length`.
- **JWT User Isolation & Admin Governance:** Authenticated accounts get private audit archives; administrators can inspect platform telemetry, user accounts, and active widget deployments, and block/unblock widget rendering on specific domains.

### Embeddable Widget (`veridex-ada.js`)
- **Zero-Dependency Integration:** Deploy on any site with a single `<script>` snippet.
- **Shadow DOM Isolation:** Shields widget UI and styles from host CSS interference.
- **18+ Accessibility Remediations & 5 Profiles:**
  - **Assistive Reading:** Voice Screen Reader (Web Speech TTS, 4 speeds, click-to-read), Reading Mask / Focus Ruler, High-Contrast Large Cursor
  - **5 One-Click Profiles:** Seizure Safe, Vision Impaired, ADHD Friendly, Cognitive & Dyslexia, and Motor Skills
  - **Typography & Layout:** Text scaling (-2 to +5), Dyslexia sans font, Heading hierarchy tags (`h1`-`h6`), Force left-align, Forced link underlines, Line & letter spacing
  - **Visual Accommodations:** High-contrast inversion, Grayscale mode, High-visibility focus outline, Motion suppression, Hide distracting media
- **Preference Persistence:** Stores user selections in `localStorage` across page visits.
- **Structured CSV Backlog Export & SSRF Defenses:** Instant RFC 4180 CSV export via `GET /api/scans/{id}/report.csv` and multi-tier SSRF blocking (localhost, loopbacks, RFC 1918 private subnets, carrier-grade NAT, link-local, cloud metadata `169.254.169.254`).

---

## Widget Integration Snippet

Generate and copy your embed snippet from the **"Install Widget"** section of the dashboard:

```html
<!-- VeriDex ADA Accessibility Widget -->
<script
  src="https://YOUR-DOMAIN.com/widget/veridex-ada.js"
  data-api-base="https://YOUR-DOMAIN.com"
  data-site-key="vk_live_your_account_site_key"
  data-position="bottom-right"
  defer
></script>
<!-- End VeriDex ADA Accessibility Widget -->
```

---

## Automated Test Verification

### Backend Tests
```bash
cd veridex_ada_server
dotnet test
```
**41 automated tests** covering:
- URL validation and multi-tier SSRF protection
- JWT authentication, rotating refresh tokens, widget telemetry, domain blocking, and `ScanProgressTracker`
- MongoDB BSON serialization round-trips & `FileScanRepository` CRUD persistence
- Multi-page report HTML, PDF/CSV generation, and health probe endpoints

### Frontend Tests
```bash
cd veridex_ada_client
npm run test
```
**9 unit tests** covering API client routing, PDF/CSV export URLs, and Shadow DOM widget component services.

---

## Documentation Links

- **[APPROACH_AND_METHODOLOGY.md](APPROACH_AND_METHODOLOGY.md)** ([PDF](APPROACH_AND_METHODOLOGY.pdf)): Guide to our auditing approach, compliance standards (ADA, WCAG 2.1/2.2, Section 508), and scoring methodology
- **[MANUAL.md](MANUAL.md)**: Step-by-step deployment and operational manual
- **[PROJECT_ANALYSIS.md](PROJECT_ANALYSIS.md)**: Technical architecture, security threat model, and crawl algorithms
- **[PROJECT_STATUS.md](PROJECT_STATUS.md)**: Verification milestones and deliverable checklist
- **[veridex_ada_app](../veridex_ada_app)**: Cross-platform Flutter mobile & desktop client with full feature parity and PDF reports
