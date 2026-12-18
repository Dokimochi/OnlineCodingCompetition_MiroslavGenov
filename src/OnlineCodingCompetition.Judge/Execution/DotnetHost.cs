namespace OnlineCodingCompetition.Judge.Execution;

using System.Runtime.InteropServices;

/// <summary>Пътят до dotnet, на който работи сайтът. Използва се, за да се пускат решенията на C#.</summary>
public static class DotnetHost
{
    private static readonly Lazy<string> LazyPath = new(FindPath);

    public static string Path => LazyPath.Value;

    private static string FindPath()
    {
        // .../dotnet/shared/Microsoft.NETCore.App/8.0.x/ -> .../dotnet/
        var runtimeDirectory = RuntimeEnvironment.GetRuntimeDirectory();
        var root = Directory.GetParent(runtimeDirectory.TrimEnd('/', '\\'))?.Parent?.Parent?.FullName;
        var executable = RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? "dotnet.exe" : "dotnet";

        if (root != null)
        {
            var candidate = System.IO.Path.Combine(root, executable);
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        return "dotnet";
    }
}
