namespace OnlineCodingCompetition.Data.Entities;

using System.ComponentModel.DataAnnotations;
using OnlineCodingCompetition.Data.Common;

/// <summary>Език, на който може да се изпрати решение, и командите за компилиране и пускане.</summary>
public class ProgrammingLanguage
{
    public int Id { get; set; }

    [Required]
    [MaxLength(DataConstants.LanguageNameMaxLength)]
    public string Name { get; set; } = null!;

    /// <summary>Постоянен код на езика (cpp, csharp, java, python, javascript). По него проверката избира как да компилира.</summary>
    [Required]
    [MaxLength(DataConstants.LanguageCodeMaxLength)]
    public string Code { get; set; } = null!;

    /// <summary>Име на файла, в който се записва кодът (напр. main.cpp, Main.java).</summary>
    [Required]
    [MaxLength(DataConstants.SourceFileNameMaxLength)]
    public string SourceFileName { get; set; } = null!;

    /// <summary>Празно за езици, които не се компилират (Python, JavaScript) и за C#, който се компилира от вградения компилатор.</summary>
    [MaxLength(DataConstants.CommandMaxLength)]
    public string? CompileCommand { get; set; }

    [Required]
    [MaxLength(DataConstants.CommandMaxLength)]
    public string RunCommand { get; set; } = null!;

    public bool IsEnabled { get; set; } = true;

    public ICollection<Submission> Submissions { get; set; } = new HashSet<Submission>();
}
