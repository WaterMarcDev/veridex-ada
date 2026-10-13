# Veridex ADA — Comprehensive System Analysis & Architecture

**Document Type:** Project Study & Technical Architecture Breakdown  
**Author:** Antigravity AI  
**Scope:** `veridex_ada` (Backend Engine, Frontend Client & Embeddable Widget)

---

## 1. Executive Summary & Mission

**Veridex ADA** is a dual-offering web accessibility platform engineered to automate compliance verification and deliver client-side accessibility remediation. It addresses the practical and legal challenges of WCAG (Web Content Accessibility Guidelines) and ADA (Americans with Disabilities Act) compliance for web properties.

The repository encapsulates two complementary products:
1. **Veridex ADA Auditing Platform**: An automated diagnostic service that runs headless browser automation (Playwright Chromium) and executes axe-core accessibility audits on arbitrary target URLs, calculating a transparent severity-weighted score and generating element-level violation reports with remediation guidance.
2. **Veridex ADA Embeddable Widget**: A lightweight, standalone IIFE JavaScript bundle (`veridex-ada.js`) that site owners embed on any web application or CMS with a single `<script>` tag. Rendered inside a Shadow DOM to isolate styles, it offers end-users 8 instant accessibility modifications (font scaling, high contrast, grayscale, readable typography, link underlines, custom text spacing, high-visibility focus indicator, and reduced motion).

---

## 2. System Architecture & Topology

```
┌─────────────────────────────────────────────────────────────────────────────────────────┐
│                                   Host Web Ecosystem                                   │
└─────────────────────────────────────────────────────────────────────────────────────────┘
        │                                                                   ▲
        │ Target URL to scan                                                │ Embeds widget script
        ▼                                                                   │ (<script src="...">)
┌───────────────────────────────────────────────┐           ┌─────────────────────────────┐
│              Veridex ADA Server               │           │      Veridex ADA Client     │
│             (.NET 11 Web API)                 │           │     (Vue 3 / TypeScript)    │
├───────────────────────────────────────────────┤           ├─────────────────────────────┤
│ 1. Security & Validation Layer                │           │ 1. Dashboard Application    │
│    • UrlValidator.cs                          │           │    • Overview               │
│    • Scheme & Loopback blocking               │           │    • NewAudit               │
│    • IPv4/IPv6 private range checks           │           │    • ScanResults (Reports)  │
│    • Cloud metadata endpoint defense          │           │    • History                │
│    • Redirect target verification             │           │    • InstallWidget          │
│                                               │           │                             │
│ 2. Scanning Orchestrator                      │           │ 2. Embeddable Widget (IIFE) │
│    • AccessibilityScanner.cs                  │           │    • Shadow DOM Mount       │
│    • Playwright Headless Chromium             │           │    • WidgetButton.vue       │
│    • In-memory axe-core engine evaluation     │           │    • WidgetPanel.vue        │
│    • Concurrency limiter (SemaphoreSlim)      │           │    • WidgetPreferences.ts   │
│    • Severity-weighted scoring algorithm      │           │    • LocalStorage cache     │
│                                               │           └─────────────────────────────┘
│ 3. Storage & Persistence                      │                          ▲
│    • FileScanRepository.cs                    │                          │
│    • JSON file per scan (data/*.json)         │                          │
│    • Thread-safe file locks                   │                          │
│                                               │                          │
│ 4. REST Controller API                        │                          │
│    • ScansController (/api/scans)             │                          │
│    • HealthController (/api/health)           │                          │
│    • Static File Hosting (/widget/*.js) ──────┼──────────────────────────┘
└───────────────────────────────────────────────┘  Distributes compiled widget
```

---

## 3. Backend Deep Dive (`veridex_ada_server`)

### 3.1 Technology Stack
- **Runtime & Framework:** .NET 11, ASP.NET Core Web API
- **Browser Automation:** Microsoft Playwright 1.49.0 (Chromium headless)
- **Accessibility Testing Core:** axe-core 4.10.2
- **Testing:** xUnit 2.8.2, FluentAssertions 6.12.0
- **Storage:** File-based JSON persistence

### 3.2 Directory & Component Layout
```
veridex_ada_server/
├── VeridexAda.slnx
├── src/VeridexAda.Api/
│   ├── Configuration/
│   │   └── VeridexConfiguration.cs      # App settings mapping (CORS, Paths, URLs)
│   ├── Contracts/
│   │   ├── ErrorResponse.cs             # Standardized error payload
│   │   ├── ScanRequest.cs               # Audit trigger payload (URL)
│   │   └── ScanResponse.cs              # Full scan record & violation graph models
│   ├── Controllers/
│   │   ├── HealthController.cs          # API liveness check (/api/health)
│   │   └── ScansController.cs           # Audit management (/api/scans)
│   ├── Scanning/
│   │   └── AccessibilityScanner.cs      # Browser orchestration & axe-core runner
│   ├── Security/
│   │   └── UrlValidator.cs              # SSRF, IP range, and redirect validator
│   ├── Services/
│   │   └── ScanService.cs               # Asynchronous scan coordination
│   ├── Storage/
│   │   ├── IScanRepository.cs           # Storage abstraction
│   │   ├── ScanEntity.cs                # Database/disk scan document
│   │   └── FileScanRepository.cs        # Thread-safe JSON file driver
│   ├── wwwroot/
│   │   └── widget/                      # Hosted static widget output (veridex-ada.js)
│   └── Program.cs                       # Application bootstrapping & DI configuration
└── tests/VeridexAda.Tests/              # Unit & integration test suites
```

### 3.3 Core Backend Subsystems

#### 1. Security & Anti-SSRF Protection (`UrlValidator.cs`)
Because the service allows users to supply arbitrary URLs for browser navigation, it strictly guards against Server-Side Request Forgery (SSRF):
- **Protocol Restrictions:** Permits only `http` and `https` schemes.
- **Hostname Filter:** Denies `localhost`, `localhost.localdomain`, `*.local`, and `*.localhost`.
- **IP Address Filtering via DNS Resolution:** Resolves hosts using `Dns.GetHostAddresses` and actively blocks:
  - Loopbacks: `127.0.0.0/8`, `::1`
  - Private IPv4 Subnets: `10.0.0.0/8`, `172.16.0.0/12`, `192.168.0.0/16`
  - Link-Local Subnets: `169.254.0.0/16`, IPv6 `fe80::/10`
  - Cloud Metadata Endpoints: `169.254.169.254` (protects AWS/GCP/Azure instance metadata)
  - Carrier-Grade NAT (CGNAT): `100.64.0.0/10`
  - Multicast & Reserved: `224.0.0.0/4`, `240.0.0.0/4`, IPv6 `ff00::/8`
  - IPv6 Unique Local: `fc00::/7`
- **Redirect Destination Validation:** If a page performs an HTTP redirect (`finalUrl != validatedUri`), the redirected URI must independently pass all security checks before page evaluation proceeds.

#### 2. Headless Browser Audit Pipeline (`AccessibilityScanner.cs`)
- **Concurrency Governance:** Leverages a `SemaphoreSlim(3, 3)` pool to cap concurrent active browser operations at 3, preventing server CPU/memory exhaustion.
- **Browser Lifecycle:** Boots a singleton Chromium instance launched with flags `--no-sandbox`, `--disable-setuid-sandbox`, `--disable-dev-shm-usage`, and `--disable-gpu`.
- **Context Isolation:** Every individual scan creates and disposes of an isolated `IBrowserContext` with a distinct user agent (`VeridexADA-Scanner/1.0 (Accessibility Audit Bot)`) and strict 30-second navigation timeouts (`WaitUntilState.NetworkIdle`).
- **axe-core Injection & Execution:** Injects axe-core from CDN (`cdnjs.cloudflare.com/ajax/libs/axe-core/4.10.2/axe.min.js`), waits for `window.axe` to initialize, and executes:
  ```javascript
  axe.run({ resultTypes: ['violations', 'passes', 'incomplete'] })
  ```
- **Transparent Scoring Algorithm (v1.0.0):**
  - Starts at a baseline of **100**.
  - Calculates deductions per violation based on severity multiplied by affected node count (capped at 5 nodes per violation to prevent single-issue score annihilation):
    - **Critical:** -10.0 points per node
    - **Serious:** -5.0 points per node
    - **Moderate:** -2.0 points per node
    - **Minor:** -0.5 points per node
  - Incomplete check penalty: -0.2 points per incomplete check.
  - Final score is bounded (`Math.Max(0, score)`) and rounded to an integer.

#### 3. Persistence & Concurrency (`FileScanRepository.cs` & `ScanService.cs`)
- Non-blocking scan initiation: `POST /api/scans` persists a record in `"pending"` status and returns `202 Accepted` immediately, offloading the Playwright run to a background `Task.Run`.
- Thread-safe disk access: All file reads, writes, and deletions in `data/{scanId}.json` are governed by a `SemaphoreSlim _fileLock = new(1, 1)`.

---

## 4. Frontend Dashboard Deep Dive (`veridex_ada_client`)

### 4.1 Technology Stack
- **Framework:** Vue 3 (Composition API)
- **Tooling:** Vite 5.4, TypeScript 5.3, Vue Router 4.4
- **State/Communication:** Native reactive refs & typed fetch wrapper (`src/services/api.ts`)

### 4.2 Views and Application Flow
1. **[Overview.vue](file:///Users/shubhamkunal/Documents/code/WaterMarc/veridex_ada/veridex_ada_client/src/views/Overview.vue)**:
   - High-level landing view displaying key statistics, system value propositions, and quick links to run new audits or configure widget snippets.
2. **[NewAudit.vue](file:///Users/shubhamkunal/Documents/code/WaterMarc/veridex_ada/veridex_ada_client/src/views/NewAudit.vue)**:
   - Audit launch pad with URL validation, input sanitization, and automated redirect to the results view upon initiation.
3. **[ScanResults.vue](file:///Users/shubhamkunal/Documents/code/WaterMarc/veridex_ada/veridex_ada_client/src/views/ScanResults.vue)**:
   - Active polling: If the scan is `pending` or `scanning`, polls the API every 2 seconds until `completed` or `failed`.
   - Score Ring: Displays the 0–100 score with dynamic color styling (green >= 80, amber 50–79, red < 50) and a mandatory disclaimer clarifying heuristic calculation.
   - Violation Explorer: Interactive filter dropdown (Critical, Serious, Moderate, Minor) with affected DOM selector details, truncated HTML representations, WCAG criterion tags, and direct documentation links.
4. **[History.vue](file:///Users/shubhamkunal/Documents/code/WaterMarc/veridex_ada/veridex_ada_client/src/views/History.vue)**:
   - Historical audit log with real-time text searching, URL matching, status badges, timestamp formatting, and single/bulk deletion.
5. **[InstallWidget.vue](file:///Users/shubhamkunal/Documents/code/WaterMarc/veridex_ada/veridex_ada_client/src/views/InstallWidget.vue)**:
   - Interactive configuration panel that generates copy-paste embed code. Users can customize the public host domain and widget position (`bottom-right`, `bottom-left`, `top-right`, `top-left`).

---

## 5. Embeddable Widget Deep Dive (`src/widget/`)

### 5.1 Architecture & Isolation Model
The widget is designed for zero friction and zero style bleeding when dropped onto third-party sites:
- **Independent Vite Build:** Compiles separately via `vite.widget.config.ts` into a self-contained IIFE bundle (`dist/widget/veridex-ada.js`).
- **Shadow DOM Mounting:**
  1. Inserts a root container `<div id="veridex-ada-widget" role="complementary" aria-label="Accessibility Controls">`.
  2. Creates an open Shadow Root (`container.attachShadow({ mode: 'open' })`).
  3. Inlines widget CSS (`widgetStyles`) into the Shadow Root so external stylesheets cannot alter widget appearance, nor can widget styles disturb host page layouts.
  4. Mounts the Vue 3 component tree (`WidgetButton.vue` -> `WidgetPanel.vue`) inside the shadow root.

### 5.2 Accessibility Accommodations Engine (`WidgetPreferences.ts`)

| Control | State Range / Default | Implementation Mechanism |
|---|---|---|
| **Text Size** | -2 to +5 (Step: 10%, Default: 0) | Sets `document.documentElement.style.fontSize = 'calc(100% + N%) !important'` |
| **High Contrast** | Boolean (`false`) | Sets `document.documentElement.style.filter = 'contrast(1.3) !important'` |
| **Grayscale** | Boolean (`false`) | Combines or toggles `grayscale(100%) !important` on `document.documentElement` |
| **Underline Links** | Boolean (`false`) | Injects `<style id="veridex-ada-underline-links">` with `a { text-decoration: underline !important; }` |
| **Readable Font** | Boolean (`false`) | Overrides `font-family` on root to `Arial, Helvetica, sans-serif !important` |
| **Text Spacing** | Boolean (`false`) | Injects `<style id="veridex-ada-text-spacing">` with `line-height: 1.8`, `letter-spacing: 0.12em`, `word-spacing: 0.16em`, `p { margin-bottom: 2em }` |
| **Highlight Focus** | Boolean (`false`) | Injects `<style id="veridex-ada-highlight-focus">` with `*:focus { outline: 3px solid #ff6b35 !important; outline-offset: 2px !important; }` |
| **Reduce Motion** | Boolean (`false`) | Injects `<style id="veridex-ada-reduce-motion">` forcing transition and animation durations to `0.01ms !important` |

### 5.3 UX & Accessibility Compliance
- **Keyboard Navigation:** Fully supports `Tab`, `Shift+Tab`, and closes on `Escape` keypress, returning keyboard focus to the toggle button.
- **Click Outside:** Automatically dismisses the modal panel if clicking outside both the panel and trigger button.
- **Persistence:** Synchronizes all preference states to `localStorage` under `veridex-ada-prefs`, automatically applying stored preferences across page reloads.

---

## 6. Build & Deployment Automation

The repository contains an automated build orchestration script at `scripts/build-all.sh`:

```bash
./scripts/build-all.sh
```

### Build Steps:
1. `dotnet restore` & `dotnet build --configuration Release` on backend.
2. `dotnet test --configuration Release --no-build` running the 27 backend tests.
3. `npm install --legacy-peer-deps` ensuring frontend packages are present.
4. `npm run build` compiling the Vue SPA into `veridex_ada_client/dist/`.
5. `npm run build:widget` invoking `vite.widget.config.ts` to output `dist/widget/veridex-ada.js`.
6. Copies widget build assets into `veridex_ada_server/src/VeridexAda.Api/wwwroot/widget/`.
7. Checks and logs artifact bundle sizes.

---

## 7. Verification Artifacts & Test Harnesses

1. **[fixtures/test-site.html](file:///Users/shubhamkunal/Documents/code/WaterMarc/veridex_ada/fixtures/test-site.html)**:
   - A dedicated static fixture designed to trigger axe-core violations:
     - Missing `alt` tags on images.
     - Low-contrast text elements (`#999` text on `#fff` background).
     - Form inputs without accompanying `<label>` or `aria-label`.
     - Non-descriptive links ("click here") and empty anchor tags.
2. **[fixtures/widget-test.html](file:///Users/shubhamkunal/Documents/code/WaterMarc/veridex_ada/fixtures/widget-test.html)**:
   - A complete HTML fixture with rich text, tables, forms, and cards referencing the widget script to verify that all 8 preference toggles alter the DOM correctly without CSS leakage.
3. **Backend Test Suite (`VeridexAda.Tests`)**:
   - `UrlValidatorTests.cs`: Comprehensive test cases asserting SSRF defenses (IPv4 private, IPv6 link-local, localhost variants, metadata IP).
   - `FileScanRepositoryTests.cs`: CRUD operations and persistence integrity testing.
   - `HealthControllerTests.cs`: API endpoint status verification.

---

## 8. Strengths & Architectural Recommendations

### Strengths
- **Clean Decoupling:** The scanner engine, dashboard client, and embeddable widget are strictly separated, allowing each to be deployed or updated independently.
- **Robust SSRF Defense:** Rigorous multi-layer IP/DNS inspection preventing scans from becoming an internal network attack vector.
- **Zero-Dependency Widget Integration:** Embedding the widget does not require host websites to use Vue, Node.js, or any specific build system.

### Recommended Enhancements
1. **Local axe-core Fallback:**
   - Currently, `AccessibilityScanner` fetches `axe.min.js` from `cdnjs.cloudflare.com` on every scan. Bundling `axe.min.js` locally as an embedded resource or local static file ensures 100% scanning availability even in restricted or offline corporate environments.
2. **Database Modernization:**
   - The file repository (`FileScanRepository`) writes single JSON files under a mutex lock. For multi-instance scaling or production deployments with high scan volumes, migrating to SQLite, PostgreSQL, or MongoDB will offer index-based querying and remove filesystem locking bottlenecks.
3. **Browser Lifecycle & Pool Resilience:**
   - Introducing auto-restart heuristics for Chromium if memory usage crosses thresholds or if a renderer crash occurs during a scan.
