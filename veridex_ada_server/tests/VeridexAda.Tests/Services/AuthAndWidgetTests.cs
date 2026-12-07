using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using VeridexAda.Api.Configuration;
using VeridexAda.Api.Contracts;
using VeridexAda.Api.Controllers;
using VeridexAda.Api.Scanning;
using VeridexAda.Api.Services;
using VeridexAda.Api.Storage;

namespace VeridexAda.Tests.Services;

public class AuthAndWidgetTests
{
    private static (AuthService Auth, InMemoryUserRepository Users) CreateAuth()
    {
        var users = new InMemoryUserRepository();
        var config = new VeridexConfiguration
        {
            Jwt = new JwtConfiguration { Secret = "UnitTest_Jwt_Secret_Key_More_Than_32_Bytes_1234" }
        };
        var auth = new AuthService(users, config, NullLogger<AuthService>.Instance);
        return (auth, users);
    }

    [Fact]
    public async Task RegisterLoginRefreshAndSuspend_ShouldEnforceAuthLifecycle()
    {
        var (auth, users) = CreateAuth();

        var (reg, regErr) = await auth.RegisterAsync(new RegisterRequest("Alice Sterling", "alice@veridex.ai", "Password123!"));
        regErr.Should().BeNull();
        reg.Should().NotBeNull();
        reg!.User.Role.Should().Be("user");
        reg.User.WidgetKey.Should().StartWith("vk_live_");
        reg.AccessToken.Should().NotBeNullOrWhiteSpace();
        reg.RefreshToken.Should().NotBeNullOrWhiteSpace();

        var (login, loginErr) = await auth.LoginAsync(new LoginRequest("alice@veridex.ai", "Password123!"));
        loginErr.Should().BeNull();
        login.Should().NotBeNull();

        // Refresh rotates token
        var (refreshed, refreshErr) = await auth.RefreshAsync(login!.RefreshToken);
        refreshErr.Should().BeNull();
        refreshed.Should().NotBeNull();
        refreshed!.RefreshToken.Should().NotBe(login.RefreshToken);

        // Old refresh token rejected
        var (reused, _) = await auth.RefreshAsync(login.RefreshToken);
        reused.Should().BeNull();

        // Suspending user prevents login
        var entity = await users.GetByIdAsync(reg.User.Id);
        entity!.IsActive = false;
        await users.UpdateAsync(entity);

        var (suspendedLogin, suspendedErr) = await auth.LoginAsync(new LoginRequest("alice@veridex.ai", "Password123!"));
        suspendedLogin.Should().BeNull();
        suspendedErr.Should().Contain("suspended");
    }

    [Fact]
    public async Task WidgetTelemetryAndAdminBlocking_ShouldTrackAndEnforceBlocks()
    {
        var (auth, users) = CreateAuth();
        var widgets = new InMemoryWidgetRepository();
        var cache = new WidgetAccessCache(new MemoryCache(new MemoryCacheOptions()));
        var widgetCtrl = new WidgetController(widgets, users, cache);

        var (reg, _) = await auth.RegisterAsync(new RegisterRequest("Bob", "bob@client.com", "Password123!"));
        var siteKey = reg!.User.WidgetKey;

        // Telemetry accepted & aggregated
        var loadRes = await widgetCtrl.RecordTelemetry(new WidgetTelemetryRequest
        {
            SiteKey = siteKey,
            Host = "https://client-portal.com/home",
            Event = "load",
            PagePath = "/home",
            Position = "bottom-right"
        });
        loadRes.Should().BeOfType<OkObjectResult>();

        var featRes = await widgetCtrl.RecordTelemetry(new WidgetTelemetryRequest
        {
            SiteKey = siteKey,
            Host = "client-portal.com",
            Event = "feature_toggle",
            Feature = "profile_vision"
        });
        featRes.Should().BeOfType<OkObjectResult>();

        var site = await widgets.GetSiteAsync(siteKey, "client-portal.com");
        site.Should().NotBeNull();
        site!.TotalLoads.Should().Be(1);
        site.IsBlocked.Should().BeFalse();

        // Admin blocks the domain
        var scanRepo = new FileScanRepository(Path.Combine(Path.GetTempPath(), $"veridex_admin_test_{Guid.NewGuid()}"));
        var scanService = new ScanService(scanRepo, new AccessibilityScanner(), NullLogger<ScanService>.Instance);
        var adminCtrl = new AdminController(users, widgets, scanService, cache);

        await adminCtrl.BlockWidgetSite(new AdminBlockWidgetRequest
        {
            Hostname = "client-portal.com",
            GlobalBlock = true,
            Reason = "Policy violation"
        });

        var cfgResult = await widgetCtrl.GetConfig(siteKey, "client-portal.com") as OkObjectResult;
        var cfg = cfgResult!.Value as WidgetConfigResponse;
        cfg!.Allowed.Should().BeFalse();
        cfg.Reason.Should().Be("Policy violation");

        // Unblock restores access
        await adminCtrl.UnblockWidgetSite(new AdminUnblockWidgetRequest
        {
            Hostname = "client-portal.com",
            GlobalUnblock = true
        });

        var cfgRestored = (await widgetCtrl.GetConfig(siteKey, "client-portal.com") as OkObjectResult)!.Value as WidgetConfigResponse;
        cfgRestored!.Allowed.Should().BeTrue();
    }

    [Fact]
    public void ScanProgressTracker_ClampsPercentMonotonically_AndRemovesOnComplete()
    {
        var tracker = new ScanProgressTracker();
        tracker.Set("scan-1", new ScanProgress
        {
            Stage = "auditing",
            Message = "Page 2 of 5",
            Percent = 48,
            PagesCompleted = 2,
            PagesDiscovered = 5,
            MaxPages = 50
        });

        // Lower incoming percent (when more pages are discovered) stays clamped monotonically
        tracker.Set("scan-1", new ScanProgress
        {
            Stage = "auditing",
            Message = "Page 2 of 20",
            Percent = 27,
            PagesCompleted = 2,
            PagesDiscovered = 20,
            MaxPages = 50
        });

        var snap = tracker.Get("scan-1");
        snap.Should().NotBeNull();
        snap!.Percent.Should().Be(48);
        snap.PagesDiscovered.Should().Be(20);

        tracker.Remove("scan-1");
        tracker.Get("scan-1").Should().BeNull();
    }
}
