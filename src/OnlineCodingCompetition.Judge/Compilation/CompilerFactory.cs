namespace OnlineCodingCompetition.Judge.Compilation;

using OnlineCodingCompetition.Data.Entities;

/// <summary>
/// Избира стратегията за компилиране: първата специализирана, която поддържа езика,
/// иначе компилиране с командата на езика.
/// </summary>
public class CompilerFactory
{
    private readonly IReadOnlyList<ICompiler> specialized;
    private readonly CommandCompiler fallback;

    public CompilerFactory(IEnumerable<ICompiler> compilers, CommandCompiler fallback)
    {
        this.specialized = compilers.Where(c => c is not CommandCompiler).ToList();
        this.fallback = fallback;
    }

    public ICompiler Get(ProgrammingLanguage language) =>
        this.specialized.FirstOrDefault(c => c.CanCompile(language)) ?? this.fallback;
}
