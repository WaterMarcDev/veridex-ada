using System.Net;
using System.Net.Sockets;

namespace VeridexAda.Api.Security;

public class UrlValidator
{
    private static readonly HashSet<string> AllowedSchemes = new() { "http", "https" };
    
    private static readonly HashSet<IPAddress> BlockedIpAddresses = new()
    {
        IPAddress.Loopback,
        IPAddress.IPv6Loopback,
        IPAddress.Any,
        IPAddress.IPv6Any,
    };

    public static string NormalizeUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url)) return url;
        var trimmed = url.Trim();

        // If it already parses as an absolute URI with an explicit scheme, keep it as-is
        if (Uri.TryCreate(trimmed, UriKind.Absolute, out _))
        {
            return trimmed;
        }

        // Bare domain without scheme (e.g., "example.com", "w3.org/TR") defaults to HTTPS
        return "https://" + trimmed;
    }

    public static ValidationResult ValidateUrl(string url, bool allowPrivateNetworks = false)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return ValidationResult.Failure("URL cannot be empty");
        }

        var normalizedUrl = NormalizeUrl(url);

        if (!Uri.TryCreate(normalizedUrl, UriKind.Absolute, out var uri))
        {
            return ValidationResult.Failure("Invalid URL format");
        }

        if (!AllowedSchemes.Contains(uri.Scheme.ToLowerInvariant()))
        {
            return ValidationResult.Failure($"Scheme '{uri.Scheme}' is not allowed. Only HTTP and HTTPS are supported");
        }

        if (allowPrivateNetworks)
        {
            return ValidationResult.Success(uri);
        }

        var host = uri.Host;

        // Ensure host has a domain extension or is an IP address (blocks bare single-word terms like 'not-a-url')
        if (!host.Contains('.') && !host.Contains(':'))
        {
            return ValidationResult.Failure("Invalid URL format");
        }
        
        // Block localhost and common localhost variations
        if (IsLocalhost(host))
        {
            return ValidationResult.Failure("Localhost URLs are not allowed");
        }

        // Try to resolve the hostname to IP addresses
        try
        {
            var addresses = Dns.GetHostAddresses(host);
            
            foreach (var address in addresses)
            {
                if (IsPrivateOrReservedIp(address))
                {
                    return ValidationResult.Failure($"Private or reserved IP addresses are not allowed: {address}");
                }
            }
        }
        catch (SocketException)
        {
            return ValidationResult.Failure($"Unable to resolve hostname: {host}");
        }

        return ValidationResult.Success(uri);
    }

    public static ValidationResult ValidateRedirectDestination(Uri destination, bool allowPrivateNetworks = false)
    {
        if (!AllowedSchemes.Contains(destination.Scheme.ToLowerInvariant()))
        {
            return ValidationResult.Failure($"Redirect to scheme '{destination.Scheme}' is not allowed");
        }

        if (allowPrivateNetworks)
        {
            return ValidationResult.Success(destination);
        }

        var host = destination.Host;
        
        if (IsLocalhost(host))
        {
            return ValidationResult.Failure("Redirect to localhost is not allowed");
        }

        try
        {
            var addresses = Dns.GetHostAddresses(host);
            
            foreach (var address in addresses)
            {
                if (IsPrivateOrReservedIp(address))
                {
                    return ValidationResult.Failure($"Redirect to private or reserved IP address is not allowed: {address}");
                }
            }
        }
        catch (SocketException)
        {
            return ValidationResult.Failure($"Unable to resolve redirect destination: {host}");
        }

        return ValidationResult.Success(destination);
    }

    private static bool IsLocalhost(string host)
    {
        var lowercaseHost = host.ToLowerInvariant();
        return lowercaseHost == "localhost" 
            || lowercaseHost == "localhost.localdomain"
            || lowercaseHost.EndsWith(".local")
            || lowercaseHost.EndsWith(".localhost");
    }

    private static bool IsPrivateOrReservedIp(IPAddress address)
    {
        // Check for blocked addresses
        if (BlockedIpAddresses.Contains(address))
        {
            return true;
        }

        var bytes = address.GetAddressBytes();

        if (address.AddressFamily == AddressFamily.InterNetwork)
        {
            // IPv4 private ranges
            // 10.0.0.0/8
            if (bytes[0] == 10)
                return true;

            // 172.16.0.0/12
            if (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31)
                return true;

            // 192.168.0.0/16
            if (bytes[0] == 192 && bytes[1] == 168)
                return true;

            // 127.0.0.0/8 (loopback)
            if (bytes[0] == 127)
                return true;

            // 169.254.0.0/16 (link-local)
            if (bytes[0] == 169 && bytes[1] == 254)
                return true;

            // 0.0.0.0/8
            if (bytes[0] == 0)
                return true;

            // 224.0.0.0/4 (multicast)
            if (bytes[0] >= 224 && bytes[0] <= 239)
                return true;

            // 240.0.0.0/4 (reserved)
            if (bytes[0] >= 240)
                return true;

            // Cloud metadata endpoints
            // 169.254.169.254 (AWS, Azure, GCP metadata)
            if (bytes[0] == 169 && bytes[1] == 254 && bytes[2] == 169 && bytes[3] == 254)
                return true;

            // 100.64.0.0/10 (shared address space)
            if (bytes[0] == 100 && bytes[1] >= 64 && bytes[1] <= 127)
                return true;
        }
        else if (address.AddressFamily == AddressFamily.InterNetworkV6)
        {
            // IPv6 loopback ::1
            if (address.Equals(IPAddress.IPv6Loopback))
                return true;

            // IPv6 link-local fe80::/10
            if (bytes[0] == 0xfe && (bytes[1] & 0xc0) == 0x80)
                return true;

            // IPv6 unique local fc00::/7
            if ((bytes[0] & 0xfe) == 0xfc)
                return true;

            // IPv6 multicast ff00::/8
            if (bytes[0] == 0xff)
                return true;
        }

        return false;
    }
}

public class ValidationResult
{
    public bool IsValid { get; }
    public string? ErrorMessage { get; }
    public Uri? ValidatedUri { get; }

    private ValidationResult(bool isValid, string? errorMessage, Uri? validatedUri)
    {
        IsValid = isValid;
        ErrorMessage = errorMessage;
        ValidatedUri = validatedUri;
    }

    public static ValidationResult Success(Uri uri) => new(true, null, uri);
    public static ValidationResult Failure(string errorMessage) => new(false, errorMessage, null);
}
