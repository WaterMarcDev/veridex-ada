using FluentAssertions;
using VeridexAda.Api.Contracts;
using VeridexAda.Api.Security;
using VeridexAda.Api.Services;

namespace VeridexAda.Tests.Security;

public class AuthWallHelperTests
{
    [Theory]
    [InlineData("https://example.com/login", true)]
    [InlineData("https://example.com/signin?next=/dashboard", true)]
    [InlineData("https://example.com/auth/sso", true)]
    [InlineData("https://example.com/dashboard", false)]
    [InlineData("https://example.com/pricing", false)]
    public void IsLikelyAuthUrl_ShouldIdentifyCommonAuthRoutes(string url, bool expected)
    {
        AuthWallHelper.IsLikelyAuthUrl(new Uri(url)).Should().Be(expected);
    }

    [Theory]
    [InlineData(401, true)]
    [InlineData(403, true)]
    [InlineData(200, false)]
    [InlineData(404, false)]
    [InlineData(500, false)]
    public void IsHttpBlockedStatus_ShouldMatchUnauthorizedAndForbidden(int statusCode, bool expected)
    {
        AuthWallHelper.IsHttpBlockedStatus(statusCode).Should().Be(expected);
    }

    [Fact]
    public void NormalizeLandedKey_ShouldCollapseAuthRedirectsWhilePreservingPublicQueries()
    {
        var loginA = new Uri("https://app.example.com/login?redirect=%2Forders");
        var loginB = new Uri("https://app.example.com/login/?redirect=%2Fsettings");
        AuthWallHelper.NormalizeLandedKey(loginA, isAuthPage: true)
            .Should()
            .Be(AuthWallHelper.NormalizeLandedKey(loginB, isAuthPage: true));

        var catalogPage1 = new Uri("https://app.example.com/products?page=1");
        var catalogPage2 = new Uri("https://app.example.com/products?page=2");
        AuthWallHelper.NormalizeLandedKey(catalogPage1, isAuthPage: false)
            .Should()
            .NotBe(AuthWallHelper.NormalizeLandedKey(catalogPage2, isAuthPage: false));
    }

    [Fact]
    public void PathsDifferIgnoringTrailingSlash_ShouldIgnoreTrailingSlashOnly()
    {
        AuthWallHelper.PathsDifferIgnoringTrailingSlash(
            new Uri("https://example.com/login"),
            new Uri("https://example.com/login/"))
            .Should().BeFalse();

        AuthWallHelper.PathsDifferIgnoringTrailingSlash(
            new Uri("https://example.com/orders"),
            new Uri("https://example.com/login"))
            .Should().BeTrue();
    }

    [Fact]
    public void ParseCookieHeader_ShouldScopeCookiesToTargetHost()
    {
        var cookies = AuthWallHelper.ParseCookieHeader(
            "session=abc=123; theme=dark; invalidpair",
            new Uri("https://portal.example.com/dashboard"));

        cookies.Should().HaveCount(2);
        cookies[0].Name.Should().Be("session");
        cookies[0].Value.Should().Be("abc=123");
        cookies[0].Domain.Should().Be("portal.example.com");
        cookies[0].Secure.Should().BeTrue();
        cookies[1].Name.Should().Be("theme");
        cookies[1].Value.Should().Be("dark");
    }

    [Fact]
    public void ValidateAuthConfig_ShouldRejectInvalidModesAndMissingCredentials()
    {
        Action validNone = () => ScanService.ValidateAuthConfig(new ScanAuthConfig { Type = "none" });
        validNone.Should().NotThrow();

        Action missingFormCreds = () => ScanService.ValidateAuthConfig(new ScanAuthConfig
        {
            Type = "form",
            Username = "qa@example.com"
        });
        missingFormCreds.Should().Throw<ArgumentException>()
            .WithMessage("*username*password*");

        Action invalidLoginUrl = () => ScanService.ValidateAuthConfig(new ScanAuthConfig
        {
            Type = "form",
            LoginUrl = "http://localhost:3000/login",
            Username = "qa@example.com",
            Password = "secret"
        });
        invalidLoginUrl.Should().Throw<ArgumentException>();

        Action invalidJson = () => ScanService.ValidateAuthConfig(new ScanAuthConfig
        {
            Type = "storageState",
            StorageStateJson = "{not-json"
        });
        invalidJson.Should().Throw<ArgumentException>()
            .WithMessage("*storageState*");

        Action validStorage = () => ScanService.ValidateAuthConfig(new ScanAuthConfig
        {
            Type = "storageState",
            StorageStateJson = """{"cookies":[],"origins":[]}"""
        });
        validStorage.Should().NotThrow();
    }
}
