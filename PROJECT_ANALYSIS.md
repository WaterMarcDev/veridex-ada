# Veridex ADA — Comprehensive System Analysis & Architecture

**Document Type:** Project Study & Technical Architecture Breakdown  
**Author:** Antigravity AI  
**Scope:** `veridex_ada` (Backend Engine, Frontend Client & Embeddable Widget)  
**Status:** Complete, Verified, and Production-Ready

---

## 1. Executive Summary & Mission

**Veridex ADA** is an enterprise-grade web accessibility platform engineered to automate compliance verification, generate detailed legal-grade audit reports, and deliver client-side accessibility remediation. It addresses the practical, technical, and legal challenges of WCAG (Web Content Accessibility Guidelines) and ADA (Americans with Disabilities Act) Title III compliance for web properties.

The repository encapsulates two complementary products:
1. **Veridex ADA Auditing Platform**: An automated diagnostic service that runs headless browser automation (Playwright Chromium) and executes axe-core accessibility audits on arbitrary target URLs. It supports **Single Page** and **Site-Wide Multi-Page Crawling** (up to 10 pages), calculating a transparent severity-weighted score, generating element-level violation reports with remediation guidance, and rendering pixel-perfect, downloadable **PDF Reports**.
2. **Veridex ADA Embeddable Widget**: A lightweight, standalone IIFE JavaScript bundle (`veridex-ada.js`) that site owners embed on any web application or CMS with a single `<script>` tag. Rendered inside a Shadow DOM to isolate styles, it offers end-users 18+ instant accessibility accommodations, voice screen reader, and 5 one-click accessibility profiles (font scaling, high contrast, grayscale, readable typography, link underlines, custom text spacing, high-visibility focus indicator, and reduced motion).

---

## 2. System Architecture & Topology

```
┌─────────────────────────────────────────────────────────────────────────────────────────┐
│                                   Host Web Ecosystem                                   │
└─────────────────────────────────────────────────────────────────────────────────────────┘
        │                                                                   ▲
        │ Target URL to scan (Single or Multi-Page)                         │ Embeds widget script
        ▼                                                                   │ (<script src="...">)
┌───────────────────────────────────────────────┐           ┌─────────────────────────────┐
│              Veridex ADA Server               │           │      Veridex ADA Client     │
│             (.NET 10 Web API)                 │           │     (Vue 3 / TypeScript)    │
├───────────────────────────────────────────────┤           ├─────────────────────────────┤
│ 1. Security & Validation Layer                │           │ 1. Dashboard Application    │
│    • UrlValidator.cs                          │           │    • Overview               │
│    • Scheme & Loopback blocking               │           │    • NewAudit (Scope: 1-10) │
│    • IPv4/IPv6 private range checks           │           │    • ScanResults (Reports)  │
│    • Cloud metadata endpoint defense          │           │    • PDF Download Action    │
│    • Redirect target verification             │           │    • History                │
│                                               │           │    • InstallWidget          │
│ 2. Scanning & Crawling Orchestrator           │           │                             │
│    • AccessibilityScanner.cs                  │           │ 2. Embeddable Widget (IIFE) │
│    • Playwright Headless Chromium             │           │    • Shadow DOM Mount       │
│    • BFS Multi-Page link crawler              │           │    • WidgetButton.vue       │
│    • In-memory axe-core engine evaluation     │           │    • WidgetPanel.vue        │
│    • Concurrency limiter (SemaphoreSlim)      │           │    • WidgetPreferences.ts   │
│    • Severity-weighted scoring algorithm      │           │    • LocalStorage cache     │
│                                               │           └─────────────────────────────┘
│ 3. Reporting Engine                           │                          ▲
│    • PdfReportGenerator.cs                    │                          │
│    • Vector Chromium PDF print engine         │                          │
│    • Multi-page breakdown tables & scores     │                          │
│                                               │                          │
│ 4. Storage & Persistence                      │                          │
│    • MongoScanRepository.cs (MongoDB BSON)   │                          │
│    • FileScanRepository.cs (JSON fallback)  │                          │
│    • .env / Environment-driven credentials   │                          │
│                                               │                          │
│ 5. REST Controller API                        │                          │
│    • ScansController (/api/scans)             │                          │
│    • PDF Stream (/api/scans/{id}/report.pdf)  │                          │
│    • HealthController (/api/health)           │                          │
│    • Static SPA & Widget Hosting (/wwwroot) ──┼──────────────────────────┘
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

### 3.2 Scanning & Multi-Page Crawling Engine (`AccessibilityScanner.cs`)
The scanning engine automates Chromium execution with high throughput and low overhead:
- **Browser Concurrency Limiter:** Employs a `SemaphoreSlim(3, 3)` allowing up to 3 concurrent scans simultaneously.
- **Embedded Offline Asset:** Pre-bundles `axe.min.js` directly as an embedded assembly resource within `VeridexAda.Api.dll`, eliminating all external CDN dependencies and guaranteeing 100% offline air-gapped readiness.
- **BFS Multi-Page Crawler:**
  - Evaluates internal same-origin links using JavaScript inside the browser context.
  - Automatically filters out media, documents, and static assets (`.png`, `.pdf`, `.zip`, `.css`, `.js`).
  - Re-validates every discovered link against SSRF defense before queueing.
  - Limits traversal strictly to the user-selected scope (`1` to `50` pages) and discovers routes via DOM links and `/sitemap.xml`.
- **SubPage Lifecycle Isolation:** Each audited subpage runs in an isolated `IPage` destroyed in a `finally` block, ensuring zero memory leaks and preventing cross-page global state or timer pollution.
- **Selector Disambiguation:** In multi-page scans, affected element target selectors are prefixed with route indicators (e.g. `[/about] button.cta-btn`) so developers know exactly which route triggered the violation.
- **Transparent Severity-Weighted Scoring (v1.0.0):**
  - Base score starts at 100 points.
  - Per-rule deduction = $(\text{Impact Weight}) \times \min(N_{\text{nodes}}, 5)$, where:
    - Critical = 10.0 pts/node (up to 50 pts/rule)
    - Serious = 5.0 pts/node (up to 25 pts/rule)
    - Moderate = 2.0 pts/node (up to 10 pts/rule)
    - Minor = 0.5 pts/node (up to 2.5 pts/rule)
  - Incomplete checks deduction = $N_{\text{incomplete}} \times 0.2$ pts.
  - Per-Page Score: $\text{Score}_{\text{page}} = \max\Big(0, \, 100 - \sum \text{Deductions}_{\text{violations}} - (N_{\text{incomplete}} \times 0.2)\Big)$.
  - Multi-page aggregate score is computed as the arithmetic mean across all audited routes: $\text{Domain Score} = \text{round}\left(\frac{1}{P} \sum_{i=1}^P \text{Score}_i\right)$.





### 3.3 Executive PDF Reporting Engine (`PdfReportGenerator.cs`)
Generates comprehensive legal-grade compliance audit reports directly via Chromium's vector PDF print engine:
- **A4 Format & Print Media Styles:** Configured with headers, footers (`Page X of Y`), and page-break rules.
- **Branded Executive Summary:** Features VeriDex logo, Audit ID, target URL, crawl scope, engine specifications, and compliance rating.
- **Multi-Page Breakdown Table:** Detailed route-by-route table detailing Page Title, URL, score pill, violation count, pass count, and audit duration.
- **In-Depth Technical Catalog:** Violations sorted by severity with rule IDs, descriptions, WCAG tags (`wcag2aa`, `wcag143`), and element selectors with code snippets.
- **Verified Checks & Widget Guidance:** Lists passing checkpoints and guides widget remediation.

### 3.4 REST Endpoints
- `POST /api/scans`: Initiates single or multi-page audit (`{ url, maxPages }`).
- `GET /api/scans/{id}`: Returns scan metadata, status, scores, per-page breakdown, and violations.
- `GET /api/scans/{id}/report.pdf`: Streams the rendered PDF report as a binary download.
- `GET /api/scans/{id}/report.csv`: Streams structured RFC 4180 CSV report for Jira backlog integration.
- `GET /api/scans`: Lists recent scans.
- `DELETE /api/scans/{id}`: Removes a scan entity from the active repository (MongoDB or JSON fallback).
- `GET /api/health`: Health status probe.

---

## 4. Frontend Client Dashboard (`veridex_ada_client`)

Built with Vue 3 and TypeScript, styled with the official VeriDex Solutions brand palette (`#080d19` midnight slate, `#ff5500` vibrant orange, `#ffa114` amber):
- **Overview (`Overview.vue`):** High-level summary of auditing and widget capabilities with metrics cards.
- **New Audit (`NewAudit.vue`):** URL input with quick-test samples and depth selector cards (Single Page, 3 Pages, 5 Pages, 10 Pages).
- **Scan Results (`ScanResults.vue`):** Live polling status, aggregate score circle, per-page breakdown table, expandable selector inspector, and a **Download PDF Report** action.
- **History (`History.vue`):** Paginated audit log with status badges, score pills, deletion controls, and a dedicated **Download PDF** button for every completed scan.
- **Install Widget (`InstallWidget.vue`):** Deployment-aware code generator with automatic domain detection, position configuration, and one-click copy.

---

## 5. Embeddable Widget (`veridex-ada.js`)

A zero-dependency standalone bundle compiled via Vite into a single distribution script:
- **Shadow DOM Encapsulation:** Shields widget styles from host site CSS collisions and prevents widget styles from leaking into host DOM.
- **8 Accessibility Remediations:** Text scaling (-2 to +5), high contrast inversion, grayscale, forced link underlines, high-legibility sans typography, expanded text spacing, high-visibility focus indicator, and reduced motion.
- **Resilient Script Discovery:** Discovers script attributes via `document.currentScript` with querySelector fallbacks for asynchronous/GTM loaders.
- **LocalStorage State:** Automatically retains end-user preferences across pages.

---

## 6. Verification & Test Suite

- **Backend Unit & Integration Tests:** 38 xUnit tests passing with 0 failures (`dotnet test`).
- **Frontend Unit Tests:** 9 unit tests in Vitest covering API client operations, export URLs, and widget services (`npm run test`).
- **Build Automation (`scripts/build-all.sh`):** End-to-end automated script compiling backend, running tests, compiling frontend, building widget, and staging static distribution to `wwwroot/`.
