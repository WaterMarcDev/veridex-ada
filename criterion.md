# VeriDex ADA — Evaluation Criteria, Scoring Methodology & Business Value Guide

**Document Purpose:** Executive & Technical Guide to Website Accessibility Evaluation  
**Audience:** Business Owners, Product Managers, Legal/Compliance Officers, and Technical Leads  
**Standard Covered:** WCAG 2.1 / 2.2 Level A & AA · ADA Title III · Section 508

---

## 1. Executive Summary: Why This Platform is Invaluable

In today's digital economy, a website is the front door of your business. If people with disabilities cannot read your text, navigate your menus, or fill out your checkout forms, two things happen:
1. **You lose paying customers:** Over **1.3 billion people** globally (16% of the population) live with significant disabilities. Their collective disposable income exceeds **$13 trillion**.
2. **You face heightened legal exposure:** In the United States alone, thousands of federal and state lawsuits are filed each year under **ADA Title III** against businesses whose websites fail accessibility standards. Legal settlements and defense costs routinely range from **$25,000 to over $150,000**.

**VeriDex ADA** eliminates guesswork. It deploys real browser automation and the industry's gold-standard ruleset to evaluate digital properties, calculate a transparent compliance score (0–100), identify the exact lines of code creating barriers, and provide instant on-site remediation for visitors.

---

## 2. The 5 Core Evaluation Pillars

VeriDex ADA evaluates websites against the internationally recognized **Web Content Accessibility Guidelines (WCAG 2.1 Level A and Level AA)**. Every audit evaluates five fundamental pillars:

```
+----------------------------------------------------------------------------------------+
|                          VeriDex ADA Evaluation Architecture                           |
+----------------------------------------------------------------------------------------+
          |                   |                   |                  |                  |
          v                   v                   v                  v                  v
   1. Visual & Color   2. Screen Reader     3. Keyboard Navigation  4. Forms & Inputs  5. Semantic
      Contrast            & ARIA Hierarchy     & Focusability          & Labels           Structure
   -----------------   ------------------   ----------------------  -----------------  --------------
   * 4.5:1 text ratio  * Descriptive alt    * Logical Tab order     * Explicit labels  * Heading tree
   * Non-text contrast * Landmark roles     * Visible focus rings   * Error messages   * Document lang
   * Zoom up to 200%   * ARIA attributes    * Zero keyboard traps   * Autocomplete     * Valid IDs
```

### Pillar 1: Visual Accessibility & Color Contrast
Visitors with low vision, aging eyes, or color blindness must be able to read all content comfortably.
- **Normal Text Contrast:** Requires a minimum contrast ratio of **4.5:1** between text and its background.
- **Large Text Contrast:** Large headings (18pt+ or 14pt+ bold) require a minimum ratio of **3:1**.
- **Interactive Component Contrast:** Buttons, form borders, and icon controls must maintain a **3:1** ratio against adjacent backgrounds.
- **Color Independence:** Information cannot be conveyed by color alone (e.g. "click the green button" must also have clear descriptive text or icons).
- **Responsive Zooming:** The page must remain readable and functional when zoomed up to 200% without horizontal scrolling or text overlap.

### Pillar 2: Screen Reader & Assistive Technology Compatibility
Blind and visually impaired visitors rely on screen readers (such as NVDA, JAWS, or Apple VoiceOver) to vocalize page contents.
- **Image Text Alternatives (`alt` text):** Every image, graphic, and logo must have clear descriptive alternative text. Purely decorative elements must be marked with empty `alt=""` or `role="presentation"`.
- **ARIA Roles & Attributes:** Verifies that Accessible Rich Internet Applications (ARIA) attributes (e.g., `aria-expanded`, `aria-haspopup`, `aria-label`) are used correctly according to W3C specifications.
- **Landmark Regions:** Ensures the page utilizes HTML5 landmark tags (`<header>`, `<nav>`, `<main>`, `<footer>`, `<aside>`) so screen reader users can jump straight to content without listening to repeated navigation headers on every page.
- **Element Uniqueness:** Prevents duplicate `id` attributes that corrupt screen reader document trees.

### Pillar 3: Keyboard Navigation & Operability
Millions of people cannot use a standard mouse due to tremors, arthritis, paralysis, or repetitive strain injuries. They navigate exclusively via the `Tab`, `Arrow`, and `Enter` keys.
- **Full Keyboard Accessibility:** Every interactive button, link, menu item, modal window, and form control must be operable using only a keyboard.
- **No Keyboard Traps:** Users must never get "stuck" inside a popup, date picker, or dropdown menu without a clear way to navigate away (such as pressing `Escape` or `Tab`).
- **High-Visibility Focus Indicators:** When a user tabs through elements, a crisp, high-contrast visual outline must clearly indicate which element currently holds focus.
- **Bypass Blocks (Skip to Main Content):** Sites must provide a hidden "Skip to content" mechanism allowing keyboard users to bypass long navigation headers directly.

### Pillar 4: Form Controls & Input Reliability
Forms are where conversions happen (leads, sign-ups, checkouts, and logins). Inaccessible forms prevent users with disabilities from buying or registering.
- **Explicit Labels:** Every input field, checkbox, radio button, and dropdown must have an associated programmatic `<label>` or `aria-label`.
- **Error Identification & Recovery:** When a submission fails (e.g., an invalid email format), the error must be announced in text and linked directly to the offending input, not just shown with a red border.
- **Sensible Autocomplete:** Contact inputs must support standard browser autocomplete tokens (`email`, `tel`, `address-line1`) to assist visitors with cognitive or motor limitations.

### Pillar 5: Document Semantics & Structure
The foundational architecture of the web page must follow semantic HTML standards.
- **Document Language (`<html lang="...">`):** Ensures the language of the page (e.g., `lang="en"`) is declared so speech synthesizers load the correct pronunciation dictionary.
- **Meaningful Title:** The page must have a descriptive `<title>` tag identifying the current page and company name.
- **Logical Heading Hierarchy:** Headings must follow a strict sequential hierarchy (`<h1>` down to `<h2>`, `<h3>`) without skipping levels for visual styling alone.
- **Viewport Zoom Capability:** Prevents restrictive `user-scalable=no` or `maximum-scale=1.0` metadata tags that block users from zooming on mobile devices.

---

## 3. The Scoring Methodology (How the 0–100 Score is Calculated)

VeriDex ADA uses a **transparent, severity-weighted mathematical deduction algorithm** rather than an arbitrary "guess". Every scan starts with a perfect score of **100 points**. Points are deducted based on the severity of the accessibility barriers discovered:

### Deduction Weighting by Severity (Scoring Engine v1.0.0)

In the production engine (`AccessibilityScanner.cs`), each rule violation deducts points based on its severity rating multiplied by the number of affected elements (capped at 5 nodes per rule to prevent a single repeated element from zeroing out the entire site score):

| Impact Level | Deduction per Node (Capped at 5 Nodes) | Max Deduction per Rule Violation | Real-World Accessibility Impact |
|---|:---:|:---:|---|
| **Critical** | **-10.0 Points / Node** | **-50.0 Points** | **Completely prevents access.** Users with disabilities cannot proceed. Examples: Missing form labels on checkout fields, keyboard traps, unlabelled primary action buttons. |
| **Serious** | **-5.0 Points / Node** | **-25.0 Points** | **Severely degrades usability.** Severe difficulty completing tasks. Examples: Unreadable text due to severe contrast failures, images missing alt text in key navigation links. |
| **Moderate** | **-2.0 Points / Node** | **-10.0 Points** | **Causes frustration or confusion.** Suboptimal experience requiring workarounds. Examples: Skipped heading levels, redundant link descriptions, missing secondary landmarks. |
| **Minor** | **-0.5 Points / Node** | **-2.5 Points** | **Cosmetic or low-impact annoyance.** Minor technical deviations. Examples: Non-optimal accesskey usage, minor ARIA attribute formatting inconsistencies. |
| **Incomplete** | **-0.2 Points / Check** | *Per check* | **Ambiguous or unverifiable checks.** Test cases requiring manual verification. |








### The Mathematical Formula

$$\text{Total Deductions} = \sum_{v \in \text{Violations}} \Big(w_{\text{impact}}(v) \times \min(|v.\text{nodes}|, 5)\Big) + (| \text{Incomplete} | \times 0.2)$$

$$\text{Final Score} = \text{round}\Big(\max\big(0, \, 100 - \text{Total Deductions}\big)\Big)$$

### Multi-Page Aggregate Scoring
When running a **Site-Wide Crawl** (up to 50 pages), the platform audits each page independently and calculates the final domain score as the arithmetic mean across all audited routes:

$$\text{Domain Score} = \text{round}\left(\frac{1}{P} \sum_{i=1}^{P} \text{Score}_{\text{page } i}\right)$$

*(where $P$ is the number of successfully crawled pages).*

---

## 4. Score Tiers & Business Risk Matrix

| Score Range | Conformance Rating | Color Indicator | Business & Legal Meaning |
|:---:|---|---|---|
| **90 – 100** | **Excellent (WCAG 2.1 AA Conforming)** | Emerald Green | **Low Legal & Commercial Risk.** The website demonstrates high accessibility hygiene. Minimal barriers present. Highly defensible against legal scrutiny. |
| **70 – 89** | **Good (Minor Remediations Needed)** | Antique Gold | **Moderate Risk.** Core functionality is generally accessible, but specific elements (often contrast or form tags) fail standards and need engineering attention. |
| **50 – 69** | **Fair (Substantial Barriers)** | Terracotta Copper | **High Legal & Usability Risk.** Several major barriers prevent visitors with visual or motor impairments from using the site. Vulnerable to demand letters. |
| **0 – 49** | **Critical ADA Litigation Risk** | Crimson Red | **Severe Exposure.** Systemic accessibility failures across navigation, forms, and visual structure. Immediate remediation required. |

---

## 5. How It Works Under the Hood

Unlike simplistic online "checkers" that merely fetch HTML text with a basic script, VeriDex ADA uses an enterprise-grade execution pipeline:

```
+-----------------------------------------------------------------------------------------+
|                          VeriDex ADA Execution Pipeline                                 |
+-----------------------------------------------------------------------------------------+
  1. Target Input        2. SSRF Security Gate     3. Headless Chromium     4. axe-core Engine
  ------------------     ---------------------     --------------------     ------------------
  User submits URL       Validates domain, IP,     Spawns isolated          Executes in-memory
  and selects scope      blocks private ranges,    browser context, runs    audit on fully
  (1 or up to 50 pages)  cloud metadata & loops    JS, renders styles & DOM rendered application
                                                           |
                                                           v
  7. Instant Action      6. Executive PDF Export   5. BFS Multi-Page Crawl
  ------------------     -----------------------   -----------------------
  Deploy on-site         Chromium vector print     Discovers internal links,
  accessibility widget   generates boardroom-      isolates subpage DOMs,
  for visitor tools      ready A4 audit report     and averages scores
```

1. **Real Headless Chromium Browser:** Executes the target URL in a real browser session. This means it evaluates **modern Single Page Apps (React, Vue, Angular, Next.js)**, dynamic JavaScript menus, single-page checkouts, and computed CSS colors exactly as real visitors experience them.
2. **In-Memory axe-Core Engine:** Injects the world's most trusted accessibility evaluation engine directly from server memory (bypassing CDN delays and strict Content Security Policies).
3. **Automated Site-Wide Crawler:** Discovers internal links and crawls deep into user journeys (e.g. `/about`, `/services`, `/contact`, `/pricing`), tagging each violation with its exact route so developers don't have to guess where an issue occurred.
4. **SubPage Isolation:** Every crawled page runs in a dedicated browser tab destroyed in a `finally` block, ensuring zero memory leaks and 100% isolation between pages.
5. **Boardroom-Ready PDF Export:** Leverages Chromium's native print engine to produce pixel-perfect, vector A4 PDF reports with executive summaries, compliance ratings, multi-page tables, and code snippets.

---

## 6. The Two-Pronged Advantage: Audit Engine + Remediation Widget

Most accessibility products offer either a diagnostic scanner OR an overlay widget. VeriDex ADA combines both into an end-to-end compliance loop:

```
+------------------------------------------------------------------------+
|                   The Complete Compliance Lifecycle                    |
+------------------------------------------------------------------------+
          +----------------------------------------------+
          |  1. Diagnostic Engine (Audit & PDF Report)   |
          |  Identifies root-cause source code issues    |
          |  and provides code snippets for developers.  |
          +----------------------v-----------------------+
                                 |
                                 v
          +----------------------------------------------+
          |  2. Remediation Widget (Client Accommodations)|
          |  Delivers instant assistive toggles (text    |
          |  zoom, contrast, dyslexia font, focus ruler) |
          |  while development teams resolve code.       |
          +----------------------------------------------+
```

1. **Why Audits Alone Aren't Enough:** Auditing identifies what is broken, but engineering sprints take weeks or months to deploy fixes. In the meantime, visitors struggle and legal risk persists.
2. **Why Widgets Alone Aren't Enough:** Widgets can adjust contrast or enlarge text, but they cannot magically rewrite bad server HTML or fix broken screen-reader semantics. Legal courts have repeatedly ruled that widgets alone do not grant immunity from the ADA.
3. **The Hybrid Solution:** VeriDex ADA gives you the diagnostic scanner to achieve true structural compliance, while providing the embeddable widget to give immediate assistance to your visitors today.

---

## 7. Business Value & ROI Comparison

| Factor | Traditional Manual Agency Audit | Generic Accessibility Overlay | VeriDex ADA Platform |
|---|---|---|---|
| **Cost** | **$10,000 – $40,000+** per audit | $500 – $2,000/yr (subscription) | **Included with your host deployment** |
| **Turnaround Time** | 3 to 8 weeks | Instant | **5 to 30 seconds** |
| **Scan Scope** | Limited sample of 5–10 pages | None (does not audit) | **Configurable (Single Page or up to 50 Pages with Sitemap Discovery)** |
| **Source Code Remediation** | Lengthy manual PDF report | No source code insights | **Exact CSS selectors + code fixes** |
| **Deliverables** | Manual document | None | **Instant Vector A4 PDF + Structured CSV Download** |
| **Continuous Verification** | Extra fee per re-audit | None | **Unlimited recurring audits** |
| **Legal Defensibility** | High | Low (often targeted by lawsuits) | **High (Hybrid Audit + Widget)** |

---

## 8. Summary for Stakeholders

> **"If you can't measure it, you can't fix it. If you don't fix it, you are turning away 16% of your audience and inviting avoidable legal exposure."**

VeriDex ADA delivers clarity, precision, and practical tools:
- **For Executives:** A clean 0–100 score, clear risk ratings, and downloadable PDF reports for board meetings, investors, or insurers.
- **For Developers:** Exact element selectors, HTML snippets, failure explanations, and WCAG references.
- **For End Users:** An instant accessibility widget with 18+ accommodations, voice screen reader, and 5 one-click profiles that respects their preferences and preserves their dignity.
