namespace VeridexAda.Api.Configuration;

public static class DotEnvLoader
{
    /// <summary>
    /// Loads environment variables from the nearest .env file (without overriding
    /// variables already defined in the host environment).
    /// </summary>
    public static void Load()
    {
        var envPath = FindEnvFile(Directory.GetCurrentDirectory())
            ?? FindEnvFile(AppContext.BaseDirectory);

        if (envPath == null || !File.Exists(envPath))
        {
            return;
        }

        foreach (var rawLine in File.ReadAllLines(envPath))
        {
            var line = rawLine.Trim();
            if (string.IsNullOrEmpty(line) || line.StartsWith('#'))
            {
                continue;
            }

            if (line.StartsWith("export ", StringComparison.OrdinalIgnoreCase))
            {
                line = line[7..].Trim();
            }

            var separatorIndex = line.IndexOf('=');
            if (separatorIndex <= 0)
            {
                continue;
            }

            var key = line[..separatorIndex].Trim();
            var value = line[(separatorIndex + 1)..].Trim();

            if (value.Length >= 2 &&
                ((value.StartsWith('"') && value.EndsWith('"')) ||
                 (value.StartsWith('\'') && value.EndsWith('\''))))
            {
                value = value[1..^1];
            }

            if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable(key)))
            {
                Environment.SetEnvironmentVariable(key, value);
            }
        }
    }

    private static string? FindEnvFile(string startDirectory)
    {
        var current = new DirectoryInfo(startDirectory);
        for (int depth = 0; depth < 6 && current != null; depth++)
        {
            var directCandidate = Path.Combine(current.FullName, ".env");
            if (File.Exists(directCandidate))
            {
                return directCandidate;
            }

            var serverSubdirCandidate = Path.Combine(current.FullName, "veridex_ada_server", ".env");
            if (File.Exists(serverSubdirCandidate))
            {
                return serverSubdirCandidate;
            }

            current = current.Parent;
        }
        return null;
    }
}
