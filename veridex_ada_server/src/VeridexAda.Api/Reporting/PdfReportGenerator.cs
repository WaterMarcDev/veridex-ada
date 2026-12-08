using System.Net;
using System.Text;
using VeridexAda.Api.Contracts;
using VeridexAda.Api.Scanning;
using VeridexAda.Api.Storage;

namespace VeridexAda.Api.Reporting;

public class PdfReportGenerator
{
    private readonly AccessibilityScanner _scanner;
    private readonly ILogger<PdfReportGenerator> _logger;

    public PdfReportGenerator(AccessibilityScanner scanner, ILogger<PdfReportGenerator> logger)
    {
        _scanner = scanner;
        _logger = logger;
    }

    public async Task<byte[]> GenerateReportPdfAsync(ScanEntity scan, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Generating PDF report for scan {ScanId} ({Url})", scan.Id, scan.Url);
        var html = BuildReportHtml(scan);
        return await _scanner.RenderHtmlToPdfAsync(html, cancellationToken);
    }

    public string BuildReportHtml(ScanEntity scan)
    {
        var result = scan.Result ?? new ScanResult
        {
            Score = 0,
            ScoringVersion = "1.0",
            ViolationCount = 0,
            PassCount = 0,
            IncompleteCount = 0,
            ScanDurationSeconds = 0,
            Metadata = new PageMetadata { Title = "Scan Incomplete", Url = scan.Url, ScannedAt = DateTime.UtcNow },
            Violations = new List<Violation>(),
            Passes = new List<Pass>(),
            Incomplete = new List<Incomplete>()
        };

        var score = result.Score;
        var scoreColor = score >= 90 ? "#059669" : score >= 70 ? "#d97706" : score >= 50 ? "#ea580c" : "#dc2626";
        var scoreBg = score >= 90 ? "#ecfdf5" : score >= 70 ? "#fffbeb" : score >= 50 ? "#fff7ed" : "#fef2f2";
        var scoreBadgeText = score >= 90 ? "WCAG 2.1 AA EXCELLENT" : score >= 70 ? "NEEDS MINOR ATTENTION" : score >= 50 ? "SUBSTANTIAL BARRIERS" : "CRITICAL ADA RISK";
        var scoreSummary = score >= 90
            ? "The target digital property demonstrates high adherence to WCAG 2.1 Level AA criteria with few or no critical accessibility barriers detected."
            : score >= 70
                ? "The digital property demonstrates moderate accessibility, though certain elements exhibit color contrast, ARIA structure, or labeling violations."
                : score >= 50
                    ? "The digital property exhibits multiple significant accessibility violations that may impede visitors with visual, motor, or auditory impairments."
                    : "The digital property contains serious systemic accessibility violations across foundational elements, presenting heightened ADA Title III litigation and usability risk.";

        var isMultiPage = (result.ScannedPages?.Count ?? 0) > 1;
        var totalPages = result.ScannedPages?.Count ?? 1;

        var criticalCount = result.Violations.Count(v => v.Impact.Equals("critical", StringComparison.OrdinalIgnoreCase));
        var seriousCount = result.Violations.Count(v => v.Impact.Equals("serious", StringComparison.OrdinalIgnoreCase));
        var moderateCount = result.Violations.Count(v => v.Impact.Equals("moderate", StringComparison.OrdinalIgnoreCase));
        var minorCount = result.Violations.Count(v => v.Impact.Equals("minor", StringComparison.OrdinalIgnoreCase));

        var sb = new StringBuilder();

        sb.AppendLine("<!DOCTYPE html>");
        sb.AppendLine("<html lang=\"en\">");
        sb.AppendLine("<head>");
        sb.AppendLine("  <meta charset=\"utf-8\" />");
        sb.AppendLine("  <title>VeriDex ADA Compliance Audit Report</title>");
        sb.AppendLine("  <style>");
        sb.AppendLine(@"
    * { box-sizing: border-box; margin: 0; padding: 0; }
    body {
      font-family: -apple-system, BlinkMacSystemFont, 'Segoe UI', Roboto, Helvetica, Arial, sans-serif;
      color: #0f172a;
      background: #ffffff;
      line-height: 1.5;
      font-size: 13px;
      -webkit-print-color-adjust: exact;
      print-color-adjust: exact;
    }
    
    .report-container {
      padding: 0;
      max-width: 100%;
    }

    .no-break {
      page-break-inside: avoid;
    }

    .page-break {
      page-break-after: always;
    }

    /* Header Bar */
    .header-banner {
      background: #15100f;
      color: #f8f5ef;
      padding: 24px 28px;
      border-radius: 8px;
      margin-bottom: 24px;
      display: flex;
      justify-content: space-between;
      align-items: center;
      border-left: 6px solid #c64e27;
    }

    .brand-title {
      font-size: 20px;
      font-weight: 800;
      letter-spacing: -0.02em;
      color: #ffffff;
      display: flex;
      align-items: center;
      gap: 8px;
    }

    .brand-accent {
      color: #c64e27;
    }

    .brand-sub {
      font-size: 11px;
      color: #94a3b8;
      font-weight: 500;
      letter-spacing: 0.05em;
      text-transform: uppercase;
      margin-top: 2px;
    }

    .header-meta {
      text-align: right;
      font-size: 11px;
      color: #94a3b8;
    }

    .header-meta strong {
      color: #ffffff;
    }

    /* Target Overview Box */
    .overview-box {
      border: 1px solid #e2e8f0;
      border-radius: 8px;
      padding: 16px 20px;
      background: #f8fafc;
      margin-bottom: 24px;
      display: grid;
      grid-template-columns: 2fr 1fr 1fr;
      gap: 16px;
    }

    .meta-group dt {
      font-size: 10px;
      font-weight: 700;
      text-transform: uppercase;
      color: #64748b;
      letter-spacing: 0.04em;
      margin-bottom: 3px;
    }

    .meta-group dd {
      font-size: 13px;
      font-weight: 600;
      color: #0f172a;
      word-break: break-all;
    }

    /* Scorecard Hero */
    .scorecard-hero {
      border: 1px solid #e2e8f0;
      border-radius: 8px;
      padding: 22px 24px;
      margin-bottom: 24px;
      background: #ffffff;
      display: flex;
      gap: 28px;
      align-items: center;
      box-shadow: 0 1px 3px rgba(0,0,0,0.05);
    }

    .score-circle {
      width: 110px;
      height: 110px;
      border-radius: 50%;
      border: 6px solid " + scoreColor + @";
      background: " + scoreBg + @";
      display: flex;
      flex-direction: column;
      align-items: center;
      justify-content: center;
      flex-shrink: 0;
    }

    .score-number {
      font-size: 34px;
      font-weight: 800;
      line-height: 1;
      color: " + scoreColor + @";
    }

    .score-caption {
      font-size: 9px;
      font-weight: 700;
      letter-spacing: 0.08em;
      color: " + scoreColor + @";
      text-transform: uppercase;
      margin-top: 3px;
    }

    .score-narrative {
      flex: 1;
    }

    .badge-rating {
      display: inline-block;
      font-size: 10px;
      font-weight: 800;
      letter-spacing: 0.05em;
      color: " + scoreColor + @";
      background: " + scoreBg + @";
      border: 1px solid " + scoreColor + @";
      padding: 3px 8px;
      border-radius: 9999px;
      margin-bottom: 6px;
    }

    .score-headline {
      font-size: 16px;
      font-weight: 700;
      color: #0f172a;
      margin-bottom: 6px;
    }

    .score-desc {
      font-size: 12px;
      color: #475569;
      line-height: 1.5;
    }

    /* Key Metrics Grid */
    .metrics-grid {
      display: grid;
      grid-template-columns: repeat(4, 1fr);
      gap: 12px;
      margin-bottom: 24px;
    }

    .metric-card {
      border: 1px solid #e2e8f0;
      border-radius: 6px;
      padding: 12px 14px;
      background: #f8fafc;
      text-align: center;
    }

    .metric-value {
      font-size: 22px;
      font-weight: 800;
      line-height: 1.1;
      margin-bottom: 2px;
    }

    .metric-value.danger { color: #dc2626; }
    .metric-value.success { color: #059669; }
    .metric-value.warning { color: #d97706; }
    .metric-value.info { color: #0284c7; }

    .metric-label {
      font-size: 10px;
      font-weight: 600;
      color: #64748b;
      text-transform: uppercase;
      letter-spacing: 0.04em;
    }

    /* Impact Breakdown Row */
    .impact-summary {
      display: grid;
      grid-template-columns: repeat(4, 1fr);
      gap: 10px;
      margin-bottom: 26px;
    }

    .impact-chip {
      border-radius: 6px;
      padding: 10px 12px;
      display: flex;
      justify-content: space-between;
      align-items: center;
      font-size: 11px;
      font-weight: 600;
    }

    .impact-chip.critical { background: #fef2f2; border: 1px solid #fecaca; color: #991b1b; }
    .impact-chip.serious { background: #fff7ed; border: 1px solid #fed7aa; color: #c2410c; }
    .impact-chip.moderate { background: #fffbeb; border: 1px solid #fde68a; color: #b45309; }
    .impact-chip.minor { background: #f0f9ff; border: 1px solid #bae6fd; color: #0369a1; }

    .impact-chip-count {
      font-size: 14px;
      font-weight: 800;
    }

    /* Section Headers */
    .section-title {
      font-size: 15px;
      font-weight: 800;
      color: #0f172a;
      border-bottom: 2px solid #0f172a;
      padding-bottom: 6px;
      margin-bottom: 14px;
      display: flex;
      justify-content: space-between;
      align-items: baseline;
    }

    .section-count {
      font-size: 11px;
      font-weight: 600;
      color: #64748b;
    }

    /* Table Styling */
    .report-table {
      width: 100%;
      border-collapse: collapse;
      margin-bottom: 26px;
      font-size: 11px;
    }

    .report-table th {
      background: #0f172a;
      color: #ffffff;
      padding: 8px 10px;
      font-weight: 700;
      text-align: left;
      font-size: 10px;
      text-transform: uppercase;
      letter-spacing: 0.03em;
    }

    .report-table td {
      padding: 8px 10px;
      border-bottom: 1px solid #e2e8f0;
      color: #334155;
      vertical-align: middle;
    }

    .report-table tr:nth-child(even) td {
      background: #f8fafc;
    }

    .badge-score-sm {
      display: inline-block;
      padding: 2px 6px;
      border-radius: 4px;
      font-weight: 800;
      font-size: 11px;
    }

    /* Violation Cards */
    .violation-card {
      border: 1px solid #e2e8f0;
      border-radius: 6px;
      padding: 14px 16px;
      margin-bottom: 14px;
      background: #ffffff;
      box-shadow: 0 1px 2px rgba(0,0,0,0.03);
    }

    .violation-card-header {
      display: flex;
      justify-content: space-between;
      align-items: flex-start;
      margin-bottom: 6px;
      gap: 12px;
    }

    .violation-rule-title {
      font-size: 13px;
      font-weight: 700;
      color: #0f172a;
    }

    .violation-impact-badge {
      font-size: 9px;
      font-weight: 800;
      text-transform: uppercase;
      letter-spacing: 0.06em;
      padding: 2px 7px;
      border-radius: 9999px;
      flex-shrink: 0;
    }

    .violation-impact-critical { background: #dc2626; color: #ffffff; }
    .violation-impact-serious { background: #ea580c; color: #ffffff; }
    .violation-impact-moderate { background: #d97706; color: #ffffff; }
    .violation-impact-minor { background: #0284c7; color: #ffffff; }

    .violation-desc {
      font-size: 11px;
      color: #475569;
      margin-bottom: 8px;
      line-height: 1.45;
    }

    .violation-tags {
      display: flex;
      flex-wrap: wrap;
      gap: 4px;
      margin-bottom: 10px;
    }

    .v-tag {
      font-size: 9px;
      background: #f1f5f9;
      color: #475569;
      padding: 1px 5px;
      border-radius: 3px;
      border: 1px solid #e2e8f0;
      font-family: ui-monospace, SFMono-Regular, Menlo, monospace;
    }

    .node-box {
      background: #f8fafc;
      border-left: 3px solid #c64e27;
      border-radius: 0 4px 4px 0;
      padding: 8px 12px;
      margin-top: 6px;
      font-size: 10.5px;
    }

    .node-selector {
      font-family: ui-monospace, SFMono-Regular, Menlo, monospace;
      color: #91311e;
      font-weight: 600;
      word-break: break-all;
      margin-bottom: 4px;
    }

    .node-failure {
      color: #475569;
      line-height: 1.4;
      font-size: 10px;
    }

    .node-html {
      font-family: ui-monospace, SFMono-Regular, Menlo, monospace;
      font-size: 9.5px;
      background: #ffffff;
      border: 1px solid #e2e8f0;
      padding: 4px 6px;
      border-radius: 3px;
      color: #0f172a;
      overflow-x: hidden;
      white-space: pre-wrap;
      word-break: break-all;
      margin-top: 4px;
    }

    /* Disclaimer & Footer */
    .disclaimer-box {
      border: 1px solid #e2e8f0;
      background: #f8fafc;
      border-radius: 6px;
      padding: 14px 18px;
      font-size: 10.5px;
      color: #64748b;
      line-height: 1.5;
      margin-top: 26px;
    }

    .disclaimer-title {
      font-weight: 700;
      color: #0f172a;
      margin-bottom: 4px;
      font-size: 11px;
    }

    .widget-callout {
      background: #fdf6f2;
      border: 1px solid #f5ddd1;
      border-left: 4px solid #c64e27;
      border-radius: 6px;
      padding: 14px 18px;
      margin-top: 20px;
      font-size: 11px;
    }

    .widget-callout strong {
      color: #91311e;
      font-size: 12px;
      display: block;
      margin-bottom: 4px;
    }

    .auth-warning-callout {
      background: #fffbeb;
      border: 1px solid #fcd34d;
      border-left: 4px solid #d97706;
      border-radius: 6px;
      padding: 12px 16px;
      margin-bottom: 18px;
      font-size: 11px;
      color: #78350f;
    }

    .auth-warning-callout strong {
      display: block;
      font-size: 12px;
      color: #92400e;
      margin-bottom: 4px;
    }

    .auth-verified-pill {
      display: inline-block;
      margin-left: 6px;
      padding: 2px 7px;
      border-radius: 4px;
      background: #ecfdf5;
      border: 1px solid #a7f3d0;
      color: #065f46;
      font-size: 10px;
      font-weight: 700;
      text-transform: uppercase;
    }
  </style>");
        sb.AppendLine("</head>");
        sb.AppendLine("<body>");
        sb.AppendLine("<div class=\"report-container\">");

        var standardLabel = (result.Standard?.ToLowerInvariant()) switch
        {
            "wcag2aa" => "WCAG 2.0 Level AA",
            "wcag21aa" => "WCAG 2.1 Level AA",
            "wcag22aa" => "WCAG 2.2 Level AA",
            "section508" => "Section 508",
            _ => "Full Standard (All Rules)"
        };

        // Header Banner
        sb.AppendLine("  <div class=\"header-banner\">");
        sb.AppendLine("    <div>");
        sb.AppendLine("      <div class=\"brand-title\">VERI<span class=\"brand-accent\">DEX</span> ADA</div>");
        sb.AppendLine("      <div class=\"brand-sub\">Enterprise Web Accessibility Audit Report</div>");
        sb.AppendLine("    </div>");
        sb.AppendLine("    <div class=\"header-meta\">");
        sb.AppendLine($"      <div>Audit ID: <strong>{WebUtility.HtmlEncode(scan.Id)}</strong></div>");
        sb.AppendLine($"      <div>Date: <strong>{DateTime.UtcNow:MMM dd, yyyy HH:mm} UTC</strong></div>");
        sb.AppendLine($"      <div>Standard: <strong>{WebUtility.HtmlEncode(standardLabel)}</strong></div>");
        sb.AppendLine("    </div>");
        sb.AppendLine("  </div>");

        // Target Overview Box
        sb.AppendLine("  <div class=\"overview-box\">");
        sb.AppendLine("    <div class=\"meta-group\">");
        sb.AppendLine("      <dt>Target URL</dt>");
        sb.AppendLine($"      <dd>{WebUtility.HtmlEncode(scan.Url)}</dd>");
        sb.AppendLine("    </div>");
        sb.AppendLine("    <div class=\"meta-group\">");
        sb.AppendLine("      <dt>Audit Scope</dt>");
        var scopeLabel = isMultiPage ? $"Site-Wide Crawl ({totalPages} Pages)" : "Single Page Audit";
        var authPill = !string.IsNullOrWhiteSpace(result.AuthenticatedModeUsed)
            ? $" <span class=\"auth-verified-pill\">Authenticated: {WebUtility.HtmlEncode(result.AuthenticatedModeUsed)}</span>"
            : string.Empty;
        sb.AppendLine($"      <dd>{scopeLabel}{authPill}</dd>");
        sb.AppendLine("    </div>");
        sb.AppendLine("    <div class=\"meta-group\">");
        sb.AppendLine("      <dt>Engine & Runtime</dt>");
        sb.AppendLine("      <dd>Chromium + axe-core</dd>");
        sb.AppendLine("    </div>");
        sb.AppendLine("  </div>");

        if (result.AuthWallDetected)
        {
            var reasonText = !string.IsNullOrWhiteSpace(result.AuthWallReason)
                ? result.AuthWallReason
                : "One or more protected routes redirected to an authentication screen. Re-run with test credentials, session cookie, or Playwright storageState for full coverage.";
            var dedupDetail = result.SkippedDuplicatePagesCount > 0
                ? $" Deduplicated {result.SkippedDuplicatePagesCount} redundant redirect(s) to the login screen."
                : string.Empty;
            sb.AppendLine("  <div class=\"auth-warning-callout no-break\">");
            sb.AppendLine("    <strong>Authentication Wall Detected — Partial Crawl Coverage</strong>");
            sb.AppendLine($"    <div>{WebUtility.HtmlEncode(reasonText + dedupDetail)}</div>");
            sb.AppendLine("  </div>");
        }

        // Scorecard Hero
        sb.AppendLine("  <div class=\"scorecard-hero no-break\">");
        sb.AppendLine("    <div class=\"score-circle\">");
        sb.AppendLine($"      <div class=\"score-number\">{score}</div>");
        sb.AppendLine($"      <div class=\"score-caption\">{(isMultiPage ? "Avg Score" : "Score")}</div>");
        sb.AppendLine("    </div>");
        sb.AppendLine("    <div class=\"score-narrative\">");
        sb.AppendLine($"      <div class=\"badge-rating\">{scoreBadgeText}</div>");
        sb.AppendLine($"      <div class=\"score-headline\">{(isMultiPage ? $"Domain Compliance Rating across {totalPages} pages" : "Page Compliance Assessment")}</div>");
        sb.AppendLine($"      <div class=\"score-desc\">{scoreSummary}</div>");
        sb.AppendLine("    </div>");
        sb.AppendLine("  </div>");

        // Metrics Grid
        sb.AppendLine("  <div class=\"metrics-grid no-break\">");
        sb.AppendLine("    <div class=\"metric-card\">");
        sb.AppendLine($"      <div class=\"metric-value danger\">{result.ViolationCount}</div>");
        sb.AppendLine("      <div class=\"metric-label\">Violations</div>");
        sb.AppendLine("    </div>");
        sb.AppendLine("    <div class=\"metric-card\">");
        sb.AppendLine($"      <div class=\"metric-value success\">{result.PassCount}</div>");
        sb.AppendLine("      <div class=\"metric-label\">Passed Checks</div>");
        sb.AppendLine("    </div>");
        sb.AppendLine("    <div class=\"metric-card\">");
        sb.AppendLine($"      <div class=\"metric-value warning\">{result.IncompleteCount}</div>");
        sb.AppendLine("      <div class=\"metric-label\">Incomplete / Needs Review</div>");
        sb.AppendLine("    </div>");
        sb.AppendLine("    <div class=\"metric-card\">");
        sb.AppendLine($"      <div class=\"metric-value info\">{result.ScanDurationSeconds:F1}s</div>");
        sb.AppendLine("      <div class=\"metric-label\">Audit Duration</div>");
        sb.AppendLine("    </div>");
        sb.AppendLine("  </div>");

        // Impact Summary
        sb.AppendLine("  <div class=\"impact-summary no-break\">");
        sb.AppendLine($"    <div class=\"impact-chip critical\"><span>Critical Impact</span><span class=\"impact-chip-count\">{criticalCount}</span></div>");
        sb.AppendLine($"    <div class=\"impact-chip serious\"><span>Serious Impact</span><span class=\"impact-chip-count\">{seriousCount}</span></div>");
        sb.AppendLine($"    <div class=\"impact-chip moderate\"><span>Moderate Impact</span><span class=\"impact-chip-count\">{moderateCount}</span></div>");
        sb.AppendLine($"    <div class=\"impact-chip minor\"><span>Minor Impact</span><span class=\"impact-chip-count\">{minorCount}</span></div>");
        sb.AppendLine("  </div>");

        // Multi-page table if crawled multiple pages
        if (isMultiPage && result.ScannedPages != null && result.ScannedPages.Count > 0)
        {
            sb.AppendLine("  <div class=\"no-break\">");
            sb.AppendLine("    <div class=\"section-title\">");
            sb.AppendLine("      <span>Crawled Pages Breakdown</span>");
            sb.AppendLine($"      <span class=\"section-count\">{result.ScannedPages.Count} Pages Audited</span>");
            sb.AppendLine("    </div>");
            sb.AppendLine("    <table class=\"report-table\">");
            sb.AppendLine("      <thead>");
            sb.AppendLine("        <tr>");
            sb.AppendLine("          <th style=\"width: 45%;\">Page Title & URL</th>");
            sb.AppendLine("          <th style=\"width: 15%; text-align: center;\">Score</th>");
            sb.AppendLine("          <th style=\"width: 15%; text-align: center;\">Violations</th>");
            sb.AppendLine("          <th style=\"width: 15%; text-align: center;\">Passes</th>");
            sb.AppendLine("          <th style=\"width: 10%; text-align: right;\">Duration</th>");
            sb.AppendLine("        </tr>");
            sb.AppendLine("      </thead>");
            sb.AppendLine("      <tbody>");

            foreach (var page in result.ScannedPages)
            {
                var pColor = page.Score >= 90 ? "#059669" : page.Score >= 70 ? "#d97706" : page.Score >= 50 ? "#ea580c" : "#dc2626";
                var pBg = page.Score >= 90 ? "#ecfdf5" : page.Score >= 70 ? "#fffbeb" : page.Score >= 50 ? "#fff7ed" : "#fef2f2";

                sb.AppendLine("        <tr>");
                sb.AppendLine($"          <td><strong>{WebUtility.HtmlEncode(page.Title ?? "Untitled")}</strong><br/><span style=\"color:#64748b; font-size:10px;\">{WebUtility.HtmlEncode(page.Url)}</span></td>");
                sb.AppendLine($"          <td style=\"text-align: center;\"><span class=\"badge-score-sm\" style=\"color:{pColor}; background:{pBg}; border:1px solid {pColor};\">{page.Score}</span></td>");
                sb.AppendLine($"          <td style=\"text-align: center; color:#dc2626; font-weight:700;\">{page.ViolationCount}</td>");
                sb.AppendLine($"          <td style=\"text-align: center; color:#059669; font-weight:700;\">{page.PassCount}</td>");
                sb.AppendLine($"          <td style=\"text-align: right; color:#64748b;\">{page.ScanDurationSeconds:F1}s</td>");
                sb.AppendLine("        </tr>");
            }

            sb.AppendLine("      </tbody>");
            sb.AppendLine("    </table>");
            sb.AppendLine("  </div>");
        }

        // Violations Section
        sb.AppendLine("  <div class=\"section-title\" style=\"margin-top: 14px;\">");
        sb.AppendLine("    <span>Detailed Accessibility Violations</span>");
        sb.AppendLine($"    <span class=\"section-count\">{result.Violations.Count} Rules Triggered</span>");
        sb.AppendLine("  </div>");

        if (result.Violations.Count == 0)
        {
            sb.AppendLine("  <div style=\"padding: 24px; text-align: center; background: #f0fdf4; border: 1px solid #bbf7d0; border-radius: 6px; color: #166534; font-weight: 600; margin-bottom: 24px;\">");
            sb.AppendLine("    ✓ Outstanding! Zero WCAG accessibility violations were identified during this automated audit session.");
            sb.AppendLine("  </div>");
        }
        else
        {
            // Sort violations by impact severity: critical first, then serious, moderate, minor
            var impactOrder = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
            {
                { "critical", 0 },
                { "serious", 1 },
                { "moderate", 2 },
                { "minor", 3 }
            };

            var sortedViolations = result.Violations
                .OrderBy(v => impactOrder.TryGetValue(v.Impact, out var rank) ? rank : 99)
                .ToList();

            int violationIndex = 1;
            foreach (var v in sortedViolations)
            {
                var impactClass = v.Impact.ToLowerInvariant() switch
                {
                    "critical" => "violation-impact-critical",
                    "serious" => "violation-impact-serious",
                    "moderate" => "violation-impact-moderate",
                    _ => "violation-impact-minor"
                };

                sb.AppendLine("  <div class=\"violation-card no-break\">");
                sb.AppendLine("    <div class=\"violation-card-header\">");
                sb.AppendLine($"      <div class=\"violation-rule-title\">#{violationIndex}. {WebUtility.HtmlEncode(v.Help)} <span style=\"font-size:11px; font-weight:500; color:#64748b;\">({WebUtility.HtmlEncode(v.Id)})</span></div>");
                sb.AppendLine($"      <span class=\"violation-impact-badge {impactClass}\">{WebUtility.HtmlEncode(v.Impact)}</span>");
                sb.AppendLine("    </div>");
                sb.AppendLine($"    <div class=\"violation-desc\">{WebUtility.HtmlEncode(v.Description)}</div>");

                if (v.Tags != null && v.Tags.Count > 0)
                {
                    sb.AppendLine("    <div class=\"violation-tags\">");
                    foreach (var tag in v.Tags)
                    {
                        sb.AppendLine($"      <span class=\"v-tag\">{WebUtility.HtmlEncode(tag)}</span>");
                    }
                    sb.AppendLine("    </div>");
                }

                if (v.Nodes != null && v.Nodes.Count > 0)
                {
                    sb.AppendLine($"    <div style=\"font-size: 10.5px; font-weight: 700; color: #334155; margin-bottom: 4px;\">Affected Elements ({v.Nodes.Count}):</div>");
                    
                    // Show up to 10 nodes per violation to keep the PDF actionable and clean
                    foreach (var node in v.Nodes.Take(10))
                    {
                        var target = Array.isArraySafe(node.Target);
                        sb.AppendLine("    <div class=\"node-box\">");
                        sb.AppendLine($"      <div class=\"node-selector\">{WebUtility.HtmlEncode(target)}</div>");
                        if (!string.IsNullOrWhiteSpace(node.FailureSummary))
                        {
                            sb.AppendLine($"      <div class=\"node-failure\">{WebUtility.HtmlEncode(node.FailureSummary)}</div>");
                        }
                        if (!string.IsNullOrWhiteSpace(node.Html))
                        {
                            var truncatedHtml = node.Html.Length > 200 ? node.Html[..200] + "..." : node.Html;
                            sb.AppendLine($"      <div class=\"node-html\">{WebUtility.HtmlEncode(truncatedHtml)}</div>");
                        }
                        sb.AppendLine("    </div>");
                    }

                    if (v.Nodes.Count > 10)
                    {
                        sb.AppendLine($"    <div style=\"font-size: 9.5px; color: #64748b; margin-top: 4px; font-style: italic;\">+ {v.Nodes.Count - 10} additional elements with identical violation pattern.</div>");
                    }
                }

                sb.AppendLine("  </div>");
                violationIndex++;
            }
        }

        // Passed Rules Summary
        if (result.Passes != null && result.Passes.Count > 0)
        {
            sb.AppendLine("  <div class=\"no-break\" style=\"margin-top: 20px;\">");
            sb.AppendLine("    <div class=\"section-title\">");
            sb.AppendLine("      <span>Verified Conformance Checks</span>");
            sb.AppendLine($"      <span class=\"section-count\">{result.Passes.Count} Rules Conforming</span>");
            sb.AppendLine("    </div>");
            sb.AppendLine("    <div style=\"display: grid; grid-template-columns: 1fr 1fr; gap: 8px; font-size: 10.5px; color: #334155;\">");
            
            foreach (var pass in result.Passes.Take(16))
            {
                sb.AppendLine($"      <div style=\"background: #f8fafc; border: 1px solid #e2e8f0; border-radius: 4px; padding: 6px 10px;\">✓ <strong>{WebUtility.HtmlEncode(pass.Help ?? pass.Id)}</strong></div>");
            }
            sb.AppendLine("    </div>");
            if (result.Passes.Count > 16)
            {
                sb.AppendLine($"    <div style=\"font-size: 9.5px; color: #64748b; margin-top: 6px; font-style: italic;\">+ {result.Passes.Count - 16} additional accessibility rules verified as compliant.</div>");
            }
            sb.AppendLine("  </div>");
        }

        // Widget Integration Recommendation Callout
        sb.AppendLine("  <div class=\"widget-callout no-break\">");
        sb.AppendLine("    <strong>Accelerate ADA Compliance with the VeriDex Instant Remediation Widget</strong>");
        sb.AppendLine("    Install the lightweight VeriDex script tag on your digital properties to immediately provide visitors with assistive tools—including high-contrast modes, dyslexia typography, cursor enlargement, line-height focus rulers, and automated accessibility overrides while development teams resolve source-code issues.");
        sb.AppendLine("  </div>");

        // Methodology & Legal Disclaimer
        sb.AppendLine("  <div class=\"disclaimer-box no-break\">");
        sb.AppendLine("    <div class=\"disclaimer-title\">Audit Methodology, Limitations & Legal Notice</div>");
        sb.AppendLine("    This report was generated by the VeriDex Automated Accessibility Audit Engine executing headless Chromium browser automation with axe-core rulesets covering Web Content Accessibility Guidelines (WCAG) 2.1 Level A and AA standards. In accordance with W3C guidance, automated scanners assess approximately 40% to 50% of WCAG success criteria; human manual evaluation using screen readers (such as NVDA, JAWS, VoiceOver), keyboard navigation testing, and user-journey flows are recommended for comprehensive certification and defense against Americans with Disabilities Act (ADA) Title III legal claims.");
        sb.AppendLine("  </div>");

        sb.AppendLine("</div>");
        sb.AppendLine("</body>");
        sb.AppendLine("</html>");

        return sb.ToString();
    }

    private static class Array
    {
        public static string isArraySafe(object? target)
        {
            if (target == null) return string.Empty;
            if (target is IEnumerable<string> list)
            {
                return string.Join(" ", list);
            }
            return target.ToString() ?? string.Empty;
        }
    }
}
