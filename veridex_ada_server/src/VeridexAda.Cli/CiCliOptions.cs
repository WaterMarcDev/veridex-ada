using VeridexAda.Api.Security;

namespace VeridexAda.Cli;

public record CiCliOptions
{
    public string Url { get; init; } = "";
    public string Mode { get; init; } = "auto"; // auto | local | remote
    public string Standard { get; init; } = "wcag21aa";
    public int MaxPages { get; init; } = 5;
    public int? MinScore { get; init; }
    public int? MaxCritical { get; init; }
    public int? MaxSerious { get; init; }
    public string? ApiUrl { get; init; }
    public string? ApiKey { get; init; }
    public string? Source { get; init; } = "github-actions";
    public string? Repository { get; init; }
    public string? Branch { get; init; }
    public int? PrNumber { get; init; }
    public string? CommitSha { get; init; }
    public string OutputPath { get; init; } = "veridex-scan-result.json";
    public int TimeoutSeconds { get; init; } = 300;
    public string? AuthType { get; init; }
    public string? LoginUrl { get; init; }
    public string? LoginUser { get; init; }
    public string? LoginPassword { get; init; }
    public string? UsernameSelector { get; init; }
    public string? PasswordSelector { get; init; }
    public string? SubmitSelector { get; init; }
    public string? BearerToken { get; init; }
    public string? CookieHeader { get; init; }
    public string? StorageStatePath { get; init; }

    public string ResolveEffectiveMode()
    {
        var normalized = Mode.Trim().ToLowerInvariant();
        if (normalized is "local" or "remote")
        {
            return normalized;
        }

        var hasRemoteApi = !string.IsNullOrWhiteSpace(ApiUrl) && !string.IsNullOrWhiteSpace(ApiKey);
        if (!hasRemoteApi)
        {
            return "local";
        }

        // If target URL is explicitly localhost / private IP, run locally inside the runner.
        return IsExplicitLocalOrPrivateHost(Url) ? "local" : "remote";
    }

    private static bool IsExplicitLocalOrPrivateHost(string rawUrl)
    {
        var normalized = UrlValidator.NormalizeUrl(rawUrl);
        if (!Uri.TryCreate(normalized, UriKind.Absolute, out var uri))
        {
            return false;
        }

        var host = uri.Host.ToLowerInvariant();
        if (host is "localhost" or "localhost.localdomain" ||
            host.EndsWith(".local", StringComparison.Ordinal) ||
            host.EndsWith(".localhost", StringComparison.Ordinal))
        {
            return true;
        }

        if (System.Net.IPAddress.TryParse(host, out var ip))
        {
            if (System.Net.IPAddress.IsLoopback(ip))
            {
                return true;
            }

            var bytes = ip.GetAddressBytes();
            if (ip.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork)
            {
                return bytes[0] == 10 || bytes[0] == 127 || bytes[0] == 0 ||
                       (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31) ||
                       (bytes[0] == 192 && bytes[1] == 168) ||
                       (bytes[0] == 169 && bytes[1] == 254);
            }
        }

        return false;
    }

    public static CiCliOptions Parse(string[] args, Func<string, string?>? getEnv = null)
    {
        getEnv ??= Environment.GetEnvironmentVariable;
        var map = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

        for (var i = 0; i < args.Length; i++)
        {
            var token = args[i];
            if (!token.StartsWith("--", StringComparison.Ordinal))
            {
                continue;
            }

            var key = token[2..];
            var eqIdx = key.IndexOf('=');
            if (eqIdx >= 0)
            {
                map[key[..eqIdx]] = key[(eqIdx + 1)..];
            }
            else if (i + 1 < args.Length && !args[i + 1].StartsWith("--", StringComparison.Ordinal))
            {
                map[key] = args[++i];
            }
            else
            {
                map[key] = "true";
            }
        }

        string? Pick(string flag, params string[] envNames)
        {
            if (map.TryGetValue(flag, out var flagVal) && !string.IsNullOrWhiteSpace(flagVal))
            {
                return flagVal.Trim();
            }

            foreach (var envName in envNames)
            {
                var envVal = getEnv(envName);
                if (!string.IsNullOrWhiteSpace(envVal))
                {
                    return envVal.Trim();
                }
            }

            return null;
        }

        int? PickInt(string flag, params string[] envNames)
        {
            var raw = Pick(flag, envNames);
            return int.TryParse(raw, out var parsed) ? parsed : null;
        }

        return new CiCliOptions
        {
            Url = Pick("url", "VERIDEX_URL", "INPUT_URL") ?? "",
            Mode = Pick("mode", "VERIDEX_MODE", "INPUT_MODE") ?? "auto",
            Standard = Pick("standard", "VERIDEX_STANDARD", "INPUT_STANDARD") ?? "wcag21aa",
            MaxPages = Math.Clamp(PickInt("max-pages", "VERIDEX_MAX_PAGES", "INPUT_MAX_PAGES") ?? 5, 1, 50),
            MinScore = PickInt("min-score", "VERIDEX_MIN_SCORE", "INPUT_MIN_SCORE"),
            MaxCritical = PickInt("max-critical", "VERIDEX_MAX_CRITICAL", "INPUT_MAX_CRITICAL"),
            MaxSerious = PickInt("max-serious", "VERIDEX_MAX_SERIOUS", "INPUT_MAX_SERIOUS"),
            ApiUrl = Pick("api-url", "VERIDEX_API_URL", "INPUT_VERIDEX_API_URL"),
            ApiKey = Pick("api-key", "VERIDEX_API_KEY", "INPUT_VERIDEX_API_KEY"),
            Source = Pick("source", "VERIDEX_SOURCE") ?? "github-actions",
            Repository = Pick("repo", "GITHUB_REPOSITORY"),
            Branch = Pick("branch", "GITHUB_HEAD_REF", "GITHUB_REF_NAME"),
            PrNumber = PickInt("pr", "VERIDEX_PR_NUMBER"),
            CommitSha = Pick("sha", "GITHUB_SHA"),
            OutputPath = Pick("output", "VERIDEX_OUTPUT", "INPUT_RESULT_FILE") ?? "veridex-scan-result.json",
            TimeoutSeconds = Math.Clamp(PickInt("timeout-seconds", "VERIDEX_TIMEOUT_SECONDS") ?? 300, 15, 1800),
            AuthType = Pick("auth-type", "VERIDEX_AUTH_TYPE", "INPUT_AUTH_TYPE"),
            LoginUrl = Pick("login-url", "VERIDEX_LOGIN_URL", "INPUT_LOGIN_URL"),
            LoginUser = Pick("login-user", "VERIDEX_LOGIN_USER", "INPUT_LOGIN_USER"),
            LoginPassword = Pick("login-password", "VERIDEX_LOGIN_PASSWORD", "INPUT_LOGIN_PASSWORD"),
            UsernameSelector = Pick("username-selector", "VERIDEX_USERNAME_SELECTOR", "INPUT_USERNAME_SELECTOR"),
            PasswordSelector = Pick("password-selector", "VERIDEX_PASSWORD_SELECTOR", "INPUT_PASSWORD_SELECTOR"),
            SubmitSelector = Pick("submit-selector", "VERIDEX_SUBMIT_SELECTOR", "INPUT_SUBMIT_SELECTOR"),
            BearerToken = Pick("bearer-token", "VERIDEX_BEARER_TOKEN", "INPUT_BEARER_TOKEN"),
            CookieHeader = Pick("cookie", "VERIDEX_COOKIE", "INPUT_COOKIE"),
            StorageStatePath = Pick("storage-state", "VERIDEX_STORAGE_STATE", "INPUT_STORAGE_STATE")
        };
    }

    public VeridexAda.Api.Contracts.ScanAuthConfig? BuildAuthConfig()
    {
        var inferredType = AuthType;
        if (string.IsNullOrWhiteSpace(inferredType))
        {
            if (!string.IsNullOrWhiteSpace(StorageStatePath)) inferredType = "storageState";
            else if (!string.IsNullOrWhiteSpace(BearerToken)) inferredType = "bearer";
            else if (!string.IsNullOrWhiteSpace(CookieHeader)) inferredType = "cookie";
            else if (!string.IsNullOrWhiteSpace(LoginUser) || !string.IsNullOrWhiteSpace(LoginPassword)) inferredType = "form";
        }

        var normalizedMode = AuthWallHelper.NormalizeAuthMode(inferredType);
        if (normalizedMode == null)
        {
            return null;
        }

        string? storageStateJson = null;
        if (normalizedMode == "storageState")
        {
            if (string.IsNullOrWhiteSpace(StorageStatePath) || !File.Exists(StorageStatePath))
            {
                throw new FileNotFoundException($"Playwright storageState file not found: {StorageStatePath}");
            }
            storageStateJson = File.ReadAllText(StorageStatePath);
        }

        return new VeridexAda.Api.Contracts.ScanAuthConfig
        {
            Type = normalizedMode,
            LoginUrl = LoginUrl,
            Username = LoginUser,
            Password = LoginPassword,
            UsernameSelector = UsernameSelector,
            PasswordSelector = PasswordSelector,
            SubmitSelector = SubmitSelector,
            BearerToken = BearerToken,
            CookieHeader = CookieHeader,
            StorageStateJson = storageStateJson
        };
    }
}
