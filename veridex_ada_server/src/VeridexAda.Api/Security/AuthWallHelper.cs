using System.Net;
using Microsoft.Playwright;

namespace VeridexAda.Api.Security;

/// <summary>
/// Helpers for detecting authentication walls, normalizing redirected login URLs,
/// and parsing cookie headers without leaking credentials across origins.
/// </summary>
public static class AuthWallHelper
{
    private static readonly HashSet<string> AuthPathSegments = new(StringComparer.OrdinalIgnoreCase)
    {
        "login", "signin", "sign-in", "log-in", "auth", "sso", "oauth", "oauth2", "saml", "authenticate"
    };

    public static bool IsLikelyAuthUrl(Uri uri)
    {
        var segments = uri.AbsolutePath
            .Split('/', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        return segments.Any(seg => AuthPathSegments.Contains(seg));
    }

    public static bool IsHttpBlockedStatus(int statusCode) =>
        statusCode is (int)HttpStatusCode.Unauthorized or (int)HttpStatusCode.Forbidden;

    /// <summary>
    /// Computes a canonical deduplication key for a landed URL.
    /// When landing on an auth/login page (often with ?redirect=... query strings),
    /// collapses onto scheme + authority + path so repeated redirects audit once.
    /// </summary>
    public static string NormalizeLandedKey(Uri landedUri, bool isAuthPage)
    {
        if (isAuthPage)
        {
            return landedUri.GetLeftPart(UriPartial.Path).TrimEnd('/').ToLowerInvariant();
        }

        return landedUri.GetLeftPart(UriPartial.Query).TrimEnd('/').ToLowerInvariant();
    }

    public static bool PathsDifferIgnoringTrailingSlash(Uri requestedUri, Uri landedUri)
    {
        var reqPath = requestedUri.AbsolutePath.TrimEnd('/');
        var landPath = landedUri.AbsolutePath.TrimEnd('/');
        return !string.Equals(reqPath, landPath, StringComparison.OrdinalIgnoreCase);
    }

    public static List<Microsoft.Playwright.Cookie> ParseCookieHeader(string cookieHeader, Uri targetUri)
    {
        var cookies = new List<Microsoft.Playwright.Cookie>();
        var isSecure = string.Equals(targetUri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase);

        foreach (var rawPair in cookieHeader.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var eqIdx = rawPair.IndexOf('=');
            if (eqIdx <= 0)
            {
                continue;
            }

            var name = rawPair[..eqIdx].Trim();
            var value = rawPair[(eqIdx + 1)..].Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                continue;
            }

            cookies.Add(new Microsoft.Playwright.Cookie
            {
                Name = name,
                Value = value,
                Domain = targetUri.Host,
                Path = "/",
                Secure = isSecure
            });
        }

        return cookies;
    }

    public static string? NormalizeAuthMode(string? rawType)
    {
        if (string.IsNullOrWhiteSpace(rawType))
        {
            return null;
        }

        var normalized = rawType.Trim().ToLowerInvariant();
        return normalized switch
        {
            "none" => null,
            "form" => "form",
            "bearer" => "bearer",
            "cookie" => "cookie",
            "storagestate" => "storageState",
            _ => throw new ArgumentException($"Unsupported auth type '{rawType}'. Supported types: none, form, bearer, cookie, storageState.")
        };
    }
}
