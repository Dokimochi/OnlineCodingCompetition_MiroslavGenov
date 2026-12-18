namespace OnlineCodingCompetition.Web.Models;

using System.ComponentModel.DataAnnotations;
using OnlineCodingCompetition.Data.Common;

/// <summary>Формата за изпращане на решение.</summary>
public class SubmitSolutionModel
{
    public int ProblemId { get; set; }

    [Required(ErrorMessage = "Изберете език.")]
    [Display(Name = "Език")]
    public int? LanguageId { get; set; }

    [Required(ErrorMessage = "Въведете кода на решението.")]
    [StringLength(DataConstants.SourceCodeMaxLength, ErrorMessage = "Кодът е до {1} символа.")]
    [Display(Name = "Код")]
    public string SourceCode { get; set; } = string.Empty;
}
