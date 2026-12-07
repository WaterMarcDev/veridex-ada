<template>
  <div class="methodology-page">
    <div class="container">
      <!-- Hero Header -->
      <header class="methodology-hero">
        <div class="eyebrow">AUDIT HEURISTICS & TRANSPARENT SCORING</div>
        <h1 class="hero-title">
          <span class="title-white">Our Approach &</span>
          <span class="title-orange">Methodology</span>
        </h1>
        <p class="hero-subtitle">
          A plain-English guide to how VeriDex ADA audits websites, evaluates WCAG 2.1 A/AA compliance, calculates severity-weighted scores, and leverages modern browser telemetry.
        </p>

        <!-- Quick Jump Navigation -->
        <nav class="quick-nav" aria-label="Page Sections">
          <a href="#lifecycle" class="quick-link">Audit Lifecycle</a>
          <a href="#criteria" class="quick-link">5 Core Criteria</a>
          <a href="#scoring" class="quick-link">Scoring Algorithm</a>
          <a href="#tech-stack" class="quick-link">Technology Stack</a>
          <a href="#remediation" class="quick-link">Instant Remediation</a>
        </nav>
      </header>

      <!-- Section 1: The Auditing Lifecycle -->
      <section id="lifecycle" class="doc-section">
        <div class="section-badge">DIAGNOSTIC ARCHITECTURE</div>
        <h2 class="section-title">The Real Browser Telemetry Approach</h2>
        <p class="section-intro">
          Most free online scanners merely download raw HTML files, missing dynamic menus, shopping carts, and interactive forms rendered via client-side JavaScript. VeriDex ADA launches a genuine headless Chromium browser to evaluate the live, fully-rendered Document Object Model (DOM).
        </p>

        <div class="pipeline-grid">
          <div class="pipeline-step">
            <div class="step-num">01</div>
            <h3 class="step-title">SSRF & Security Defense</h3>
            <p class="step-desc">
              Every target URL is validated against private IP ranges (IPv4/IPv6 loopbacks, subnets, and AWS/GCP cloud metadata endpoints) to guarantee zero Server-Side Request Forgery vulnerabilities.
            </p>
          </div>

          <div class="pipeline-step">
            <div class="step-num">02</div>
            <h3 class="step-title">Headless Chromium Launch</h3>
            <p class="step-desc">
              Using Microsoft Playwright, our backend launches disposable, isolated Chromium instances with a desktop viewport (1280x800) and waits for network requests to settle.
            </p>
          </div>

          <div class="pipeline-step">
            <div class="step-num">03</div>
            <h3 class="step-title">In-Memory axe-core Injection</h3>
            <p class="step-desc">
              Deque Systems' world-renowned <strong>axe-core</strong> engine (v4.10.2) is pre-cached in server memory and evaluated directly within the live page, eliminating CDN latency and CSP restrictions.
            </p>
          </div>

          <div class="pipeline-step">
            <div class="step-num">04</div>
            <h3 class="step-title">Multi-Page BFS Crawling</h3>
            <p class="step-desc">
              Our crawler discovers same-origin internal hyperlinks (filtering out static assets like PDFs or images) and audits up to 50 subpages in isolated lifecycles.
            </p>
          </div>

          <div class="pipeline-step">
            <div class="step-num">05</div>
            <h3 class="step-title">Severity-Weighted Scoring</h3>
            <p class="step-desc">
              Heuristics are converted into transparent deductions capped at 5 elements per rule, producing an executive scorecard, technical selector catalogue, and downloadable vector PDF report.
            </p>
          </div>
        </div>
      </section>

      <!-- Section 2: The 5 Core Criteria -->
      <section id="criteria" class="doc-section">
        <div class="section-badge">COMPLIANCE CRITERIA</div>
        <h2 class="section-title">The 5 Core Accessibility Pillars (WCAG 2.1 Level A & AA)</h2>
        <p class="section-intro">
          VeriDex ADA audits websites against the international Web Content Accessibility Guidelines (WCAG 2.1). We group over 90 automated rules into five fundamental human-centered pillars:
        </p>

        <div class="pillars-grid">
          <div class="pillar-card">
            <div class="pillar-header">
              <span class="pillar-icon">🎨</span>
              <h3 class="pillar-title">1. Visual & Color Contrast</h3>
            </div>
            <p class="pillar-desc">
              Ensures people with low vision, photophobia, or color blindness can clearly distinguish content.
            </p>
            <ul class="pillar-list">
              <li><strong>4.5:1 Contrast Ratio:</strong> Required for standard body text against background surfaces.</li>
              <li><strong>3:1 Contrast Ratio:</strong> Required for large headings, button borders, and form input controls.</li>
              <li><strong>200% Zoom Resiliency:</strong> Content must reflow without loss of function or horizontal scrolling.</li>
              <li><strong>Color Independence:</strong> Information must not rely solely on color (e.g. green/red icons).</li>
            </ul>
          </div>

          <div class="pillar-card">
            <div class="pillar-header">
              <span class="pillar-icon">⌨️</span>
              <h3 class="pillar-title">2. Full Keyboard Navigation</h3>
            </div>
            <p class="pillar-desc">
              Ensures visitors with tremors, paralysis, or motor impairments can browse without a mouse.
            </p>
            <ul class="pillar-list">
              <li><strong>Complete Key Operability:</strong> Every button, link, accordion, and menu must be actionable via <code>Tab</code>, <code>Enter</code>, and arrows.</li>
              <li><strong>No Keyboard Traps:</strong> Users must never get locked inside modal dialogs or embedded widgets.</li>
              <li><strong>Visible Focus Rings:</strong> Interactive elements must display a distinct visual outline when focused.</li>
              <li><strong>Logical Tab Order:</strong> Navigation sequence must strictly follow visual reading layout.</li>
            </ul>
          </div>

          <div class="pillar-card">
            <div class="pillar-header">
              <span class="pillar-icon">🔊</span>
              <h3 class="pillar-title">3. Screen Reader Compatibility</h3>
            </div>
            <p class="pillar-desc">
              Translates digital interfaces into spoken audio or braille for blind and low-vision visitors.
            </p>
            <ul class="pillar-list">
              <li><strong>Descriptive Image Alt Text:</strong> Informational images must explain content; decorative graphics must be hidden.</li>
              <li><strong>HTML5 Landmark Regions:</strong> <code>&lt;header&gt;</code>, <code>&lt;nav&gt;</code>, <code>&lt;main&gt;</code>, and <code>&lt;footer&gt;</code> tags enable quick structural jumping.</li>
              <li><strong>Accessible ARIA Roles:</strong> Dynamic widgets communicate expanded/collapsed states to assistive tech.</li>
              <li><strong>Meaningful Link Text:</strong> Replaces vague phrases like "click here" with self-explanatory destinations.</li>
            </ul>
          </div>

          <div class="pillar-card">
            <div class="pillar-header">
              <span class="pillar-icon">📝</span>
              <h3 class="pillar-title">4. Forms & Input Validation</h3>
            </div>
            <p class="pillar-desc">
              Guarantees visitors can complete sign-ups, checkout funnels, contact inquiries, and login forms.
            </p>
            <ul class="pillar-list">
              <li><strong>Programmatic Labels:</strong> Every input field must be explicitly associated with a <code>&lt;label&gt;</code> element.</li>
              <li><strong>Descriptive Error Notifications:</strong> Explains what mistake occurred in clear text rather than just turning borders red.</li>
              <li><strong>Autocomplete Metadata:</strong> Standard tokens (<code>email</code>, <code>name</code>, <code>address-line1</code>) speed up repetitive form filling.</li>
              <li><strong>Grouped Controls:</strong> Related radio buttons and checkboxes must be grouped in fieldsets with legends.</li>
            </ul>
          </div>

          <div class="pillar-card full-width-card">
            <div class="pillar-header">
              <span class="pillar-icon">🏛️</span>
              <h3 class="pillar-title">5. Document Semantics & Markup Architecture</h3>
            </div>
            <p class="pillar-desc">
              Verifies the structural blueprint of the webpage follows valid, standardized web semantics.
            </p>
            <div class="pillar-columns">
              <ul class="pillar-list">
                <li><strong>HTML Lang Attribute:</strong> <code>&lt;html lang="en"&gt;</code> ensures speech synthesizers use correct pronunciation rules.</li>
                <li><strong>Descriptive Page Title:</strong> Unique <code>&lt;title&gt;</code> tag informs visitors of their current location.</li>
              </ul>
              <ul class="pillar-list">
                <li><strong>Hierarchical Headings:</strong> Sequential progression (<code>&lt;h1&gt;</code> down to <code>&lt;h2&gt;</code>, <code>&lt;h3&gt;</code>) without skipped levels.</li>
                <li><strong>Unique Element IDs:</strong> Prevents duplicate DOM attributes from corrupting accessibility trees.</li>
              </ul>
            </div>
          </div>
        </div>
      </section>

      <!-- Section 3: The Scoring Methodology -->
      <section id="scoring" class="doc-section">
        <div class="section-badge">TRANSPARENT ALGORITHM</div>
        <h2 class="section-title">The Severity-Weighted 0–100 Scoring Methodology</h2>
        <p class="section-intro">
          Unlike subjective grading systems, VeriDex ADA applies a transparent, mathematical deduction model. Every audit begins with a baseline of <strong>100 points</strong>, with deductions calculated by violation impact and element frequency.
        </p>

        <!-- Deductions Table -->
        <div class="table-container">
          <table class="methodology-table">
            <thead>
              <tr>
                <th>Impact Level</th>
                <th>Deduction per Element</th>
                <th>Rule Cap (Max 5 Nodes)</th>
                <th>Real-World Accessibility Consequence</th>
              </tr>
            </thead>
            <tbody>
              <tr>
                <td><span class="badge badge-critical">Critical</span></td>
                <td class="deduction-val">-10.0 pts</td>
                <td class="cap-val">-50.0 pts</td>
                <td><strong>Complete barrier.</strong> Prevents users from completing core flows (e.g. unlabelled checkout submit button, keyboard trap).</td>
              </tr>
              <tr>
                <td><span class="badge badge-serious">Serious</span></td>
                <td class="deduction-val">-5.0 pts</td>
                <td class="cap-val">-25.0 pts</td>
                <td><strong>Severe impairment.</strong> Content or controls become extremely difficult to use (e.g. illegible color contrast, unlabelled image links).</td>
              </tr>
              <tr>
                <td><span class="badge badge-moderate">Moderate</span></td>
                <td class="deduction-val">-2.0 pts</td>
                <td class="cap-val">-10.0 pts</td>
                <td><strong>Frustration or confusion.</strong> Suboptimal user experience requiring workarounds (e.g. skipped heading levels, ambiguous link text).</td>
              </tr>
              <tr>
                <td><span class="badge badge-minor">Minor</span></td>
                <td class="deduction-val">-0.5 pts</td>
                <td class="cap-val">-2.5 pts</td>
                <td><strong>Cosmetic annoyance.</strong> Low-impact technical non-conformances (e.g. minor formatting or non-standard attribute syntax).</td>
              </tr>
              <tr>
                <td><span class="badge badge-incomplete">Incomplete</span></td>
                <td class="deduction-val">-0.2 pts</td>
                <td class="cap-val">Per check</td>
                <td><strong>Automated ambiguity.</strong> Complex rules where the engine detected potential issues requiring human verification.</td>
              </tr>
            </tbody>
          </table>
        </div>

        <!-- The 5-Node Cap Explanation -->
        <div class="callout-card">
          <div class="callout-icon">💡</div>
          <div class="callout-body">
            <h4 class="callout-title">Why We Cap Deductions at 5 Elements per Rule</h4>
            <p class="callout-text">
              In modern web design, global templates frequently repeat elements (e.g. a shopping bag icon in the header or copyright link in the footer). Without a cap, a single missing icon label repeated across 60 components would drop a website's score to zero. By capping deductions at <strong>5 nodes per rule</strong>, the engine heavily penalizes the flaw without drowning out other critical accessibility findings.
            </p>
          </div>
        </div>

        <!-- Formulas Box -->
        <div class="formula-card">
          <h4 class="formula-title">Mathematical Formula</h4>
          <div class="formula-display">
            <code>Page Score = Math.max(0, 100 - [ &Sigma; (Weight &times; Min(Nodes, 5)) + (Incomplete &times; 0.2) ])</code>
          </div>
          <p class="formula-note">
            For multi-page site crawls (up to 50 pages), the overall domain score is calculated as the arithmetic average of all individual audited subpage scores.
          </p>
        </div>

        <!-- Conformance Tiers -->
        <h3 class="subheading">Compliance Conformance Tiers</h3>
        <div class="tiers-grid">
          <div class="tier-card tier-green">
            <div class="tier-score">90 – 100</div>
            <div class="tier-name">Excellent</div>
            <div class="tier-status">Green Tier</div>
            <p class="tier-desc">Exemplary compliance with WCAG 2.1 Level A & AA. Negligible legal litigation exposure.</p>
          </div>
          <div class="tier-card tier-amber">
            <div class="tier-score">70 – 89</div>
            <div class="tier-name">Good</div>
            <div class="tier-status">Amber Tier</div>
            <p class="tier-desc">Solid accessibility foundation with minor or moderate technical adjustments required.</p>
          </div>
          <div class="tier-card tier-orange">
            <div class="tier-score">50 – 69</div>
            <div class="tier-name">Fair</div>
            <div class="tier-status">Orange Tier</div>
            <p class="tier-desc">Noticeable accessibility barriers that impede visitors with assistive technology. Remediation advised.</p>
          </div>
          <div class="tier-card tier-red">
            <div class="tier-score">0 – 49</div>
            <div class="tier-name">Poor</div>
            <div class="tier-status">Red Tier</div>
            <p class="tier-desc">Critical non-compliance. Significant barriers prevent access to primary tasks. High litigation risk.</p>
          </div>
        </div>
      </section>

      <!-- Section 4: Technology Stack -->
      <section id="tech-stack" class="doc-section">
        <div class="section-badge">ENGINEERING ECOSYSTEM</div>
        <h2 class="section-title">Our Technology Stack: What We Use and Why</h2>
        <p class="section-intro">
          Every component of VeriDex ADA was purposefully chosen for high-throughput performance, security, and zero external database overhead.
        </p>

        <div class="tech-grid">
          <div class="tech-card">
            <div class="tech-tag">BACKEND API</div>
            <h3 class="tech-title">ASP.NET Core (.NET 10)</h3>
            <p class="tech-why"><strong>Why We Use It:</strong> .NET 10 delivers native C# asynchronous concurrency, exceptional throughput, and strict static type safety.</p>
            <p class="tech-adv"><strong>Key Advantage:</strong> Scales smoothly across dozens of concurrent Playwright headless browser contexts without memory leaks.</p>
          </div>

          <div class="tech-card">
            <div class="tech-tag">BROWSER AUTOMATION</div>
            <h3 class="tech-title">Microsoft Playwright</h3>
            <p class="tech-why"><strong>Why We Use It:</strong> Directly drives headless Chromium via the Chrome DevTools Protocol (CDP), rendering full single-page JavaScript apps.</p>
            <p class="tech-adv"><strong>Key Advantage:</strong> Waits automatically for network and DOM idle states, guaranteeing high-fidelity accessibility evaluation.</p>
          </div>

          <div class="tech-card">
            <div class="tech-tag">RULES ENGINE</div>
            <h3 class="tech-title">axe-core (Deque Systems)</h3>
            <p class="tech-why"><strong>Why We Use It:</strong> The undisputed global standard for automated accessibility testing with near-zero false positive rates.</p>
            <p class="tech-adv"><strong>Key Advantage:</strong> Pre-cached in server memory and injected locally, bypassing external CDN network latency and strict site CSPs.</p>
          </div>

          <div class="tech-card">
            <div class="tech-tag">DOCUMENTATION PIPELINE</div>
            <h3 class="tech-title">Chromium Vector PDF Engine</h3>
            <p class="tech-why"><strong>Why We Use It:</strong> High-resolution vector printing direct from headless Chromium rather than fragile HTML-to-canvas hacks.</p>
            <p class="tech-adv"><strong>Key Advantage:</strong> Produces board-ready A4 PDF reports with executive summaries, violation catalogs, and exact code targets.</p>
          </div>

          <div class="tech-card">
            <div class="tech-tag">WEB CLIENT</div>
            <h3 class="tech-title">Vue 3 + TypeScript + Vite</h3>
            <p class="tech-why"><strong>Why We Use It:</strong> Vue 3's Composition API paired with Vite creates an ultra-fast, responsive single-page web client.</p>
            <p class="tech-adv"><strong>Key Advantage:</strong> Live polling updates during scans, smooth client-side filtering, and instant widget preview simulation.</p>
          </div>

          <div class="tech-card">
            <div class="tech-tag">MOBILE & DESKTOP</div>
            <h3 class="tech-title">Flutter 3.47 + Dart 3.13</h3>
            <p class="tech-why"><strong>Why We Use It:</strong> Cross-platform framework providing 100% native multi-platform compilation for Android, iOS, Windows, macOS, and Linux.</p>
            <p class="tech-adv"><strong>Key Advantage:</strong> Gives teams on-the-go audit triggering, push notifications, and local offline history archive inspection.</p>
          </div>

          <div class="tech-card">
            <div class="tech-tag">EMBEDDABLE WIDGET</div>
            <h3 class="tech-title">Shadow DOM + IIFE (veridex-ada.js)</h3>
            <p class="tech-why"><strong>Why We Use It:</strong> A zero-dependency script compiled into a standalone bundle, isolated inside the browser's Shadow DOM.</p>
            <p class="tech-adv"><strong>Key Advantage:</strong> Host website CSS styles cannot distort the widget, and the widget will never conflict with host JavaScript.</p>
          </div>

          <div class="tech-card">
            <div class="tech-tag">DATA STORAGE</div>
            <h3 class="tech-title">Thread-Safe JSON Repository</h3>
            <p class="tech-why"><strong>Why We Use It:</strong> Eliminates PostgreSQL, MySQL, or cloud database setup, drastically reducing operational complexity.</p>
            <p class="tech-adv"><strong>Key Advantage:</strong> Portable, atomic file-locked storage that deploys out-of-the-box in any Docker, container, or server environment.</p>
          </div>
        </div>
      </section>

      <!-- Section 5: Instant Remediation -->
      <section id="remediation" class="doc-section">
        <div class="section-badge">ON-DEMAND ACCOMMODATIONS</div>
        <h2 class="section-title">Instant Remediation: 18+ Accommodations &amp; 5 Accessibility Profiles</h2>
        <p class="section-intro">
          Audits identify code barriers; our embeddable widget empowers website visitors to immediately adapt the visual interface to their personal needs with built-in voice screen reading, assistive guides, and one-click cognitive profiles.
        </p>

        <div class="remediation-grid">
          <div class="remediation-item">
            <div class="rem-icon">🎙️</div>
            <div class="rem-content">
              <h4 class="rem-title">1. Built-in Voice Screen Reader</h4>
              <p class="rem-desc">Native Web Speech API text-to-speech with Play, Pause, Resume, Stop, 4 speed rates (0.8x to 1.5x), and real-time sentence click-to-read highlighting.</p>
            </div>
          </div>

          <div class="remediation-item">
            <div class="rem-icon">📏</div>
            <div class="rem-content">
              <h4 class="rem-title">2. Reading Mask / Focus Ruler</h4>
              <p class="rem-desc">Horizontal spotlight guide tracking the mouse pointer coordinates to maintain focus and prevent cognitive drift for readers with ADHD or dyslexia.</p>
            </div>
          </div>

          <div class="remediation-item">
            <div class="rem-icon">🖱️</div>
            <div class="rem-content">
              <h4 class="rem-title">3. High-Contrast Large Cursor</h4>
              <p class="rem-desc">Custom high-visibility oversized SVG pointer designed for visitors with motor dexterity limitations or low-vision conditions.</p>
            </div>
          </div>

          <div class="remediation-item">
            <div class="rem-icon">🛡️</div>
            <div class="rem-content">
              <h4 class="rem-title">4. 5 One-Click Profiles</h4>
              <p class="rem-desc">Instant holistic accommodation bundles: Seizure Safe, Vision Impaired, ADHD Friendly, Cognitive & Dyslexia, and Motor Skills.</p>
            </div>
          </div>

          <div class="remediation-item">
            <div class="rem-icon">🔍</div>
            <div class="rem-content">
              <h4 class="rem-title">5. Text Scaling (-2 to +5)</h4>
              <p class="rem-desc">Allows users with low vision to increase typography in 10% steps up to +50% without breaking button layouts or responsive grids.</p>
            </div>
          </div>

          <div class="remediation-item">
            <div class="rem-icon">🌓</div>
            <div class="rem-content">
              <h4 class="rem-title">6. High Contrast Inversion</h4>
              <p class="rem-desc">Inverts dark/light tones with a 1.3x contrast multiplier, making text easily legible for visitors with photophobia or cataracts.</p>
            </div>
          </div>

          <div class="remediation-item">
            <div class="rem-icon">⚪</div>
            <div class="rem-content">
              <h4 class="rem-title">7. Full Grayscale Mode</h4>
              <p class="rem-desc">Converts all visual assets to pure monochrome, eliminating color distraction for users with color vision deficiencies or sensory overload.</p>
            </div>
          </div>

          <div class="remediation-item">
            <div class="rem-icon">🏷️</div>
            <div class="rem-content">
              <h4 class="rem-title">8. Heading Hierarchy Highlighter</h4>
              <p class="rem-desc">Attaches visual badges to all &lt;h1&gt; through &lt;h6&gt; elements across the DOM for effortless landmark orientation.</p>
            </div>
          </div>

          <div class="remediation-item">
            <div class="rem-icon">🔗</div>
            <div class="rem-content">
              <h4 class="rem-title">9. Force Link Underlines</h4>
              <p class="rem-desc">Guarantees that all hyperlinks display an unambiguous underline, preventing reliance on color alone for link discovery.</p>
            </div>
          </div>

          <div class="remediation-item">
            <div class="rem-icon">📖</div>
            <div class="rem-content">
              <h4 class="rem-title">10. Dyslexia-Friendly Sans Font</h4>
              <p class="rem-desc">Switches complex serif or stylized fonts to clean, universally legible geometric sans-serif typography designed for reading clarity.</p>
            </div>
          </div>

          <div class="remediation-item">
            <div class="rem-icon">📐</div>
            <div class="rem-content">
              <h4 class="rem-title">11. Expanded Line &amp; Letter Spacing</h4>
              <p class="rem-desc">Increases leading and kerning, which significantly enhances text tracking and comprehension for users with cognitive challenges.</p>
            </div>
          </div>

          <div class="remediation-item">
            <div class="rem-icon">🎯</div>
            <div class="rem-content">
              <h4 class="rem-title">12. High-Visibility Focus Outline</h4>
              <p class="rem-desc">Paints a bold, high-contrast border around whichever element currently holds keyboard focus, facilitating seamless tab navigation.</p>
            </div>
          </div>

          <div class="remediation-item">
            <div class="rem-icon">🛑</div>
            <div class="rem-content">
              <h4 class="rem-title">13. Motion Suppression</h4>
              <p class="rem-desc">Disables CSS keyframe animations, auto-scrolling carousels, and parallax motion that could trigger vestibular disorders or motion sickness.</p>
            </div>
          </div>

          <div class="remediation-item">
            <div class="rem-icon">🖼️</div>
            <div class="rem-content">
              <h4 class="rem-title">14. Hide Distracting Media</h4>
              <p class="rem-desc">Suppresses decorative images, video backgrounds, and canvas elements to reduce sensory overload and enhance focus.</p>
            </div>
          </div>
        </div>

        <div class="persistence-box">
          <p>
            💾 <strong>Automatic Persistence:</strong> All user preferences are stored in the visitor's local browser storage (<code>localStorage</code>) and automatically persist across internal subpage transitions and future repeat visits.
          </p>
        </div>
      </section>

      <!-- Bottom CTA Card -->
      <section class="cta-banner">
        <h2 class="cta-title">Audit Your Website Against WCAG 2.1 Standards</h2>
        <p class="cta-desc">
          Run an instant, headless Chromium audit to benchmark your website's compliance score, locate accessibility barriers, and export executive PDF reports.
        </p>
        <div class="cta-actions">
          <router-link to="/audit" class="btn btn-primary btn-lg">Launch New Audit</router-link>
          <router-link to="/install" class="btn btn-secondary btn-lg">Get Free Embed Widget</router-link>
        </div>
      </section>
    </div>
  </div>
</template>

<script setup lang="ts">
// Methodology and Scoring Criteria documentation view
</script>

<style scoped>
.methodology-page {
  padding: 2.5rem 1.5rem 5rem;
}

.container {
  max-width: 1120px;
  margin: 0 auto;
}

/* Hero Section */
.methodology-hero {
  text-align: center;
  max-width: 820px;
  margin: 0 auto 3.5rem;
}

.eyebrow {
  display: inline-block;
  font-size: 0.75rem;
  font-weight: 800;
  letter-spacing: 0.12em;
  color: var(--color-primary);
  background: rgba(255, 85, 0, 0.12);
  border: 1px solid rgba(255, 85, 0, 0.3);
  padding: 0.25rem 0.75rem;
  border-radius: 4px;
  margin-bottom: 1.25rem;
}

.hero-title {
  font-size: 2.75rem;
  font-weight: 800;
  line-height: 1.2;
  letter-spacing: -0.03em;
  margin-bottom: 1rem;
}

.title-white {
  color: var(--color-text-white);
  display: block;
}

.title-orange {
  color: var(--color-primary);
  display: block;
}

.hero-subtitle {
  font-size: 1.125rem;
  line-height: 1.6;
  color: var(--color-text-body);
  margin-bottom: 2rem;
}

/* Quick Jump Navigation */
.quick-nav {
  display: flex;
  justify-content: center;
  flex-wrap: wrap;
  gap: 0.75rem;
}

.quick-link {
  font-size: 0.8125rem;
  font-weight: 600;
  color: var(--color-text-body);
  background: var(--color-bg-card);
  border: 1px solid var(--color-border);
  padding: 0.4rem 0.85rem;
  border-radius: 20px;
  text-decoration: none;
  transition: all 0.2s ease;
}

.quick-link:hover {
  color: var(--color-primary);
  border-color: var(--color-primary);
  background: rgba(255, 85, 0, 0.08);
}

/* Sections */
.doc-section {
  background: var(--color-bg-card);
  border: 1px solid var(--color-border);
  border-radius: 12px;
  padding: 2.5rem;
  margin-bottom: 3rem;
}

.section-badge {
  display: inline-block;
  font-size: 0.6875rem;
  font-weight: 800;
  letter-spacing: 0.1em;
  color: var(--color-accent);
  background: rgba(255, 161, 20, 0.12);
  border: 1px solid rgba(255, 161, 20, 0.3);
  padding: 0.2rem 0.6rem;
  border-radius: 4px;
  margin-bottom: 0.75rem;
}

.section-title {
  font-size: 1.75rem;
  font-weight: 800;
  color: var(--color-text-title);
  letter-spacing: -0.02em;
  margin-bottom: 0.75rem;
}

.section-intro {
  font-size: 1rem;
  line-height: 1.6;
  color: var(--color-text-body);
  margin-bottom: 2rem;
}

/* Pipeline Grid */
.pipeline-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(200px, 1fr));
  gap: 1.25rem;
}

.pipeline-step {
  background: var(--color-bg-input);
  border: 1px solid var(--color-border);
  border-radius: 8px;
  padding: 1.5rem;
  display: flex;
  flex-direction: column;
}

.step-num {
  font-size: 1.5rem;
  font-weight: 900;
  color: var(--color-primary);
  margin-bottom: 0.75rem;
}

.step-title {
  font-size: 1.05rem;
  font-weight: 700;
  color: var(--color-text-title);
  margin-bottom: 0.5rem;
}

.step-desc {
  font-size: 0.875rem;
  line-height: 1.5;
  color: var(--color-text-body);
}

/* Pillars Grid */
.pillars-grid {
  display: grid;
  grid-template-columns: repeat(2, 1fr);
  gap: 1.5rem;
}

.pillar-card {
  background: var(--color-bg-input);
  border: 1px solid var(--color-border);
  border-radius: 8px;
  padding: 1.75rem;
}

.full-width-card {
  grid-column: 1 / -1;
}

.pillar-header {
  display: flex;
  align-items: center;
  gap: 0.75rem;
  margin-bottom: 0.75rem;
}

.pillar-icon {
  font-size: 1.5rem;
}

.pillar-title {
  font-size: 1.15rem;
  font-weight: 700;
  color: var(--color-text-title);
}

.pillar-desc {
  font-size: 0.9375rem;
  color: var(--color-text-body);
  margin-bottom: 1rem;
  line-height: 1.5;
}

.pillar-list {
  list-style: none;
  padding: 0;
  display: flex;
  flex-direction: column;
  gap: 0.6rem;
}

.pillar-list li {
  font-size: 0.875rem;
  color: var(--color-text-body);
  line-height: 1.5;
  position: relative;
  padding-left: 1.25rem;
}

.pillar-list li::before {
  content: "•";
  color: var(--color-primary);
  font-size: 1.2rem;
  position: absolute;
  left: 0;
  top: -2px;
}

.pillar-columns {
  display: grid;
  grid-template-columns: 1fr 1fr;
  gap: 1.5rem;
}

/* Deductions Table */
.table-container {
  overflow-x: auto;
  margin-bottom: 1.75rem;
  border: 1px solid var(--color-border);
  border-radius: 8px;
  -webkit-overflow-scrolling: touch;
}

.methodology-table {
  width: 100%;
  min-width: 560px;
  border-collapse: collapse;
  text-align: left;
  font-size: 0.875rem;
}

.methodology-table th,
.methodology-table td {
  padding: 1rem 1.25rem;
  border-bottom: 1px solid var(--color-border);
}

.methodology-table th {
  background: var(--color-bg-input);
  color: var(--color-text-title);
  font-weight: 700;
  font-size: 0.8125rem;
  letter-spacing: 0.05em;
  text-transform: uppercase;
}

.methodology-table tbody tr:last-child td {
  border-bottom: none;
}

.methodology-table tbody tr:hover {
  background: var(--color-bg-surface-soft);
}

.deduction-val {
  color: var(--color-error);
  font-weight: 700;
  white-space: nowrap;
}

.cap-val {
  color: var(--color-accent);
  font-weight: 700;
  white-space: nowrap;
}

/* Badges */
.badge {
  display: inline-block;
  padding: 0.2rem 0.5rem;
  border-radius: 4px;
  font-size: 0.6875rem;
  font-weight: 800;
  letter-spacing: 0.06em;
  text-transform: uppercase;
}

.badge-critical {
  background: rgba(239, 68, 68, 0.15);
  color: var(--color-error);
  border: 1px solid rgba(239, 68, 68, 0.35);
}

.badge-serious {
  background: rgba(255, 106, 0, 0.15);
  color: var(--color-accent-orange);
  border: 1px solid rgba(255, 106, 0, 0.35);
}

.badge-moderate {
  background: rgba(245, 158, 11, 0.15);
  color: var(--color-warning);
  border: 1px solid rgba(245, 158, 11, 0.35);
}

.badge-minor {
  background: rgba(59, 130, 246, 0.15);
  color: #60a5fa;
  border: 1px solid rgba(59, 130, 246, 0.35);
}

.badge-incomplete {
  background: var(--color-badge-info-bg);
  color: var(--color-badge-info-text);
  border: 1px solid var(--color-badge-info-border);
}

/* Callout Card */
.callout-card {
  display: flex;
  gap: 1.25rem;
  background: rgba(255, 85, 0, 0.06);
  border: 1px solid rgba(255, 85, 0, 0.25);
  border-radius: 8px;
  padding: 1.25rem 1.5rem;
  margin-bottom: 1.75rem;
}

.callout-icon {
  font-size: 1.5rem;
  flex-shrink: 0;
}

.callout-title {
  font-size: 1rem;
  font-weight: 700;
  color: var(--color-text-title);
  margin-bottom: 0.35rem;
}

.callout-text {
  font-size: 0.875rem;
  line-height: 1.5;
  color: var(--color-text-body);
}

/* Formula Card */
.formula-card {
  background: var(--color-bg-dark);
  border: 1px solid var(--color-border);
  border-radius: 8px;
  padding: 1.5rem;
  margin-bottom: 2.5rem;
}

.formula-title {
  font-size: 0.9375rem;
  font-weight: 700;
  color: var(--color-text-title);
  margin-bottom: 0.75rem;
}

.formula-display {
  background: var(--color-bg-code);
  padding: 0.85rem 1.25rem;
  border-radius: 6px;
  border: 1px solid var(--color-border);
  overflow-x: auto;
  font-family: var(--font-mono);
  font-size: 0.9375rem;
  color: var(--color-accent);
  margin-bottom: 0.75rem;
}

.formula-note {
  font-size: 0.8125rem;
  color: var(--color-text-muted);
}

/* Subheading */
.subheading {
  font-size: 1.25rem;
  font-weight: 700;
  color: var(--color-text-title);
  margin-bottom: 1rem;
}

/* Tiers Grid */
.tiers-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(210px, 1fr));
  gap: 1rem;
}

.tier-card {
  border-radius: 8px;
  padding: 1.25rem;
  border: 1px solid var(--color-border);
  background: var(--color-bg-input);
}

.tier-score {
  font-size: 1.5rem;
  font-weight: 900;
  margin-bottom: 0.25rem;
}

.tier-name {
  font-size: 1rem;
  font-weight: 700;
  color: var(--color-text-title);
}

.tier-status {
  font-size: 0.6875rem;
  font-weight: 800;
  text-transform: uppercase;
  letter-spacing: 0.05em;
  margin-bottom: 0.6rem;
}

.tier-desc {
  font-size: 0.8125rem;
  line-height: 1.45;
  color: var(--color-text-body);
}

.tier-green .tier-score, .tier-green .tier-status { color: var(--color-success); }
.tier-amber .tier-score, .tier-amber .tier-status { color: var(--color-warning); }
.tier-orange .tier-score, .tier-orange .tier-status { color: var(--color-accent-orange); }
.tier-red .tier-score, .tier-red .tier-status { color: var(--color-error); }

/* Tech Grid */
.tech-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(240px, 1fr));
  gap: 1.25rem;
}

.tech-card {
  background: var(--color-bg-input);
  border: 1px solid var(--color-border);
  border-radius: 8px;
  padding: 1.5rem;
  display: flex;
  flex-direction: column;
}

.tech-tag {
  font-size: 0.625rem;
  font-weight: 800;
  letter-spacing: 0.1em;
  color: var(--color-primary);
  margin-bottom: 0.5rem;
}

.tech-title {
  font-size: 1.1rem;
  font-weight: 700;
  color: var(--color-text-title);
  margin-bottom: 0.75rem;
}

.tech-why, .tech-adv {
  font-size: 0.84rem;
  line-height: 1.45;
  color: var(--color-text-body);
  margin-bottom: 0.5rem;
}

.tech-why strong, .tech-adv strong {
  color: var(--color-text-title);
}

/* Remediation Grid */
.remediation-grid {
  display: grid;
  grid-template-columns: repeat(auto-fit, minmax(230px, 1fr));
  gap: 1.25rem;
  margin-bottom: 1.75rem;
}

.remediation-item {
  display: flex;
  gap: 1rem;
  background: var(--color-bg-input);
  border: 1px solid var(--color-border);
  border-radius: 8px;
  padding: 1.25rem;
}

.rem-icon {
  font-size: 1.5rem;
  flex-shrink: 0;
}

.rem-title {
  font-size: 0.9375rem;
  font-weight: 700;
  color: var(--color-text-title);
  margin-bottom: 0.35rem;
}

.rem-desc {
  font-size: 0.8125rem;
  line-height: 1.45;
  color: var(--color-text-body);
}

.persistence-box {
  background: var(--color-badge-success-bg);
  border: 1px solid var(--color-badge-success-border);
  border-radius: 8px;
  padding: 1rem 1.25rem;
  font-size: 0.875rem;
  color: var(--color-text-title);
}

/* CTA Banner */
.cta-banner {
  background: var(--color-hero-bg);
  border: 1px solid rgba(198, 78, 39, 0.3);
  border-radius: 12px;
  padding: 3rem 2rem;
  text-align: center;
}

.cta-title {
  font-size: 1.75rem;
  font-weight: 800;
  color: var(--color-text-title);
  margin-bottom: 0.75rem;
}

.cta-desc {
  font-size: 1rem;
  color: var(--color-text-body);
  max-width: 600px;
  margin: 0 auto 1.75rem;
  line-height: 1.5;
}

.cta-actions {
  display: flex;
  justify-content: center;
  gap: 1rem;
  flex-wrap: wrap;
}

.btn-lg {
  padding: 0.75rem 1.75rem;
  font-size: 0.9375rem;
}

/* Responsive */
@media (max-width: 768px) {
  .methodology-page {
    padding: 2rem 1rem 4rem;
  }

  .methodology-hero .hero-title {
    font-size: 2.1rem;
  }

  .doc-section {
    padding: 1.25rem 1rem;
  }

  .pillars-grid {
    grid-template-columns: 1fr;
  }

  .pillar-columns {
    grid-template-columns: 1fr;
  }

  .callout-card {
    flex-direction: column;
    gap: 0.75rem;
    padding: 1.25rem 1rem;
  }

  .cta-banner {
    padding: 2rem 1rem;
  }

  .cta-title {
    font-size: 1.4rem;
  }

  .cta-actions .btn {
    width: 100%;
  }
}
</style>

