using FluentAssertions;
using MongoDB.Bson;
using MongoDB.Bson.Serialization;
using VeridexAda.Api.Configuration;
using VeridexAda.Api.Contracts;
using VeridexAda.Api.Storage;

namespace VeridexAda.Tests.Storage;

public class MongoScanRepositoryTests
{
    static MongoScanRepositoryTests()
    {
        // Trigger static constructor of MongoScanRepository to register BSON conventions & class maps
        _ = new MongoScanRepository("mongodb://localhost:27017", "veridex_test", "scans");
    }

    [Fact]
    public void ScanEntity_WithFullNestedResult_ShouldRoundTripThroughBsonSerialization()
    {
        // Arrange
        var entity = new ScanEntity
        {
            Id = "scan-bson-test-001",
            Url = "https://example.com",
            Status = "completed",
            MaxPages = 5,
            Standard = "wcag21aa",
            CreatedAt = new DateTime(2026, 12, 3, 10, 0, 0, DateTimeKind.Utc),
            CompletedAt = new DateTime(2026, 12, 3, 10, 0, 12, DateTimeKind.Utc),
            Result = new ScanResult
            {
                Score = 92,
                ScoringVersion = "1.0.0",
                Standard = "wcag21aa",
                ViolationCount = 1,
                PassCount = 14,
                IncompleteCount = 1,
                ScanDurationSeconds = 3.4,
                Metadata = new PageMetadata
                {
                    Title = "Example Site",
                    Url = "https://example.com",
                    ScannedAt = new DateTime(2026, 12, 3, 10, 0, 10, DateTimeKind.Utc)
                },
                Violations = new List<Violation>
                {
                    new()
                    {
                        Id = "color-contrast",
                        Impact = "serious",
                        Description = "Elements must have sufficient color contrast",
                        Help = "Ensure contrast ratio meets WCAG AA threshold",
                        HelpUrl = "https://dequeuniversity.com/rules/axe/4.10/color-contrast",
                        Tags = new List<string> { "wcag2aa", "wcag143" },
                        Nodes = new List<ViolationNode>
                        {
                            new()
                            {
                                Html = "<p class=\"muted\">Text</p>",
                                Target = "p.muted",
                                FailureSummary = "Fix contrast ratio"
                            }
                        }
                    }
                },
                Passes = new List<Pass>
                {
                    new()
                    {
                        Id = "document-title",
                        Description = "Documents must have <title> element",
                        Help = "Documents must have <title> element",
                        NodeCount = 1
                    }
                },
                Incomplete = new List<Incomplete>
                {
                    new()
                    {
                        Id = "color-contrast-enhanced",
                        Impact = "minor",
                        Description = "Enhanced contrast check",
                        Help = "Verify AAA contrast",
                        NodeCount = 2
                    }
                },
                ScannedPages = new List<PageScanSummary>
                {
                    new()
                    {
                        Url = "https://example.com/",
                        Title = "Home",
                        Score = 92,
                        ViolationCount = 1,
                        PassCount = 14,
                        ScanDurationSeconds = 1.8
                    }
                }
            }
        };

        // Act
        var bsonDoc = entity.ToBsonDocument();
        var roundTripped = BsonSerializer.Deserialize<ScanEntity>(bsonDoc);

        // Assert
        bsonDoc["_id"].AsString.Should().Be("scan-bson-test-001");
        roundTripped.Should().NotBeNull();
        roundTripped.Id.Should().Be(entity.Id);
        roundTripped.Url.Should().Be(entity.Url);
        roundTripped.Status.Should().Be("completed");
        roundTripped.MaxPages.Should().Be(5);
        roundTripped.Standard.Should().Be("wcag21aa");
        roundTripped.Result.Should().NotBeNull();
        roundTripped.Result!.Score.Should().Be(92);
        roundTripped.Result.Violations.Should().HaveCount(1);
        roundTripped.Result.Violations[0].Nodes.Should().HaveCount(1);
        roundTripped.Result.Passes.Should().HaveCount(1);
        roundTripped.Result.Incomplete.Should().HaveCount(1);
        roundTripped.Result.ScannedPages.Should().HaveCount(1);
    }

    [Fact]
    public void VeridexConfiguration_DefaultMongoSettings_ShouldHaveExpectedDefaults()
    {
        var config = new VeridexConfiguration();

        config.MongoDb.Should().NotBeNull();
        config.MongoDb.DatabaseName.Should().Be("ada_tool_veridex");
        config.MongoDb.CollectionName.Should().Be("scans");
    }
}
