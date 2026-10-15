using FluentAssertions;
using VeridexAda.Api.Contracts;
using VeridexAda.Api.Storage;

namespace VeridexAda.Tests.Storage;

public class FileScanRepositoryTests : IDisposable
{
    private readonly string _testDataDirectory;
    private readonly FileScanRepository _repository;

    public FileScanRepositoryTests()
    {
        _testDataDirectory = Path.Combine(Path.GetTempPath(), $"veridex_test_{Guid.NewGuid()}");
        _repository = new FileScanRepository(_testDataDirectory);
    }

    [Fact]
    public async Task CreateAsync_ShouldPersistScan()
    {
        // Arrange
        var scan = new ScanEntity
        {
            Id = Guid.NewGuid().ToString(),
            Url = "https://example.com",
            Status = "pending",
            CreatedAt = DateTime.UtcNow
        };

        // Act
        var result = await _repository.CreateAsync(scan);

        // Assert
        result.Should().BeEquivalentTo(scan);
        
        var retrieved = await _repository.GetByIdAsync(scan.Id);
        retrieved.Should().NotBeNull();
        retrieved!.Id.Should().Be(scan.Id);
    }

    [Fact]
    public async Task GetByIdAsync_WithNonExistentId_ShouldReturnNull()
    {
        // Act
        var result = await _repository.GetByIdAsync("non-existent-id");

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task UpdateAsync_ShouldModifyExistingScan()
    {
        // Arrange
        var scan = new ScanEntity
        {
            Id = Guid.NewGuid().ToString(),
            Url = "https://example.com",
            Status = "pending",
            CreatedAt = DateTime.UtcNow
        };
        await _repository.CreateAsync(scan);

        // Act
        scan.Status = "completed";
        scan.CompletedAt = DateTime.UtcNow;
        await _repository.UpdateAsync(scan);

        // Assert
        var retrieved = await _repository.GetByIdAsync(scan.Id);
        retrieved.Should().NotBeNull();
        retrieved!.Status.Should().Be("completed");
        retrieved.CompletedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task DeleteAsync_ShouldRemoveScan()
    {
        // Arrange
        var scan = new ScanEntity
        {
            Id = Guid.NewGuid().ToString(),
            Url = "https://example.com",
            Status = "pending",
            CreatedAt = DateTime.UtcNow
        };
        await _repository.CreateAsync(scan);

        // Act
        await _repository.DeleteAsync(scan.Id);

        // Assert
        var retrieved = await _repository.GetByIdAsync(scan.Id);
        retrieved.Should().BeNull();
    }

    [Fact]
    public async Task GetAllAsync_ShouldReturnAllScans()
    {
        // Arrange
        var scan1 = new ScanEntity
        {
            Id = Guid.NewGuid().ToString(),
            Url = "https://example.com",
            Status = "pending",
            CreatedAt = DateTime.UtcNow
        };
        var scan2 = new ScanEntity
        {
            Id = Guid.NewGuid().ToString(),
            Url = "https://example.org",
            Status = "completed",
            CreatedAt = DateTime.UtcNow
        };
        
        await _repository.CreateAsync(scan1);
        await _repository.CreateAsync(scan2);

        // Act
        var result = await _repository.GetAllAsync();

        // Assert
        result.Should().HaveCount(2);
        result.Should().Contain(s => s.Id == scan1.Id);
        result.Should().Contain(s => s.Id == scan2.Id);
    }

    [Fact]
    public async Task DeleteAllAsync_ShouldRemoveAllScans()
    {
        // Arrange
        var scan1 = new ScanEntity
        {
            Id = Guid.NewGuid().ToString(),
            Url = "https://example.com",
            Status = "pending",
            CreatedAt = DateTime.UtcNow
        };
        var scan2 = new ScanEntity
        {
            Id = Guid.NewGuid().ToString(),
            Url = "https://example.org",
            Status = "completed",
            CreatedAt = DateTime.UtcNow
        };
        
        await _repository.CreateAsync(scan1);
        await _repository.CreateAsync(scan2);

        // Act
        await _repository.DeleteAllAsync();

        // Assert
        var result = await _repository.GetAllAsync();
        result.Should().BeEmpty();
    }

    [Fact]
    public async Task CreateAsync_WithMultiPageScan_ShouldPersistMaxPagesAndScannedPages()
    {
        // Arrange
        var scan = new ScanEntity
        {
            Id = Guid.NewGuid().ToString(),
            Url = "https://veridexsolutions.ai",
            MaxPages = 5,
            Status = "completed",
            CreatedAt = DateTime.UtcNow,
            CompletedAt = DateTime.UtcNow,
            Result = new ScanResult
            {
                Score = 88,
                ScoringVersion = "1.0",
                ViolationCount = 4,
                PassCount = 32,
                IncompleteCount = 2,
                ScanDurationSeconds = 4.2,
                Violations = new List<Violation>(),
                Passes = new List<Pass>(),
                Incomplete = new List<Incomplete>(),
                Metadata = new PageMetadata { Title = "VeriDex Home", Url = "https://veridexsolutions.ai", ScannedAt = DateTime.UtcNow },
                ScannedPages = new List<PageScanSummary>
                {
                    new() { Url = "https://veridexsolutions.ai", Title = "VeriDex Home", Score = 90, ViolationCount = 2, PassCount = 18, ScanDurationSeconds = 2.1 },
                    new() { Url = "https://veridexsolutions.ai/about", Title = "About Us", Score = 86, ViolationCount = 2, PassCount = 14, ScanDurationSeconds = 2.1 }
                }
            }
        };

        // Act
        await _repository.CreateAsync(scan);
        var retrieved = await _repository.GetByIdAsync(scan.Id);

        // Assert
        retrieved.Should().NotBeNull();
        retrieved!.MaxPages.Should().Be(5);
        retrieved.Result.Should().NotBeNull();
        retrieved.Result!.ScannedPages.Should().HaveCount(2);
        retrieved.Result.ScannedPages![0].Url.Should().Be("https://veridexsolutions.ai");
        retrieved.Result.ScannedPages[1].Score.Should().Be(86);
    }

    public void Dispose()
    {
        if (Directory.Exists(_testDataDirectory))
        {
            Directory.Delete(_testDataDirectory, true);
        }
    }
}
