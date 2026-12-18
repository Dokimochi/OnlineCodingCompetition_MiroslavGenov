namespace OnlineCodingCompetition.Tests.Judge;

/// <summary>Проверява дали компилаторът или интерпретаторът е инсталиран, за да се пропуснат тестовете без него.</summary>
internal static class Tools
{
    public static bool Exists(string program)
    {
        var paths = (Environment.GetEnvironmentVariable("PATH") ?? string.Empty).Split(Path.PathSeparator);
        var names = OperatingSystem.IsWindows() ? new[] { program + ".exe", program + ".cmd" } : new[] { program };
        return paths.Any(p => names.Any(n => File.Exists(Path.Combine(p, n))));
    }
}
