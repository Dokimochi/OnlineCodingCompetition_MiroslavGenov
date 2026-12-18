namespace OnlineCodingCompetition.Web.Models;

using System.ComponentModel.DataAnnotations;

/// <summary>Формата за нов тест.</summary>
public class TestCaseFormModel
{
    [Display(Name = "Вход")]
    public string? Input { get; set; }

    [Required(ErrorMessage = "Въведете очаквания изход.")]
    [Display(Name = "Очакван изход")]
    public string ExpectedOutput { get; set; } = string.Empty;

    [Range(0, 1000, ErrorMessage = "Точките са от {1} до {2}.")]
    [Display(Name = "Точки")]
    public int Points { get; set; } = 10;

    [Display(Name = "Примерен (показва се в условието)")]
    public bool IsSample { get; set; }
}
