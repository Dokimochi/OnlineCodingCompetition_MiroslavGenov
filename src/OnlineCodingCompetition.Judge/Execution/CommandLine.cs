namespace OnlineCodingCompetition.Judge.Execution;

using System.Runtime.InteropServices;
using System.Text;

/// <summary>Разделя команда като "g++ -O2 -o main main.cpp" на програма и аргументи.</summary>
public static class CommandLine
{
    public static (string FileName, List<string> Arguments) Parse(string command, string workingDirectory)
    {
        var parts = Split(command);
        if (parts.Count == 0)
        {
            throw new ArgumentException("Командата е празна.", nameof(command));
        }

        return (ResolveProgram(parts[0], workingDirectory), parts.Skip(1).ToList());
    }

    private static string ResolveProgram(string program, string workingDirectory)
    {
        // Програма от папката на решението, напр. ./main
        if (program.StartsWith("./", StringComparison.Ordinal) || program.StartsWith(".\\", StringComparison.Ordinal))
        {
            var path = Path.Combine(workingDirectory, program[2..]);
            if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows) && !File.Exists(path) && File.Exists(path + ".exe"))
            {
                path += ".exe";
            }

            return path;
        }

        // На Windows "python3" обикновено е само пряк път към Microsoft Store; инсталираният Python е "python".
        if (program == "python3" && RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            return "python";
        }

        // dotnet се взима от същата инсталация, на която работи сайтът.
        if (program == "dotnet")
        {
            return DotnetHost.Path;
        }

        return program;
    }

    private static List<string> Split(string command)
    {
        var parts = new List<string>();
        var current = new StringBuilder();
        var inQuotes = false;

        foreach (var c in command)
        {
            if (c == '"')
            {
                inQuotes = !inQuotes;
            }
            else if (char.IsWhiteSpace(c) && !inQuotes)
            {
                if (current.Length > 0)
                {
                    parts.Add(current.ToString());
                    current.Clear();
                }
            }
            else
            {
                current.Append(c);
            }
        }

        if (current.Length > 0)
        {
            parts.Add(current.ToString());
        }

        return parts;
    }
}
