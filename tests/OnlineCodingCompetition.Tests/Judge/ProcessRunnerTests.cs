namespace OnlineCodingCompetition.Tests.Judge;

using OnlineCodingCompetition.Judge.Execution;

public class ProcessRunnerTests : IDisposable
{
    private readonly string directory = Directory.CreateTempSubdirectory("occ-test-").FullName;
    private readonly ProcessRunner runner = new();

    public void Dispose() => Directory.Delete(this.directory, true);

    [SkippableFact]
    public async Task Run_PassesInputAndReturnsOutput()
    {
        Skip.IfNot(Tools.Exists("python3"), "Няма python3.");
        await File.WriteAllTextAsync(Path.Combine(this.directory, "main.py"), "a, b = map(int, input().split())\nprint(a + b)\n");

        var result = await this.runner.RunAsync("python3 main.py", this.directory, "2 3", 5000, 256 * 1024, 1024);

        Assert.Equal(0, result.ExitCode);
        Assert.Equal("5", result.Output.Trim());
        Assert.False(result.TimedOut);
    }

    [SkippableFact]
    public async Task Run_InfiniteLoop_IsStoppedAtTimeLimit()
    {
        Skip.IfNot(Tools.Exists("python3"), "Няма python3.");
        await File.WriteAllTextAsync(Path.Combine(this.directory, "main.py"), "while True:\n    pass\n");

        var result = await this.runner.RunAsync("python3 main.py", this.directory, null, 500, 256 * 1024, 1024);

        Assert.True(result.TimedOut);
        Assert.Equal(500, result.TimeMs);
    }

    [SkippableFact]
    public async Task Run_TooMuchMemory_IsStopped()
    {
        Skip.IfNot(Tools.Exists("python3"), "Няма python3.");
        await File.WriteAllTextAsync(
            Path.Combine(this.directory, "main.py"),
            "import time\ndata = bytearray(300 * 1024 * 1024)\nfor i in range(0, len(data), 4096):\n    data[i] = 1\ntime.sleep(5)\n");

        var result = await this.runner.RunAsync("python3 main.py", this.directory, null, 10_000, 64 * 1024, 1024);

        Assert.True(result.MemoryExceeded);
        Assert.False(result.TimedOut);
    }

    [SkippableFact]
    public async Task Run_TooMuchOutput_IsStopped()
    {
        Skip.IfNot(Tools.Exists("python3"), "Няма python3.");
        await File.WriteAllTextAsync(Path.Combine(this.directory, "main.py"), "while True:\n    print('x' * 1000)\n");

        var result = await this.runner.RunAsync("python3 main.py", this.directory, null, 5000, 256 * 1024, 10_000);

        Assert.True(result.OutputExceeded);
        Assert.Equal(10_000, result.Output.Length);
    }

    [Fact]
    public async Task Run_MissingProgram_ReportsFailedToStart()
    {
        var result = await this.runner.RunAsync("no-such-compiler-xyz main.c", this.directory, null, 1000, null, 1024);

        Assert.True(result.FailedToStart);
    }
}
