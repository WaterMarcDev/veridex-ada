using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using VeridexAda.Api.Contracts;
using VeridexAda.Api.Controllers;
using VeridexAda.Api.Reporting;
using VeridexAda.Api.Scanning;
using VeridexAda.Api.Services;
using VeridexAda.Api.Storage;

namespace VeridexAda.Tests.Controllers;

public class CsvReportTests
{
    private class InMemoryScanRepository : IScanRepository
    {
        private readonly Dictionary<string, ScanEntity> _store = new();

        public Task<ScanEntity> CreateAsync(ScanEntity scan)
        {
            _store[scan.Id] = scan;
            return Task.FromResult(scan);
        }

        public Task<ScanEntity?> GetByIdAsync(string id)
        {
            _store.TryGetValue(id, out var scan);
            return Task.FromResult(scan);
        }

        public Task<List<ScanEntity>> GetAllAsync(int limit = 100)
        {
            return Task.FromResult(_store.Values.Take(limit).ToList());
        }

        public Task<List<ScanEntity>> GetByUserAsync(string userId, int limit = 100)
        {
            return Task.FromResult(_store.Values.Where(s => s.UserId == userId).Take(limit).ToList());
        }

        public Task UpdateAsync(ScanEntity scan)
        {
            _store[scan.Id] = scan;
            return Task.CompletedTask;
        }

        public Task DeleteAsync(string id)
        {
            _store.Remove(id);
            return Task.CompletedTask;
        }

        public Task DeleteAllAsync()
        {
            _store.Clear();
            return Task.CompletedTask;
        }

        public Task DeleteAllByUserAsync(string userId)
        {
            foreach (var k in _store.Where(kv => kv.Value.UserId == userId).Select(kv => kv.Key).ToList())
            {
                _store.Remove(k);
            }
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task GetScanCsvReport_ReturnsValidCsvFileWithViolations()
    {
        // Arrange
        var repo = new InMemoryScanRepository();
        var scanner = new AccessibilityScanner();
        var scanService = new ScanService(repo, scanner, NullLogger<ScanService>.Instance);
        var pdfGen = new PdfReportGenerator(scanner, NullLogger<PdfReportGenerator>.Instance);
        var controller = new ScansController(scanService, pdfGen, NullLogger<ScansController>.Instance);

        var scan = new ScanEntity
        {
            Id = "test-scan-001",
            Url = "https://example.com",
            Status = "completed",
            Standard = "wcag21aa",
            CreatedAt = DateTime.UtcNow,
            CompletedAt = DateTime.UtcNow,
            Result = new ScanResult
            {
                Score = 85,
                ScoringVersion = "1.0.0",
                Standard = "wcag21aa",
                ViolationCount = 1,
                PassCount = 10,
                IncompleteCount = 0,
                ScanDurationSeconds = 1.2,
                Metadata = new PageMetadata
                {
                    Title = "Example Domain",
                    Url = "https://example.com",
                    ScannedAt = DateTime.UtcNow
                },
                Violations = new List<Violation>
                {
                    new()
                    {
                        Id = "color-contrast",
                        Impact = "serious",
                        Description = "Elements must have sufficient color contrast",
                        Help = "Ensure contrast ratio meets threshold",
                        HelpUrl = "https://dequeuniversity.com/rules/axe/4.10/color-contrast",
                        Tags = new List<string> { "cat.color", "wcag2aa", "wcag143" },
                        Nodes = new List<ViolationNode>
                        {
                            new()
                            {
                                Html = "<button class=\"btn\">Click</button>",
                                Target = "button.btn",
                                FailureSummary = "Fix element contrast ratio from 2.1:1 to 4.5:1"
                            }
                        }
                    }
                },
                Passes = new List<Pass>(),
                Incomplete = new List<Incomplete>()
            }
        };

        await repo.CreateAsync(scan);

        // Act
        var result = await controller.GetScanCsvReport(scan.Id);

        // Assert
        result.Should().BeOfType<FileContentResult>();
        var fileResult = (FileContentResult)result;
        fileResult.ContentType.Should().StartWith("text/csv");
        fileResult.FileDownloadName.Should().Contain("veridex-ada-report-example-com");

        var csvText = System.Text.Encoding.UTF8.GetString(fileResult.FileContents);
        csvText.Should().Contain("Violation ID,Impact,Standard Tags,Description,Help,Help URL,Page Target,Failure Summary");
        csvText.Should().Contain("color-contrast");
        csvText.Should().Contain("serious");
        csvText.Should().Contain("button.btn");
    }
}
