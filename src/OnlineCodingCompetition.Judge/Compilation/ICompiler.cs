namespace OnlineCodingCompetition.Judge.Compilation;

using OnlineCodingCompetition.Data.Entities;

/// <summary>
/// Шаблон Strategy: компилиране на кода в папката на решението.
/// CompilerFactory избира реализацията според кода на езика.
/// </summary>
public interface ICompiler
{
    /// <summary>Дали тази стратегия е за дадения език.</summary>
    bool CanCompile(ProgrammingLanguage language);

    Task<CompileResult> CompileAsync(string workingDirectory, ProgrammingLanguage language, CancellationToken cancellationToken);
}
