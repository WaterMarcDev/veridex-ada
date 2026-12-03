# VeriDex ADA — Approach, Standards & Scoring Guide

**Prepared by:** Shubham Kunal  
**Standards Covered:** ADA Title III · WCAG 2.1 & 2.2 (Level A & AA) · Section 508

---

## 1. Why Website Accessibility Matters for Business

Just as physical stores need ramps and clear signage so every customer can walk in and shop, websites need clear structure so every visitor can read, browse, and buy.

- **Wider Market Reach:** More than **1 in 6 people globally** (over 1.3 billion people) experience a visual, motor, hearing, or cognitive challenge—representing **$13+ trillion** in annual spending power.
- **Legal Protection:** Thousands of ADA Title III website lawsuits are filed every year in the United States, with typical legal settlements and remediation costs ranging from **$25,000 to $150,000**.
- **Better Experience for Everyone:** High-contrast text, clean forms, and predictable keyboard navigation improve usability for mobile users, older adults, and busy shoppers alike.

---

## 2. Standards Covered: What They Check & Why

VeriDex ADA lets teams audit against individual regulatory benchmarks or run all rules together:

| Standard | What It Checks | Why It Matters |
|---|---|---|
| **ADA Title III** | Equal digital access to commercial websites and customer journeys across core user flows. | Primary U.S. legal standard referenced in website accessibility lawsuits and compliance settlements. |
| **WCAG 2.1 (Level A & AA)** | Color contrast (`4.5:1`), alt text, keyboard operability, form labels, landmarks, and screen-reader semantics. | The recognized global baseline cited by courts, regulators, and enterprise procurement teams. |
| **WCAG 2.2 (Level A & AA)** | Newer usability safeguards including clearer focus appearance, target sizing, and redundant entry checks. | Future-proofs customer experiences against the latest W3C accessibility recommendations. |
| **Section 508** | U.S. federal electronic & information technology accessibility rules aligned with WCAG standards. | Essential for public-sector, healthcare, defense, and education vendor contracts. |

---

## 3. How VeriDex ADA Audits Your Website

Many basic website checkers only scan a page's raw text file—meaning they miss menus, popups, shopping carts, and forms built with modern web tools (React, Next.js, Vue, Shopify, or WordPress).

VeriDex ADA inspects your site **the exact way a real visitor experiences it**, in four straightforward steps:

1. **Safety & Address Check:** Confirms the target website is a valid, public address and blocks private/internal server addresses before connecting.
2. **Real Browser Viewing:** Opens your website in an automated Chromium browser so JavaScript menus, fonts, and dynamic page elements load completely.
3. **Rule-by-Rule Inspection:** Runs industry-standard **axe-core** accessibility checks directly on the live rendered page (offline inside our server, with no third-party tracking).
4. **Site-Wide Crawl & Live Progress:** Audits either a single page (~2–4 seconds) or crawls up to **50 pages** across your site (discovering links and `/sitemap.xml`), showing live stage and page progress as it runs.

---

## 4. What We Check: The 5 Core Pillars

Every audit evaluates five practical areas derived from global accessibility guidelines:

| Pillar | What It Evaluates | Real-World Example |
|---|---|---|
| **1. Visual Clarity & Contrast** | Text and buttons stand out clearly from the background and stay readable when zoomed to 200%. | Light gray text on a white background is unreadable for low-vision visitors. |
| **2. Keyboard Navigation** | Everything clickable with a mouse can also be reached and triggered using only the `Tab`, `Enter`, and `Esc` keys. | A visitor with hand tremors cannot close a popup if `Esc` or `Tab` doesn't reach the Close button. |
| **3. Screen Reader Labels** | Images, icons, and buttons carry descriptive text alternatives so audio screen readers can read them aloud accurately. | A checkout "Cart" icon without a label sounds like an unnamed "button" to a blind shopper. |
| **4. Reliable Forms** | Every input box clearly tells assistive tools what it is for, and form errors explain in text how to fix them. | A red border alone on an invalid email box gives zero clue to someone who cannot see color. |
| **5. Clean Page Structure** | Pages declare their language, title, and logical headings (`Heading 1` → `Heading 2` → `Heading 3`) cleanly. | Proper headings let screen reader users jump straight to pricing or contact info in seconds. |

---

## 5. Understanding Your 0–100 Compliance Score

Every audited page starts at **100 points**. Points are subtracted only when real barriers are detected, weighted by how severely they block a visitor:

| Issue Severity | Points Deducted per Element | Max Deduction per Rule | What It Means for Visitors |
|---|---:|---:|---|
| **Critical** | -10.0 pts | -50.0 pts | **Blocks access completely.** Example: unlabeled checkout input or keyboard trap. |
| **Serious** | -5.0 pts | -25.0 pts | **Makes tasks very difficult.** Example: unreadable text contrast or missing image alt text. |
| **Moderate** | -2.0 pts | -10.0 pts | **Creates confusion.** Example: skipped heading levels or missing page landmarks. |
| **Minor** | -0.5 pts | -2.5 pts | **Small polish issue.** Example: minor markup formatting quirks. |
| **Needs Review** | -0.2 pts per item | — | Flagged areas that benefit from a quick human check. |

- **Fair Repeat-Element Cap:** If the same mistake repeats across 40 product cards in a list, VeriDex ADA caps that single rule's deduction at **5 elements**. That way, one repeated template fix doesn't unfairly wipe out your whole score, while your developers still receive the full list to fix in one place.
- **Full-Site Score:** When auditing multiple pages (up to 50), each page is scored individually and averaged into one overall domain score, alongside a page-by-page breakdown table.

### How to Read Your Rating

| Score | Rating | Recommended Action |
|:---:|---|---|
| **90 – 100** | **Excellent** | Strong accessibility posture and low risk. Keep running periodic checks after site updates. |
| **70 – 89** | **Good** | Solid baseline with a few targeted items (usually contrast or missing labels) for your team to clean up. |
| **50 – 69** | **Needs Attention** | Significant barriers are blocking some visitors. Prioritize Critical and Serious fixes promptly. |
| **0 – 49** | **High Risk** | Major roadblocks across navigation or forms. Address Critical barriers immediately and enable visitor tools. |

---

## 6. Instant Visitor Accommodations: The VeriDex ADA Widget

Fixing underlying website code can take development sprints. To help visitors **right away**, VeriDex ADA includes a one-line embeddable widget:

- **18+ Controls & 5 One-Click Profiles:** Tailored presets for *Seizure Safe*, *Vision Impaired*, *ADHD Friendly*, *Cognitive & Dyslexia*, and *Motor Skills*, plus a built-in read-aloud voice tool, contrast modes, text sizing, reading mask, and large cursor.
- **Safe for Any Website:** Runs in a shielded container (`Shadow DOM`) so it never breaks your brand layout or slows page load.
- **Account Key & Governance:** Each user account receives a unique site key (`data-site-key`) to track live website deployments, monitor popular accommodations, and allow platform administrators to manage or block domains when needed.

---

## 7. Platform Highlights at a Glance

- **Web & Mobile Apps:** Run audits, monitor live scan progress, export **Executive PDF** or **CSV** reports with download progress tracking, and manage widget sites from both the browser dashboard and the cross-platform mobile app.
- **Private Account History:** Every user signs in with secure account credentials so past audits and deployed widget sites stay organized and preserved permanently in **MongoDB**.
- **Built for Speed & Accuracy:** Powered by .NET 10, real Playwright Chromium automation, and offline axe-core diagnostics—delivering actionable reports in seconds instead of weeks.
