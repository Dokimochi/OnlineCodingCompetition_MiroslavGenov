namespace OnlineCodingCompetition.Judge.Compilation;

using Microsoft.Extensions.Options;
using OnlineCodingCompetition.Data.Entities;
using OnlineCodingCompetition.Judge.Execution;

/// <summary>
/// Компилира с командата, записана за езика (напр. g++ или javac).
/// Езиците без команда (Python, JavaScript) не се компилират.
/// </summary>
public class CommandCompiler : ICompiler
{
    private const int MaxOutputChars = 8000;

    private readonly ProcessRunner runner;
    private readonly JudgeOptions options;

    public CommandCompiler(ProcessRunner runner, IOptions<JudgeOptions> options)
    {
        this.runner = runner;
        this.options = options.Value;
    }

    public bool CanCompile(ProgrammingLanguage language) => true;

    public async Task<CompileResult> CompileAsync(string workingDirectory, ProgrammingLanguage language, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(language.CompileCommand))
        {
            return CompileResult.Success();
        }

        var result = await this.runner.RunAsync(
            language.CompileCommand, workingDirectory, input: null, this.options.CompileTimeLimitMs,
            memoryLimitKb: null, MaxOutputChars, cancellationToken);

        var output = Trim((result.Error + "\n" + result.Output).Trim());

        if (result.FailedToStart)
        {
            return new CompileResult(false, output, SystemFailure: true);
        }

        if (result.TimedOut)
        {
            return new CompileResult(false, "Компилирането продължи твърде дълго.");
        }

        return new CompileResult(result.ExitCode == 0, output);
    }

    private static string Trim(string text) => text.Length <= MaxOutputChars ? text : text[..MaxOutputChars] + "\n…";
}
