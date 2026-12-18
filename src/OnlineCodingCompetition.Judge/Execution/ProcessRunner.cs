namespace OnlineCodingCompetition.Judge.Execution;

using System.ComponentModel;
using System.Diagnostics;
using System.Text;

/// <summary>
/// Пуска външна програма в отделен процес: подава входа, следи времето и паметта
/// и спира процеса, ако превиши някой лимит.
/// </summary>
public class ProcessRunner
{
    private const int ErrorLimitChars = 64 * 1024;
    private const int SampleIntervalMs = 5;

    public async Task<ProcessRunResult> RunAsync(
        string command,
        string workingDirectory,
        string? input,
        int timeLimitMs,
        int? memoryLimitKb,
        int outputLimitChars,
        CancellationToken cancellationToken = default)
    {
        var (fileName, arguments) = CommandLine.Parse(command, workingDirectory);
        var startInfo = new ProcessStartInfo(fileName)
        {
            WorkingDirectory = workingDirectory,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardOutputEncoding = new UTF8Encoding(false),
            StandardErrorEncoding = new UTF8Encoding(false),
        };
        arguments.ForEach(startInfo.ArgumentList.Add);

        using var process = new Process { StartInfo = startInfo };
        var stopwatch = Stopwatch.StartNew();
        try
        {
            process.Start();
        }
        catch (Win32Exception ex)
        {
            return new ProcessRunResult
            {
                ExitCode = -1,
                FailedToStart = true,
                Error = $"Програмата „{fileName}“ не може да се стартира: {ex.Message}",
            };
        }

        var outputExceeded = false;
        var outputTask = ReadLimitedAsync(process.StandardOutput, outputLimitChars, () =>
        {
            outputExceeded = true;
            Kill(process);
        });
        var errorTask = ReadLimitedAsync(process.StandardError, ErrorLimitChars, () => { });

        await WriteInputAsync(process, input);

        long peakBytes = 0;
        var timedOut = false;
        var memoryExceeded = false;

        while (!process.WaitForExit(0))
        {
            peakBytes = Math.Max(peakBytes, ReadPeakMemory(process));

            if (memoryLimitKb.HasValue && peakBytes / 1024 > memoryLimitKb.Value)
            {
                memoryExceeded = true;
                Kill(process);
                break;
            }

            if (stopwatch.ElapsedMilliseconds > timeLimitMs)
            {
                timedOut = true;
                Kill(process);
                break;
            }

            if (cancellationToken.IsCancellationRequested)
            {
                Kill(process);
                cancellationToken.ThrowIfCancellationRequested();
            }

            await Task.Delay(SampleIntervalMs, CancellationToken.None);
        }

        await process.WaitForExitAsync(CancellationToken.None);
        stopwatch.Stop();

        return new ProcessRunResult
        {
            ExitCode = process.ExitCode,
            Output = await outputTask,
            Error = await errorTask,
            TimeMs = (int)Math.Min(stopwatch.ElapsedMilliseconds, timeLimitMs),
            PeakMemoryKb = (int)(peakBytes / 1024),
            TimedOut = timedOut,
            MemoryExceeded = memoryExceeded,
            OutputExceeded = outputExceeded,
        };
    }

    private static async Task WriteInputAsync(Process process, string? input)
    {
        try
        {
            if (!string.IsNullOrEmpty(input))
            {
                await process.StandardInput.WriteAsync(input);
                if (!input.EndsWith('\n'))
                {
                    await process.StandardInput.WriteAsync('\n');
                }
            }

            process.StandardInput.Close();
        }
        catch (IOException)
        {
            // Програмата е приключила, без да прочете целия вход.
        }
    }

    private static async Task<string> ReadLimitedAsync(StreamReader reader, int limitChars, Action onExceeded)
    {
        var builder = new StringBuilder();
        var buffer = new char[4096];
        int read;
        while ((read = await reader.ReadAsync(buffer, 0, buffer.Length)) > 0)
        {
            if (builder.Length + read > limitChars)
            {
                builder.Append(buffer, 0, Math.Max(0, limitChars - builder.Length));
                onExceeded();
                break;
            }

            builder.Append(buffer, 0, read);
        }

        return builder.ToString();
    }

    private static long ReadPeakMemory(Process process)
    {
        try
        {
            process.Refresh();
            return process.PeakWorkingSet64;
        }
        catch (Exception ex) when (ex is InvalidOperationException or Win32Exception or NotSupportedException)
        {
            return 0;
        }
    }

    private static void Kill(Process process)
    {
        try
        {
            process.Kill(entireProcessTree: true);
        }
        catch (Exception ex) when (ex is InvalidOperationException or Win32Exception)
        {
            // Процесът вече е приключил.
        }
    }
}
