namespace OnlineCodingCompetition.Data.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OnlineCodingCompetition.Data.Common;
using OnlineCodingCompetition.Data.Entities;

public class ProgrammingLanguageConfiguration : IEntityTypeConfiguration<ProgrammingLanguage>
{
    public void Configure(EntityTypeBuilder<ProgrammingLanguage> builder)
    {
        builder.HasIndex(l => l.Name).IsUnique();
        builder.HasIndex(l => l.Code).IsUnique();

        // Начални данни, които влизат в миграцията (HasData).
        // Командите се изпълняват в отделна временна папка за всяко решение.
        builder.HasData(
            new ProgrammingLanguage
            {
                Id = 1, Code = LanguageCodes.Cpp, Name = "C++ 17", SourceFileName = "main.cpp",
                CompileCommand = "g++ -std=c++17 -O2 -o main main.cpp", RunCommand = "./main",
            },
            new ProgrammingLanguage
            {
                Id = 2, Code = LanguageCodes.CSharp, Name = "C# (.NET 8)", SourceFileName = "main.cs",
                CompileCommand = null, RunCommand = "dotnet main.dll",
            },
            new ProgrammingLanguage
            {
                Id = 3, Code = LanguageCodes.Java, Name = "Java", SourceFileName = "Main.java",
                CompileCommand = "javac Main.java", RunCommand = "java -Xss64m Main",
            },
            new ProgrammingLanguage
            {
                Id = 4, Code = LanguageCodes.Python, Name = "Python 3", SourceFileName = "main.py",
                CompileCommand = null, RunCommand = "python3 main.py",
            },
            new ProgrammingLanguage
            {
                Id = 5, Code = LanguageCodes.JavaScript, Name = "JavaScript (Node.js)", SourceFileName = "main.js",
                CompileCommand = null, RunCommand = "node main.js",
            });
    }
}
