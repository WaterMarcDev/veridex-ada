# Veridex ADA - Project Status

**Status:** ✅ **COMPLETE, FULLY TESTED, AND PRODUCTION-READY**

## Summary

Veridex ADA is a complete, enterprise-grade accessibility auditing platform with site-wide crawling, detailed PDF report generation, and an embeddable client-side remediation widget.

- ✅ **Backend (.NET 10)**: Playwright + embedded offline axe-core scanning (zero CDN dependency), BFS multi-page crawler with `/sitemap.xml` discovery, standards filtering (WCAG 2.1 AA, WCAG 2.2 AA, Section 508), SSRF defense, Chromium vector PDF + RFC 4180 CSV export engines.
- ✅ **Frontend Dashboard (Vue 3 + TypeScript)**: VeriDex Solutions brand design, scope selection (1 to 10 pages), multi-page breakdown table, expandable selector inspector, and on-demand PDF report download from Results and History views.
- ✅ **Embeddable Widget (IIFE)**: Zero-dependency Shadow DOM bundle (`veridex-ada.js`, ~103KB) providing 18+ instant user accommodations, built-in voice screen reader, and 5 one-click accessibility profiles with LocalStorage persistence.
- ✅ **Storage & Persistence**: Durable MongoDB persistence (`MongoScanRepository`, configured via `MONGODB_URI` / `MONGODB_DB`) surviving redeployments, with automatic `FileScanRepository` fallback and legacy JSON migration.
- ✅ **Documentation**: Updated `README.md`, `MANUAL.md`, `PROJECT_STATUS.md`, `PROJECT_ANALYSIS.md`, `APPROACH_AND_METHODOLOGY.md`, `criterion.md`, and `licenses.md`.
- ✅ **Automated Build System**: `scripts/build-all.sh` builds and stages the entire platform into a single-executable deployment.
- ✅ **Test Verification**: 38/38 backend tests passing + 9/9 Vitest client tests passing.

---

## What's Built & Verified

### Backend (`veridex_ada_server/`)
- **API**: ASP.NET Core Web API with CORS and SPA static fallback support.
- **Scanning & Crawling Engine**: `AccessibilityScanner` with BFS same-origin crawler, subpage lifecycle isolation, and in-memory axe-core caching.
- **PDF Reporting Engine**: `PdfReportGenerator` generating vector A4 PDF reports with executive summary, scorecard, multi-page breakdown table, and technical violation catalog.
- **Security**: `UrlValidator` with multi-layer SSRF protection (loopback, private IPv4/IPv6, carrier-grade NAT, cloud metadata).
- **Storage**: `MongoScanRepository` (`MongoDB.Driver` 3.14) with automatic index creation, legacy JSON import, and `FileScanRepository` fallback.
- **Scoring**: Severity-weighted algorithm (v1.0.0) with multi-page route averaging.
- **Tests**: 38 passing unit and integration tests (URL SSRF validation, multi-page crawling, PDF layout, CSV reporting, MongoDB BSON serialization & file repository).

### Frontend Dashboard (`veridex_ada_client/src/`)
- **Views**:
  - `Overview.vue`: Platform summary with VeriDex brand styling and vector icons.
  - `NewAudit.vue`: Target URL submission with interactive audit depth selector (Single Page, 3 Pages, 5 Pages, 10 Pages).
  - `ScanResults.vue`: Live polling status, aggregate score circle, multi-page breakdown table, selector inspector, and top-header "Download PDF Report" action.
  - `History.vue`: Complete audit log with status badges, score indicators, deletion controls, and direct "Download PDF" action per scan.
  - `InstallWidget.vue`: Dynamic origin detection, floating dock positioning, and one-click snippet copy.
- **Brand System**: Official VeriDex logo, high-res favicon, midnight slate palette (`#080d19`), and vibrant orange accents (`#ff5500`).

### Embeddable Widget (`veridex_ada_client/src/widget/`)
- **Standalone Bundle**: Output to `dist/widget/veridex-ada.js` (114 KB minified).
- **Shadow DOM Isolation**: Prevents host CSS conflicts.
- **18+ User Controls & 5 Profiles**: Web Speech screen reader, focus ruler, big cursor, 5 one-click profiles (Seizure, Vision, ADHD, Dyslexia, Motor), text scaling, contrast inversion, grayscale, forced underlines, sans typography, text spacing, heading tags, left align, focus indicators, reduced motion, hide media.
- **Resilient Loader**: Supports synchronous, asynchronous, deferred, and Google Tag Manager (GTM) script injection.

---

## Build & Test Status

```bash
# Backend Tests (38 passed, 0 failed)
dotnet test

# Frontend Unit Tests (9 passed, 0 failed)
npm run test

# Full Monorepo Build & Staging
./scripts/build-all.sh
```

---

## Deployment & Running

### Single-Port Unified Hosting
Run the backend with:
```bash
cd veridex_ada_server/src/VeridexAda.Api
dotnet run
```
Both the REST API, Frontend Dashboard, and Widget script are served on `http://localhost:5000`:
- **Dashboard:** `http://localhost:5000/`
- **New Audit:** `http://localhost:5000/audit`
- **Audit History:** `http://localhost:5000/history`
- **Widget Script:** `http://localhost:5000/widget/veridex-ada.js`
- **PDF Download:** `http://localhost:5000/api/scans/{id}/report.pdf`
- **CSV Download:** `http://localhost:5000/api/scans/{id}/report.csv`
