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

    [Fact]
    public void ParseAndBuildAuthConfig_ShouldReadFormAndStorageStateOptions()
    {
        var opts = CiCliOptions.Parse(new[]
        {
            "--url", "https://app.example.com",
            "--login-url", "https://app.example.com/login",
            "--login-user", "qa@example.com",
            "--login-password", "s3cr3t"
        });

        var auth = opts.BuildAuthConfig();
        auth.Should().NotBeNull();
        auth!.Type.Should().Be("form");
        auth.LoginUrl.Should().Be("https://app.example.com/login");
        auth.Username.Should().Be("qa@example.com");
        auth.Password.Should().Be("s3cr3t");

        var tempState = Path.Combine(Path.GetTempPath(), $"veridex_state_{Guid.NewGuid():N}.json");
        try
        {
            File.WriteAllText(tempState, """{"cookies":[],"origins":[]}""");
            var storageOpts = CiCliOptions.Parse(new[]
            {
                "--url", "https://app.example.com",
                "--storage-state", tempState
            });

            var storageAuth = storageOpts.BuildAuthConfig();
            storageAuth.Should().NotBeNull();
            storageAuth!.Type.Should().Be("storageState");
            storageAuth.StorageStateJson.Should().Contain("cookies");
        }
        finally
        {
            if (File.Exists(tempState))
            {
                File.Delete(tempState);
            }
        }
    }
}
