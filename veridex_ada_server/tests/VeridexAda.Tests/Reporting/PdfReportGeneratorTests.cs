using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using VeridexAda.Api.Contracts;
using VeridexAda.Api.Reporting;
using VeridexAda.Api.Scanning;
using VeridexAda.Api.Storage;

namespace VeridexAda.Tests.Reporting;

public class PdfReportGeneratorTests
{
    private readonly PdfReportGenerator _generator;

    public PdfReportGeneratorTests()
    {
        // For testing HTML layout generation, AccessibilityScanner instance can be null or dummy since BuildReportHtml is synchronous
        _generator = new PdfReportGenerator(new AccessibilityScanner(), NullLogger<PdfReportGenerator>.Instance);
    }

    [Fact]
    public void BuildReportHtml_WithMultiPageScan_ShouldContainExecutiveSummaryAndPageTable()
    {
        // Arrange
        var scan = new ScanEntity
        {
            Id = "scan-test-12345",
            Url = "https://veridexsolutions.ai",
            MaxPages = 3,
            Status = "completed",
            CreatedAt = DateTime.UtcNow,
            CompletedAt = DateTime.UtcNow,
            Result = new ScanResult
            {
                Score = 88,
                ScoringVersion = "1.0",
                ViolationCount = 2,
                PassCount = 25,
                IncompleteCount = 1,
                ScanDurationSeconds = 3.5,
                Metadata = new PageMetadata
                {
                    Title = "VeriDex Solutions Home",
                    Url = "https://veridexsolutions.ai",
                    ScannedAt = DateTime.UtcNow
                },
                ScannedPages = new List<PageScanSummary>
                {
                    new()
                    {
                        Url = "https://veridexsolutions.ai",
                        Title = "Home Page",
                        Score = 92,
                        ViolationCount = 1,
                        PassCount = 15,
                        ScanDurationSeconds = 1.8
                    },
                    new()
                    {
                        Url = "https://veridexsolutions.ai/about",
                        Title = "About Page",
                        Score = 84,
                        ViolationCount = 1,
                        PassCount = 10,
                        ScanDurationSeconds = 1.7
                    }
                },
                Violations = new List<Violation>
                {
                    new()
                    {
                        Id = "color-contrast",
                        Impact = "serious",
                        Description = "Elements must have sufficient color contrast",
                        Help = "Ensure contrast ratio meets minimum WCAG AA threshold",
                        HelpUrl = "https://dequeuniversity.com/rules/axe/4.4/color-contrast",
                        Tags = new List<string> { "cat.color", "wcag2aa", "wcag143" },
                        Nodes = new List<ViolationNode>
                        {
                            new()
                            {
                                Target = "[/about] button.cta-btn",
                                Html = "<button class=\"cta-btn\">Get Started</button>",
                                FailureSummary = "Element has insufficient color contrast ratio of 2.9 (expected 4.5)"
                            }
                        }
                    }
                },
                Passes = new List<Pass>
                {
                    new()
                    {
                        Id = "document-title",
                        Description = "Document must have a non-empty title",
                        Help = "Document has a title element",
                        NodeCount = 2
                    }
                },
                Incomplete = new List<Incomplete>()
            }
        };

        // Act
        var html = _generator.BuildReportHtml(scan);

        // Assert
        html.Should().NotBeNullOrWhiteSpace();
        html.Should().Contain("VERI");
        html.Should().Contain("DEX");
        html.Should().Contain("https://veridexsolutions.ai");
        html.Should().Contain("scan-test-12345");
        html.Should().Contain("88"); // Aggregate score
        html.Should().Contain("Crawled Pages Breakdown");
        html.Should().Contain("About Page");
        html.Should().Contain("color-contrast");
        html.Should().Contain("[/about] button.cta-btn");
        html.Should().Contain("wcag2aa");
    }
}
