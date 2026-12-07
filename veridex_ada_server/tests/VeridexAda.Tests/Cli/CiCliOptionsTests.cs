using FluentAssertions;
using VeridexAda.Cli;

namespace VeridexAda.Tests.Cli;

public class CiCliOptionsTests
{
    [Fact]
    public void Parse_ShouldReadCliFlagsAndFallbackToGitHubEnv()
    {
        var env = new Dictionary<string, string?>
        {
            ["INPUT_VERIDEX_API_URL"] = "https://wmttest.co.in",
            ["INPUT_VERIDEX_API_KEY"] = "vk_ci_testtoken",
            ["GITHUB_REPOSITORY"] = "WaterMarc-Tech/demo-site",
            ["GITHUB_HEAD_REF"] = "feat/header",
            ["VERIDEX_PR_NUMBER"] = "17",
            ["GITHUB_SHA"] = "deadbeef"
        };

        var opts = CiCliOptions.Parse(
            new[] { "--url", "http://localhost:3000", "--standard", "wcag22aa", "--max-pages", "8", "--min-score", "90", "--max-critical", "0" },
            key => env.GetValueOrDefault(key));

        opts.Url.Should().Be("http://localhost:3000");
        opts.Standard.Should().Be("wcag22aa");
        opts.MaxPages.Should().Be(8);
        opts.MinScore.Should().Be(90);
        opts.MaxCritical.Should().Be(0);
        opts.ApiUrl.Should().Be("https://wmttest.co.in");
        opts.Repository.Should().Be("WaterMarc-Tech/demo-site");
        opts.Branch.Should().Be("feat/header");
        opts.PrNumber.Should().Be(17);
        opts.ResolveEffectiveMode().Should().Be("local"); // localhost automatically selects local mode
    }

    [Fact]
    public void ResolveEffectiveMode_WithPublicUrlAndApiCredentials_ShouldSelectRemote()
    {
        var opts = new CiCliOptions
        {
            Url = "https://staging.example.com",
            Mode = "auto",
            ApiUrl = "https://wmttest.co.in",
            ApiKey = "vk_ci_abc"
        };

        opts.ResolveEffectiveMode().Should().Be("remote");
    }
}
