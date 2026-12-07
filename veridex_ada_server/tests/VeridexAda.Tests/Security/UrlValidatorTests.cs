using FluentAssertions;
using VeridexAda.Api.Security;

namespace VeridexAda.Tests.Security;

public class UrlValidatorTests
{
    [Theory]
    [InlineData("https://example.com")]
    [InlineData("http://example.com")]
    [InlineData("https://www.example.com/path")]
    [InlineData("https://example.org")]
    [InlineData("example.com")]
    [InlineData("news.ycombinator.com")]
    [InlineData("w3.org")]
    [InlineData("example.com/path")]
    public void ValidateUrl_WithValidPublicUrl_ShouldSucceed(string url)
    {
        // Act
        var result = UrlValidator.ValidateUrl(url);

        // Assert
        result.IsValid.Should().BeTrue();
        result.ValidatedUri.Should().NotBeNull();
        result.ErrorMessage.Should().BeNull();
        result.ValidatedUri!.Scheme.Should().Match(s => s == "http" || s == "https");
    }

    [Theory]
    [InlineData("http://localhost")]
    [InlineData("http://localhost:8080")]
    [InlineData("http://127.0.0.1")]
    [InlineData("http://[::1]")]
    [InlineData("http://localhost.localdomain")]
    [InlineData("localhost")]
    [InlineData("127.0.0.1")]
    public void ValidateUrl_WithLocalhostUrl_ShouldFail(string url)
    {
        // Act
        var result = UrlValidator.ValidateUrl(url);

        // Assert
        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().NotBeNullOrEmpty();
    }

    [Theory]
    [InlineData("http://localhost:3000")]
    [InlineData("http://127.0.0.1:4173")]
    public void ValidateUrl_WithAllowPrivateNetworksEnabled_ShouldPermitLocalRunnerUrls(string url)
    {
        var result = UrlValidator.ValidateUrl(url, allowPrivateNetworks: true);

        result.IsValid.Should().BeTrue();
        result.ValidatedUri.Should().NotBeNull();
    }

    [Theory]
    [InlineData("http://10.0.0.1")]
    [InlineData("http://172.16.0.1")]
    [InlineData("http://192.168.1.1")]
    [InlineData("http://169.254.169.254")] // Cloud metadata
    public void ValidateUrl_WithPrivateIpUrl_ShouldFail(string url)
    {
        // Act
        var result = UrlValidator.ValidateUrl(url);

        // Assert
        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Contain("Private or reserved");
    }

    [Theory]
    [InlineData("ftp://example.com")]
    [InlineData("file:///etc/passwd")]
    [InlineData("javascript:alert(1)")]
    public void ValidateUrl_WithNonHttpScheme_ShouldFail(string url)
    {
        // Act
        var result = UrlValidator.ValidateUrl(url);

        // Assert
        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Contain("not allowed");
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(null)]
    public void ValidateUrl_WithEmptyUrl_ShouldFail(string? url)
    {
        // Act
        var result = UrlValidator.ValidateUrl(url!);

        // Assert
        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Contain("empty");
    }

    [Fact]
    public void ValidateUrl_WithMalformedUrl_ShouldFail()
    {
        // Act
        var result = UrlValidator.ValidateUrl("not-a-url");

        // Assert
        result.IsValid.Should().BeFalse();
        result.ErrorMessage.Should().Contain("Invalid URL format");
    }
}
