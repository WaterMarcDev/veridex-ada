using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using VeridexAda.Api.Services;

namespace VeridexAda.Api.Security;

public static class CiApiKeyAuthenticationDefaults
{
    public const string AuthenticationScheme = "CiApiKey";
    public const string HeaderName = "X-Api-Key";
    public const string CiKeyIdClaim = "ci_key_id";
    public const string CiKeyNameClaim = "ci_key_name";
}

/// <summary>
/// Authenticates requests carrying an X-Api-Key (vk_ci_...) header against persisted CI API keys.
/// </summary>
public class CiApiKeyAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    private readonly CiKeyService _ciKeyService;

    public CiApiKeyAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        CiKeyService ciKeyService)
        : base(options, logger, encoder)
    {
        _ciKeyService = ciKeyService;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(CiApiKeyAuthenticationDefaults.HeaderName, out var values))
        {
            return AuthenticateResult.NoResult();
        }

        var rawKey = values.ToString();
        if (string.IsNullOrWhiteSpace(rawKey))
        {
            return AuthenticateResult.Fail("Empty X-Api-Key header.");
        }

        var keyEntity = await _ciKeyService.ValidateKeyAsync(rawKey);
        if (keyEntity == null)
        {
            return AuthenticateResult.Fail("Invalid or revoked CI API key.");
        }

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, $"ci_key:{keyEntity.Id}"),
            new Claim(ClaimTypes.Name, keyEntity.Name),
            new Claim(ClaimTypes.Role, "ci"),
            new Claim(CiApiKeyAuthenticationDefaults.CiKeyIdClaim, keyEntity.Id),
            new Claim(CiApiKeyAuthenticationDefaults.CiKeyNameClaim, keyEntity.Name)
        };

        var identity = new ClaimsIdentity(claims, Scheme.Name);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, Scheme.Name);
        return AuthenticateResult.Success(ticket);
    }
}
