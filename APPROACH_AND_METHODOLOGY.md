---
title: "VeriDex ADA — Our Approach, Scoring Criteria & Technology Stack"
subtitle: "A Plain-English Guide to Website Accessibility Auditing, Compliance Heuristics, and Architecture"
author: "VeriDex Solutions Engineering Team"
date: "December 2026"
geometry: margin=1in
toc: true
toc-depth: 3
numbersections: true
colorlinks: true
linkcolor: blue
urlcolor: blue
---

\newpage

# Executive Summary: The Mission of VeriDex ADA

## What Problem Are We Solving?

In the physical world, public buildings must have wheelchair ramps, braille signage, and automatic doors. When a physical storefront lacks a ramp, people with mobility limitations cannot enter, browse, or purchase goods.

The digital world is no different. For millions of people with disabilities, a website is the front door to a business, government service, healthcare provider, or school. However:
- A customer who is **blind** cannot see images or visual buttons; they rely on software called a **screen reader** to vocalize what is on the screen. If images lack descriptive labels, the website is unintelligible.
- A customer with **low vision or color blindness** cannot read light gray text against a white background.
- A customer with **motor disabilities, tremors, or paralysis** cannot use a mouse; they navigate exclusively by tapping the `Tab` and `Enter` keys on their keyboard. If a popup menu traps their keyboard, they are stuck.
- A visitor with **dyslexia or ADHD** struggles with tight line spacing, animated auto-playing banners, and crowded visual layouts.

When a website fails to accommodate these needs, two direct consequences follow:
1. **Lost Revenue & Customers:** More than **1.3 billion people** globally (16% of the world's population) live with a disability. Their collective disposable income exceeds **$13 trillion**. An inaccessible website turns paying customers away at the front door.
2. **Elevated Legal Risk:** In the United States, thousands of federal and state lawsuits are filed every year under **ADA Title III (Americans with Disabilities Act)** against commercial websites. Settlements and legal defense fees routinely cost between **$25,000 and $150,000**, accompanied by mandatory remediation agreements.

**VeriDex ADA** eliminates the guesswork. It provides an automated, enterprise-grade diagnostic platform that audits websites against global compliance benchmarks, calculates an intuitive **0–100 compliance score**, points out the exact lines of code that create barriers, and delivers an **embeddable accessibility widget** that provides instant accommodations to visitors.

---

# Our Approach: How VeriDex ADA Audits a Website

## Why Most Free Scanners Give Inaccurate Results

Many legacy accessibility scanners only download the raw HTML file of a website (as if using "View Page Source" in a browser). However, almost all modern websites are dynamic: they are built using modern web frameworks (React, Next.js, Vue, Angular, WordPress) where the content is assembled dynamically using JavaScript in the user's browser.

If an audit tool doesn't run a real web browser, it audits an empty shell and misses critical menus, shopping carts, checkout forms, and interactive buttons.

## The Real Browser Telemetry Approach

VeriDex ADA takes a completely different, high-fidelity approach:

```text
+-------------------------------------------------------------------------+
|                  THE VERIDEX ADA AUDITING LIFECYCLE                     |
+-------------------------------------------------------------------------+
                                    |
                                    v
+-------------------------------------------------------------------------+
|  STAGE 1: INPUT INGESTION & MULTI-TIER SSRF SECURITY VALIDATION         |
|  • User Input: Target domain (e.g. https://example.com) & Standards     |
|  • Standards Filter: WCAG 2.1 AA, WCAG 2.2 AA, Section 508, or Full All |
|  • UrlValidator: Blocks loopback (127.0.0.1, localhost), RFC 1918 sub-  |
|    nets, IPv6 link-locals, and cloud metadata (169.254.169.254)         |
+-------------------------------------------------------------------------+
                                    |
                                    v
+-------------------------------------------------------------------------+
|  STAGE 2: REAL HEADLESS BROWSER ORCHESTRATION & HYDRATION               |
|  • Microsoft Playwright: Launches isolated headless Chromium context    |
|  • Dynamic DOM Hydration: Executes React/Vue/Angular JS & web fonts     |
|  • Network Idle Settling: Awaits asynchronous REST APIs & animations    |
+-------------------------------------------------------------------------+
                                    |
                                    v
+-------------------------------------------------------------------------+
|  STAGE 3: OFFLINE EMBEDDED COMPLIANCE DIAGNOSTIC ENGINE                 |
|  • Embedded axe-core: Bundled inside VeridexAda.Api assembly resource   |
|  • 100% Offline & Air-Gapped: Zero external CDN lag; immune to CSP      |
|  • Tag Rule Filtering: Isolates violations strictly by chosen standard  |
+-------------------------------------------------------------------------+
                                    |
                                    v
+-------------------------------------------------------------------------+
|  STAGE 4: AUTOMATED SITEMAP & BREADTH-FIRST (BFS) SUBPAGE CRAWLER       |
|  • Sitemap Discovery: Parses /sitemap.xml for canonical route indices   |
|  • BFS Same-Origin Crawler: Discovers and queues up to 50 subpages      |
|  • Context Isolation: Fresh Page instance per route; zero memory leaks  |
+-------------------------------------------------------------------------+
                                    |
                                    v
+-------------------------------------------------------------------------+
|  STAGE 5: TRANSPARENT SCORING & ENTERPRISE EXPORT PIPELINE              |
|  • Severity Heuristic: 100-pt start, severity weights, 5-node rule cap  |
|  • Executive Vector PDF: Chromium print vector engine for board reviews |
|  • Structured CSV Export: RFC 4180 tabular records for Jira & DevOps    |
+-------------------------------------------------------------------------+
```

1. **Security & Validation First:** Before touching a website, our `UrlValidator` verifies that the target address is a legitimate, publicly accessible web address. It strictly blocks internal network addresses (such as `localhost`, `127.0.0.1`, `192.168.x.x`, and cloud metadata addresses like `169.254.169.254`). This protects server infrastructure against Server-Side Request Forgery (SSRF) attacks.
2. **Real Headless Chromium Automation:** Using **Microsoft Playwright**, the platform launches a real Chromium browser in the background. It navigates to the target website, waits for scripts and network calls to settle, and renders the visual document object model (DOM) exactly as a human visitor sees it.
3. **In-Memory axe-core Execution:** We inject **axe-core**, the world's most trusted accessibility evaluation engine (developed by Deque Systems and trusted by Google, Microsoft, and the W3C). Because we pre-cache the engine in server memory, audits execute in milliseconds without external CDN latency or Content Security Policy (CSP) interference.
4. **Site-Wide Multi-Page Crawling:** Websites rarely exist on a single page. VeriDex ADA features an intelligent Breadth-First Search (BFS) crawler that automatically finds internal same-origin links (filtering out images, PDFs, and downloads) and audits up to 50 key subpages (e.g., `/about`, `/services`, `/contact`, `/pricing`).
5. **Clean Page Isolation:** Each subpage is evaluated in an isolated browser page context that is destroyed immediately after scanning. This ensures zero memory buildup and guarantees that scripts from one page cannot distort the results of another.

---

# The 5 Core Criteria Used to Determine the ADA Score

VeriDex ADA evaluates websites against the international gold standard: the **Web Content Accessibility Guidelines (WCAG 2.1 Level A and Level AA)**. These criteria are grouped into five fundamental pillars that define whether a human being can perceive, operate, and understand a website.

```text
+-------------------------------------------------------------------------+
|                 THE 5 PILLARS OF WEBSITE ACCESSIBILITY                  |
+-------------------------------------------------------------------------+
|                                                                         |
|  [1] VISUAL ACCESSIBILITY & COLOR CONTRAST                              |
|  • Normal Text Contrast: Minimum 4.5:1 ratio against background         |
|  • Large Text & UI Borders: Minimum 3.0:1 ratio for buttons & inputs    |
|  • Responsive 200% Zoom: Fluid reflow with zero horizontal truncation   |
|                                                                         |
|  [2] FULL KEYBOARD NAVIGATION & FOCUS OPERABILITY                       |
|  • 100% Tab / Shift+Tab Reachability across all interactive controls    |
|  • No Keyboard Traps: Modals & popups safely exit via Escape key        |
|  • High-Visibility Focus Rings: Visual indication on active elements    |
|                                                                         |
|  [3] SCREEN READER & ASSISTIVE TECHNOLOGY COMPATIBILITY                 |
|  • Text Alternatives: Human-readable alt text on informational graphics |
|  • HTML5 Landmarks: Semantic <main>, <nav>, <header>, <footer> regions  |
|  • ARIA Semantics: Accessible roles, expanded/collapsed states & alerts |
|                                                                         |
|  [4] FORM CONTROLS & ERROR RECOVERY                                     |
|  • Explicit Labels: Every input bound to programmatic form label tags   |
|  • Descriptive Inline Errors: Clear textual instructions on mistakes    |
|  • Standard Autocomplete: Browser autofill tokens (name, email, tel)    |
|                                                                         |
|  [5] DOCUMENT STRUCTURE & SEMANTIC HIERARCHY                            |
|  • Document Language: Explicit <html lang="..."> for TTS synthesizers   |
|  • Sequential Headings: Unbroken heading hierarchy (h1 -> h2 -> h3)     |
|  • Unique Landmark IDs: Valid structural DOM without duplicate anchors  |
|                                                                         |
+-------------------------------------------------------------------------+
```

## Pillar 1: Visual Accessibility & Color Contrast
Low-vision users, people with cataracts, and color-blind visitors must be able to distinguish text from its background.
- **Normal Text Contrast:** Standard body text must maintain a contrast ratio of at least **4.5 to 1** against its background.
- **Large Text & Headings:** Headings (18-point font or 14-point bold) must maintain at least a **3 to 1** contrast ratio.
- **Buttons & Form Borders:** Interactive buttons, input outlines, and icon toggles must have at least a **3 to 1** ratio against adjacent surfaces so users know where to click.
- **Responsive Zooming:** The website must permit zooming up to 200% without horizontal scrollbars cutting off words or causing text to overlap.

## Pillar 2: Full Keyboard Navigation & Operability
Millions of people cannot use a standard mouse. They navigate web pages using the `Tab` key (to jump forward), `Shift + Tab` (to jump backward), the arrow keys, and `Enter` or `Spacebar` (to activate controls).
- **Keyboard Operability:** Every link, button, menu, dropdown, and popup must be completely clickable using only keyboard keys.
- **No Keyboard Traps:** A visitor must never get stuck inside a modal popup, carousel, or video player without an obvious way to escape (such as hitting the `Escape` key).
- **High-Visibility Focus Indicators:** As the user tabs through the page, a crisp, high-contrast outline must clearly illuminate which button or link currently holds focus.

## Pillar 3: Screen Reader & Assistive Technology Compatibility
Screen readers (like JAWS, NVDA, or Apple VoiceOver) read web code aloud to blind visitors or translate it into refreshable braille displays.
- **Image Text Alternatives (`alt` text):** Every informational image, icon, and photo must have clear, human-readable alternative text (e.g., `alt="Blue wool winter coat with brass buttons"` instead of `alt="IMG_0492.JPG"`). Purely decorative lines or background shapes must be explicitly marked so the screen reader skips them.
- **Landmark Regions:** HTML5 landmark tags (`<header>`, `<nav>`, `<main>`, `<footer>`, `<aside>`) allow blind users to jump directly to the main content instead of listening to the navigation menu repeated on every single page.
- **Semantic ARIA Roles:** Ensures custom interactive elements (like accordion accordions, sliders, and tab panels) announce their state (e.g., "expanded" or "collapsed") to assistive devices.

## Pillar 4: Form Controls & Error Recovery
Forms are where website conversions take place: checkout pages, sign-up forms, contact requests, and account logins. Inaccessible forms prevent people with disabilities from purchasing or signing up.
- **Explicit Form Labels:** Every text input, email field, checkbox, and dropdown must have an explicitly linked programmatic label so the screen reader announces what information is requested.
- **Clear Error Guidance:** When a user makes a mistake (e.g., leaving a required telephone field empty), the error must be announced in clear text and connected to the input, rather than just turning the border red.
- **Smart Autocomplete:** Contact inputs must support standard browser autocomplete tokens (`name`, `email`, `address-line1`) to minimize repetitive typing for visitors with motor limitations.

## Pillar 5: Document Semantics & Structure
The underlying HTML blueprint of the page must follow logical, orderly standards.
- **Document Language (`<html lang="en">`):** Declares the language of the page so speech synthesizers speak with the correct accent and pronunciation dictionary.
- **Meaningful Title:** Each page must have a descriptive `<title>` tag identifying the current page and company name.
- **Logical Heading Tree:** Headings must flow in sequential order (`<h1>` down to `<h2>`, `<h3>`) without skipping levels purely for visual font sizing.

---

# The Scoring Methodology: How the 0–100 Score is Calculated

## The Starting Point: 100 Points

Unlike subjective grading or opaque algorithms, VeriDex ADA employs a **transparent, severity-weighted deduction algorithm**. Every scan starts with a perfect score of **100 points**. Points are deducted based on the severity of the accessibility barriers discovered.

## Severity Levels & Real-World Impact

Violations identified by the auditing engine are categorized into four distinct impact levels:

| Impact Level | Deduction per Affected Element (Capped at 5 Nodes) | Max Deduction per Rule Violation | Real-World Accessibility Impact |
|---|:---:|:---:|---|
| **Critical** | **-10.0 Points / Node** | **-50.0 Points** | **Completely prevents access.** The user cannot proceed. Examples: Missing form labels on checkout fields, keyboard traps, unlabelled primary action buttons. |
| **Serious** | **-5.0 Points / Node** | **-25.0 Points** | **Severely degrades usability.** Causes significant difficulty. Examples: Illegible text due to low contrast, images missing alt text in navigation links. |
| **Moderate** | **-2.0 Points / Node** | **-10.0 Points** | **Causes frustration or confusion.** Suboptimal experience requiring workarounds. Examples: Skipped heading levels, redundant link descriptions. |
| **Minor** | **-0.5 Points / Node** | **-2.5 Points** | **Cosmetic or low-impact annoyance.** Minor technical deviations. Examples: Non-optimal accesskey usage, minor attribute formatting inconsistencies. |
| **Incomplete** | **-0.2 Points / Check** | *Per check* | **Ambiguous checks.** Complex automated tests requiring human validation. |

## The 5-Element Cap per Rule: Why It Matters

In web design, a single repeated component—like an unlabelled shopping bag icon in the website's top navigation bar—will appear on every single page. Without an element cap, one minor repeated icon could generate 50 violations and unfairly reduce an otherwise accessible website to a score of 0.

To provide a fair, balanced, and actionable assessment, our scoring engine **caps the deduction at a maximum of 5 affected elements per distinct rule**. This ensures:
1. Significant barriers are heavily penalized.
2. Repeated template items cannot drown out other diagnostic insights.
3. Developers can prioritize fixing template-level issues for maximum score gains.

## The Mathematical Deduction Formula

For a single audited page, the total deductions are calculated as:

$$\text{Total Deductions} = \sum_{v \in \text{Violations}} \Big(w_{\text{impact}}(v) \times \min(|v.\text{nodes}|, 5)\Big) + (| \text{Incomplete} | \times 0.2)$$

The final score for the page is clamped between 0 and 100:

$$\text{Page Score} = \text{round}\Big(\max\big(0, \, 100 - \text{Total Deductions}\big)\Big)$$

## Multi-Page Domain Score Calculation

When running a **Site-Wide Crawl** (3, 5, 10, or up to 50 pages), the platform audits each subpage independently and calculates the final domain score as the arithmetic mean across all audited routes:

$$\text{Domain Score} = \text{round}\left(\frac{1}{P} \sum_{i=1}^{P} \text{Score}_{\text{page } i}\right)$$

*(where $P$ is the number of successfully crawled pages).*

## Score Conformance Tiers & Business Risk Matrix

| Score Range | Conformance Rating | Visual Badge | Business & Legal Meaning |
|:---:|---|:---:|---|
| **90 – 100** | **Excellent** | **Green** | **Exemplary Accessibility.** Meets core WCAG 2.1 Level A & AA standards. Low litigation exposure. |
| **70 – 89** | **Good** | **Amber** | **Acceptable Baseline.** Majority of content accessible; minor or moderate technical adjustments needed. |
| **50 – 69** | **Fair** | **Orange** | **Moderate Exposure.** Significant usability barriers detected that may impede users with disabilities. Remediation recommended. |
| **0 – 49** | **Poor** | **Red** | **High Legal & Usability Exposure.** Critical barriers prevent access to primary tasks or conversion funnels. Immediate remediation required. |

---

# Our Technology Stack: What We Use and Why

Every library, framework, and tool in VeriDex ADA was selected to ensure enterprise speed, security, durable database persistence, and cross-platform access.

```text
+-------------------------------------------------------------------------+
|                   VERIDEX ADA TECHNOLOGY ECOSYSTEM                      |
+-------------------------------------------------------------------------+
|  PRESENTATION LAYER (CROSS-PLATFORM CLIENT INTERFACES)                  |
|  • Web Dashboard: Vue 3 + TypeScript + Vite (Tailwind CSS, Lucide Icons)|
|  • Desktop & Mobile App: Flutter 3.47 + Dart 3.13 (iOS, Android, Win)   |
|  • Embeddable Widget: IIFE Standalone Bundle (103 KB) + Shadow DOM      |
|    - 18+ Accommodations: Web Speech TTS, Reading Mask, Contrast, Sizing |
|    - 5 Accessibility Profiles: Seizure, Vision, ADHD, Dyslexia, Motor   |
+-------------------------------------------------------------------------+
                                    |
              REST API & SSE Stream | JSON over HTTPS / CORS Enabled
                                    v
+-------------------------------------------------------------------------+
|  API & APPLICATION GATEWAY LAYER (ASP.NET CORE / .NET 10 & 11)          |
|  • REST Controllers: ScansController, Health, Widget Script Endpoints   |
|  • Multi-Tier Security: UrlValidator (SSRF, Loopback & Cloud Metadata)  |
|  • Background Job Coordination: Async tasks with CancellationToken flow |
+-------------------------------------------------------------------------+
                                    |
            Browser Automation Pipe | Chrome DevTools Protocol (CDP)
                                    v
+-------------------------------------------------------------------------+
|  HEADLESS BROWSER & DIAGNOSTIC SCANNER ENGINE                           |
|  • Browser Engine: Microsoft Playwright Headless Chromium (v131+)       |
|  • Embedded Ruleset: Deque axe-core (v4.10.2) in Assembly (100% Offline)|
|  • Crawler: Breadth-First Search (BFS) Same-Origin & /sitemap.xml Crawl |
|  • Standards Engine: WCAG 2.1 AA, WCAG 2.2 AA, Section 508, Full All   |
+-------------------------------------------------------------------------+
                                    |
             Reports & Diagnostics  | BSON Persistence & Stream Pipeline
                                    v
+-------------------------------------------------------------------------+
|  STORAGE & ENTERPRISE EXPORT INFRASTRUCTURE                             |
|  • Primary Database: MongoScanRepository (MongoDB, Indexed BSON Store)  |
|  • Fallback Storage: FileScanRepository (Thread-Safe JSON when offline) |
|  • Executive Vector PDF: Chromium Print Vector A4 Pipeline              |
|  • Tabular Export: RFC 4180 CSV Violation Stream for Jira & DevOps      |
+-------------------------------------------------------------------------+
```

## Backend Engine: ASP.NET Core (.NET 10 / C#)
- **Why We Chose It:** .NET 10 is Microsoft's high-performance, cross-platform runtime. It delivers incredible raw execution speed, native asynchronous concurrency (`async`/`await`), strong static typing, and robust memory safety.
- **Benefits:** Handles multiple concurrent website crawls simultaneously without dropping connections or leaking server memory.

## Browser Driver: Microsoft Playwright for Chromium
- **Why We Chose It:** Playwright is the premier modern browser automation framework. Unlike older tools like Selenium, Playwright controls modern Chromium directly through the Chrome DevTools Protocol (CDP).
- **Benefits:** Renders complex single-page applications, waits automatically for dynamic animations and API data, and navigates internal links with extreme reliability.

## Accessibility Ruleset: axe-core (Deque Systems)
- **Why We Chose It:** axe-core is the gold-standard, open-source accessibility engine used by major tech leaders and regulatory agencies worldwide. It is tested to produce **zero false positives** for automated checks.
- **Embedded Offline Asset:** Rather than relying on an external CDN over the network, `axe.min.js` is bundled directly as an embedded assembly resource within the backend executable (`VeridexAda.Api.dll`). This guarantees zero network latency, 100% offline air-gapped readiness, and immunity to restrictive website Content Security Policies (`script-src 'self'`).
- **Standard Tag Filtering:** Supports targeted evaluation against specific standards (**WCAG 2.1 Level AA**, **WCAG 2.2 Level AA**, and **Section 508**) or full comprehensive diagnostics.

## Executive PDF & Structured CSV Reporting: Dual Export Pipeline
- **Why We Chose It:** High-level executives, compliance teams, and QA engineers require different artifacts. VeriDex ADA provides dual export:
  1. **Vector A4 PDF Reports:** Chromium-rendered vector print engine producing branded scorecards, route breakdowns, and code snippets for board presentations and legal files.
  2. **Structured CSV Reports:** RFC 4180 compliant tabular records exported via `GET /api/scans/{id}/report.csv`, enabling QA and development teams to import violation backlog tickets directly into Jira, GitHub Issues, or Excel.

## Web Dashboard: Vue 3 + TypeScript + Vite
- **Why We Chose It:** Vue 3's Composition API paired with TypeScript provides lightweight, fast, reactive UI components without the bloat of heavy enterprise frontend frameworks.
- **Benefits:** Boots instantly, displays live polling animations as audits execute, and offers responsive filtering across diagnostic violations and standards.

## Mobile & Desktop Application: Flutter 3.47 + Dart 3.13
- **Why We Chose It:** Flutter enables a single, unified codebase to deliver native apps across Android, iOS, Windows, macOS, Linux, and Web.
- **Benefits:** Users can monitor compliance, initiate audits, view multi-page breakdown tables, download PDF reports, and interact with the live remediation sandbox directly from their mobile phones, tablets, or desktops.

## Embeddable Widget: IIFE + Shadow DOM (`veridex-ada.js`)
- **Why We Chose It:** Website owners need an effortless way to remediate accessibility barriers immediately without rewriting their entire codebase.
- **Why Shadow DOM:** Standard scripts often conflict with the website's existing CSS styles. By rendering the widget inside a **Shadow DOM**, our widget's styles are completely isolated: host site styles cannot distort the widget, and the widget cannot break the host website's layout.
- **Zero Dependencies:** Compiles into a single standalone JavaScript file (`veridex-ada.js`, ~103KB) that requires zero external libraries or jQuery.

## Persistence: MongoDB Primary Database & File Fallback
- **Why We Chose It:** Ephemeral application containers and CI/CD folder redeployments can wipe local working directories. Storing audit records in an external **MongoDB** database (`ada_tool_veridex`, collection `scans`) guarantees durable, deployment-independent persistence.
- **How It Works (`MongoScanRepository`):** Configured securely via environment variables or `.env` (`MONGODB_URI`, `MONGODB_DB`, never committed to Git), with indexed `createdAt` and `status` fields for fast history queries and automatic one-time migration of legacy JSON files. If `MONGODB_URI` is unset in an air-gapped local environment, the server transparently falls back to `FileScanRepository`.

---

# Instant Remediation: How the Embeddable Widget Works

Diagnostics tell a business what is wrong with their website; **remediation** actually helps visitors right now. The VeriDex ADA Embeddable Widget (`veridex-ada.js`) can be added to any website or CMS with a single `<script>` tag.

## The 18+ On-Demand Accommodations & 5 Accessibility Profiles

When visitors click the floating accessibility button on a website equipped with VeriDex ADA, they can immediately customize their viewing experience through organized accommodation tabs:

### 1. Assistive Reading Tools
1. **Built-in Voice Screen Reader (TTS):** Native Web Speech API voice reader with Play, Pause, Resume, Stop, 4 speed settings (0.8x, 1x, 1.2x, 1.5x), and real-time sentence click-to-read highlighting.
2. **Reading Mask / Focus Ruler:** Interactive horizontal spotlight guide tracking mouse coordinates to assist reading focus and prevent cognitive drift.
3. **High-Contrast Large Cursor:** Custom oversized high-visibility SVG pointer designed for visitors with fine motor or low-vision limitations.

### 2. 5 One-Click Accessibility Profiles
4. **[Seizure Safe Profile]:** Eliminates flash animations, video playback, and rapid CSS transitions to protect photosensitive visitors.
5. **[Vision Impaired Profile]:** Boosts typography (+2 levels), applies high-contrast inversion, and guarantees hyperlink underlines.
6. **[ADHD Friendly Profile]:** Activates the focused reading ruler, highlights semantic headings, and suppresses visual noise.
7. **[Cognitive & Dyslexia Profile]:** Applies dyslexia-friendly geometric typography, widens line/letter spacing, and tags headings.
8. **[Motor Skills Profile]:** Activates the large cursor, enhances focus borders, and increases hit-targets for easier clicking.

### 3. Typography & Layout Controls
9. **Text Size Adjustment (-2 to +5):** Scale text up or down in 10% increments without breaking layouts.
10. **High-Legibility Sans Typography:** Switches fonts to a clean geometric sans-serif designed for dyslexia.
11. **Heading Hierarchy Highlighter:** Attaches visual badges to all `<h1>` through `<h6>` landmarks across the page.
12. **Force Left Alignment:** Re-aligns justified or centered text to the left for cognitive readability.
13. **Forced Link Underlines:** Forces distinct visual underlines on all hyperlinked text.
14. **Expanded Letter & Line Spacing:** Increases line height and letter spacing for visual tracking.

### 4. Visual & Sensory Controls
15. **High-Contrast Inversion:** Inverts page colors with a 1.3x contrast boost for photophobia or cataracts.
16. **Full Grayscale Mode:** Converts all assets to pure monochrome, eliminating color distraction.
17. **High-Visibility Focus Indicators:** Draws a crisp, distinct outline around elements holding keyboard focus.
18. **Motion Suppression (`prefers-reduced-motion`):** Halts non-essential animations, sliding carousels, and visual parallax effects.
19. **Hide Distracting Media:** Suppresses decorative photos, canvas elements, and background video.

## Preference Persistence

All adjustments are stored in the visitor's browser `localStorage`. When the user navigates between pages or returns to the site days later, their personalized accessibility accommodations remain active automatically.

## Framework Integration & Installation Guide

The widget is delivered as a zero-dependency standalone bundle (`veridex-ada.js`) and mounts cleanly into any modern frontend architecture:

### 1. Plain HTML & CMS Platforms (WordPress, Shopify, Webflow)
Insert the script tag before the closing `</body>` tag or in your theme footer:

```html
<script 
  src="https://wmttest.co.in/widget/veridex-ada.js" 
  data-api-base="https://wmttest.co.in" 
  data-position="bottom-right" 
  defer>
</script>
```

### 2. Next.js / React (App Router or Pages Router)
Use Next.js's native `<Script>` component with `strategy="afterInteractive"`:

```tsx
import Script from 'next/script';

export default function RootLayout({ children }: { children: React.ReactNode }) {
  return (
    <html lang="en">
      <body>
        {children}
        <Script
          src="https://wmttest.co.in/widget/veridex-ada.js"
          strategy="afterInteractive"
          data-api-base="https://wmttest.co.in"
          data-position="bottom-right"
        />
      </body>
    </html>
  );
}
```

### 3. Vue 3 / Nuxt 3
Inject via `useHead` in `app.vue`:

```vue
<script setup lang="ts">
useHead({
  script: [
    {
      src: 'https://wmttest.co.in/widget/veridex-ada.js',
      defer: true,
      'data-api-base': 'https://wmttest.co.in',
      'data-position': 'bottom-right'
    }
  ]
});
</script>
```

### 4. Widget Configuration Attributes

| Attribute | Accepted Values | Default | Purpose |
|---|---|:---:|---|
| `data-api-base` | Valid HTTPS URL | Host origin | Backend API address for health and reporting |
| `data-position` | `bottom-right`, `bottom-left`, `top-right`, `top-left` | `bottom-right` | Screen docking position of the floating trigger button |
| `defer` / `async` | Boolean attribute | `defer` | Ensures non-blocking page load performance |

### 5. Runtime Architecture & Host Safety
- **Defensive Process Guard:** Built with an internal global polyfill (`window.process = { env: { NODE_ENV: 'production' } }`), guaranteeing zero `ReferenceError: process is not defined` conflicts when embedded inside React, Next.js, or Vite host applications.
- **Shadow DOM Encapsulation:** All internal widget styles are scoped inside an isolated Shadow Root (`#veridex-ada-widget`). Host styles (Bootstrap, Tailwind, custom CSS resets) cannot distort the widget, and widget styles never bleed into host page components.
- **Content Security Policy (CSP):** For enterprise hosts enforcing CSP, simply whitelist the script origin:
  `script-src 'self' https://wmttest.co.in; connect-src 'self' https://wmttest.co.in;`

---

# Summary & Platform Values

VeriDex ADA unites automated compliance telemetry with immediate human accommodations:

| Strategic Value | How VeriDex ADA Delivers It |
|---|---|
| **Accuracy** | Real Chromium browser automation + embedded axe-core ruleset with standard filtering (WCAG 2.1/2.2/508). Zero false positives. |
| **Transparency** | Clear mathematical 0–100 score deduction formula with a 5-element rule cap to avoid distorted penalties. |
| **Site-Wide Scope** | Multi-page crawler discovering internal routes via DOM scraping and `/sitemap.xml` up to 50 pages. |
| **Enterprise Export** | Instant vector A4 PDF reports and structured CSV datasets for Jira and compliance officers. |
| **Immediate Remediation** | Single-snippet Shadow DOM widget offering 18+ accommodations, voice screen reader, and 5 one-click profiles. |
| **Unified Access** | Native web dashboard and cross-platform Flutter application providing full feature parity. |

