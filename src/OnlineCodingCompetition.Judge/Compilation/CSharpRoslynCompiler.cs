namespace OnlineCodingCompetition.Judge.Compilation;

using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using OnlineCodingCompetition.Data.Common;
using OnlineCodingCompetition.Data.Entities;

/// <summary>
/// Компилира C# с вградения компилатор Roslyn, без отделен проект и без dotnet build.
/// Резултатът е main.dll, който после се пуска с "dotnet main.dll".
/// </summary>
public class CSharpRoslynCompiler : ICompiler
{
    private const int MaxErrors = 20;

    private const string GlobalUsings =
        "global using System;\nglobal using System.Collections.Generic;\nglobal using System.IO;\n" +
        "global using System.Linq;\nglobal using System.Text;\n";

    private const string RuntimeConfig =
        "{\"runtimeOptions\":{\"tfm\":\"net8.0\",\"framework\":{\"name\":\"Microsoft.NETCore.App\",\"version\":\"8.0.0\"}}}";

    // Библиотеките на .NET, срещу които се компилира (зареждат се веднъж).
    private static readonly Lazy<MetadataReference[]> References = new(LoadReferences);

    public bool CanCompile(ProgrammingLanguage language) => language.Code == LanguageCodes.CSharp;

    public Task<CompileResult> CompileAsync(string workingDirectory, ProgrammingLanguage language, CancellationToken cancellationToken) =>
        Task.Run(() => this.Compile(workingDirectory, language), cancellationToken);

    private CompileResult Compile(string workingDirectory, ProgrammingLanguage language)
    {
        var sourcePath = Path.Combine(workingDirectory, language.SourceFileName);
        var parseOptions = new CSharpParseOptions(LanguageVersion.Latest);
        var trees = new[]
        {
            CSharpSyntaxTree.ParseText(File.ReadAllText(sourcePath), parseOptions, language.SourceFileName, Encoding.UTF8),
            CSharpSyntaxTree.ParseText(GlobalUsings, parseOptions, "GlobalUsings.cs", Encoding.UTF8),
        };

        var compilation = CSharpCompilation.Create(
            "main",
            trees,
            References.Value,
            new CSharpCompilationOptions(OutputKind.ConsoleApplication, optimizationLevel: OptimizationLevel.Release));

        using var stream = File.Create(Path.Combine(workingDirectory, "main.dll"));
        var result = compilation.Emit(stream);

        var errors = result.Diagnostics
            .Where(d => d.Severity == DiagnosticSeverity.Error)
            .Take(MaxErrors)
            .Select(d => d.ToString())
            .ToList();

        if (!result.Success)
        {
            return new CompileResult(false, string.Join('\n', errors));
        }

        File.WriteAllText(Path.Combine(workingDirectory, "main.runtimeconfig.json"), RuntimeConfig);
        return CompileResult.Success();
    }

    private static MetadataReference[] LoadReferences()
    {
        // Само библиотеките от Microsoft.NETCore.App, т.е. от същата папка като System.Private.CoreLib.
        var runtimeDirectory = Path.GetDirectoryName(typeof(object).Assembly.Location)!;
        var trusted = (AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") as string ?? string.Empty)
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Where(p => string.Equals(Path.GetDirectoryName(p), runtimeDirectory, StringComparison.OrdinalIgnoreCase));

        return trusted.Select(p => (MetadataReference)MetadataReference.CreateFromFile(p)).ToArray();
    }
}
