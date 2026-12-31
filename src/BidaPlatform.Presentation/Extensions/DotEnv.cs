namespace BidaPlatform.Presentation.Extensions;

public static class DotEnv
{
    /// <summary>
    /// Loads the nearest .env file for local development. Variables that are already set win.
    /// </summary>
    public static void Load()
    {
        for (var dir = new DirectoryInfo(Directory.GetCurrentDirectory()); dir is not null; dir = dir.Parent)
        {
            var path = Path.Combine(dir.FullName, ".env");
            if (!File.Exists(path))
                continue;

            foreach (var line in File.ReadLines(path))
            {
                var parts = line.Split('=', 2, StringSplitOptions.TrimEntries);
                if (parts.Length == 2 && !parts[0].StartsWith('#') &&
                    Environment.GetEnvironmentVariable(parts[0]) is null)
                    Environment.SetEnvironmentVariable(parts[0], parts[1]);
            }

            return;
        }
    }
}
