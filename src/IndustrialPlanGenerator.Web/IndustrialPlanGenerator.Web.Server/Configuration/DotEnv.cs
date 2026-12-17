namespace IndustrialPlanGenerator.Web.Server.Configuration;

/// <summary>
/// Minimal .env loader. Reads KEY=VALUE lines and registers them as process environment
/// variables, which ASP.NET Core configuration picks up with higher priority than
/// appsettings.json. The file is optional: when it does not exist, configuration comes
/// from appsettings and the real environment only.
/// </summary>
/// <remarks>
/// Supported syntax: blank lines, comments starting with <c>#</c>, optional surrounding
/// quotes on values, and <c>__</c> in keys to build hierarchical names (standard ASP.NET
/// Core: <c>ConnectionStrings__Postgres</c> maps to <c>ConnectionStrings:Postgres</c>).
/// Variables already present in the environment are never overwritten, so a variable set
/// by the shell, CI or a container always wins over the file.
/// </remarks>
public static class DotEnv
{
    private const string FileName = ".env";

    /// <summary>Loads the nearest .env file, if any, into the process environment.</summary>
    /// <param name="startDirectory">Directory to start the upward search from; defaults to the current one.</param>
    public static void Load(string? startDirectory = null)
    {
        var path = FindFile(startDirectory ?? Directory.GetCurrentDirectory())
            ?? FindFile(AppContext.BaseDirectory);

        if (path is null)
        {
            return;
        }

        foreach (var rawLine in File.ReadLines(path))
        {
            var line = rawLine.Trim().TrimStart('\uFEFF');
            if (line.Length == 0 || line.StartsWith('#'))
            {
                continue;
            }

            var separator = line.IndexOf('=');
            if (separator <= 0)
            {
                continue;
            }

            var key = line[..separator].Trim();
            var value = Unquote(line[(separator + 1)..].Trim());

            // The real environment always wins over the file.
            if (key.Length > 0 && Environment.GetEnvironmentVariable(key) is null)
            {
                Environment.SetEnvironmentVariable(key, value);
            }
        }
    }

    /// <summary>Walks up from <paramref name="startDirectory"/> looking for the .env file.</summary>
    private static string? FindFile(string startDirectory)
    {
        for (var current = new DirectoryInfo(startDirectory); current is not null; current = current.Parent)
        {
            var candidate = Path.Combine(current.FullName, FileName);
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        return null;
    }

    private static string Unquote(string value) =>
        value.Length >= 2 && ((value[0] == '"' && value[^1] == '"') || (value[0] == '\'' && value[^1] == '\''))
            ? value[1..^1]
            : value;
}
