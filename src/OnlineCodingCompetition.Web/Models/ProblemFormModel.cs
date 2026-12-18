namespace OnlineCodingCompetition.Web.Models;

using System.ComponentModel.DataAnnotations;
using OnlineCodingCompetition.Data.Common;
using OnlineCodingCompetition.Data.Enums;

/// <summary>Формата за задача.</summary>
public class ProblemFormModel
{
    public int? Id { get; set; }

    public int ContestId { get; set; }

    public string ContestTitle { get; set; } = string.Empty;

    [Required(ErrorMessage = "Въведете име.")]
    [StringLength(DataConstants.TitleMaxLength, MinimumLength = 2, ErrorMessage = "Името трябва да е от {2} до {1} символа.")]
    [Display(Name = "Име")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Въведете условие.")]
    [Display(Name = "Условие (Markdown)")]
    public string Statement { get; set; } = string.Empty;

    [Range(100, 20_000, ErrorMessage = "Лимитът за време е от {1} до {2} ms.")]
    [Display(Name = "Лимит за време (ms)")]
    public int TimeLimitMs { get; set; } = 1000;

    [Range(16, 1024, ErrorMessage = "Лимитът за памет е от {1} до {2} MB.")]
    [Display(Name = "Лимит за памет (MB)")]
    public int MemoryLimitMb { get; set; } = 256;

    [Display(Name = "Сравняване на изхода")]
    public CheckerType CheckerType { get; set; } = CheckerType.Tokens;
}
