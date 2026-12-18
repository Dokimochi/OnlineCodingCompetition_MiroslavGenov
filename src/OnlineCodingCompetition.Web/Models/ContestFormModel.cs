namespace OnlineCodingCompetition.Web.Models;

using System.ComponentModel.DataAnnotations;
using OnlineCodingCompetition.Data.Common;
using OnlineCodingCompetition.Data.Enums;

/// <summary>Формата за създаване и редакция на състезание. Датите са в местно време.</summary>
public class ContestFormModel
{
    public int? Id { get; set; }

    [Required(ErrorMessage = "Въведете име.")]
    [StringLength(DataConstants.TitleMaxLength, MinimumLength = 3, ErrorMessage = "Името трябва да е от {2} до {1} символа.")]
    [Display(Name = "Име")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Въведете описание.")]
    [StringLength(DataConstants.DescriptionMaxLength, ErrorMessage = "Описанието е до {1} символа.")]
    [Display(Name = "Описание")]
    public string Description { get; set; } = string.Empty;

    [Required(ErrorMessage = "Задайте началото на записването.")]
    [Display(Name = "Записване от")]
    public DateTime RegistrationStart { get; set; }

    [Required(ErrorMessage = "Задайте края на записването.")]
    [Display(Name = "Записване до")]
    public DateTime RegistrationEnd { get; set; }

    [Required(ErrorMessage = "Задайте началото на състезанието.")]
    [Display(Name = "Начало")]
    public DateTime StartTime { get; set; }

    [Required(ErrorMessage = "Задайте края на състезанието.")]
    [Display(Name = "Край")]
    public DateTime EndTime { get; set; }

    [Display(Name = "Класиране")]
    public ScoringType ScoringType { get; set; } = ScoringType.Ioi;

    [Range(DataConstants.MinGrade, DataConstants.MaxGrade, ErrorMessage = "Класът е от {1} до {2}.")]
    [Display(Name = "От клас")]
    public int? MinGrade { get; set; }

    [Range(DataConstants.MinGrade, DataConstants.MaxGrade, ErrorMessage = "Класът е от {1} до {2}.")]
    [Display(Name = "До клас")]
    public int? MaxGrade { get; set; }

    [Range(1, 100_000, ErrorMessage = "Броят места е от {1} до {2}.")]
    [Display(Name = "Брой места")]
    public int? MaxParticipants { get; set; }

    [Display(Name = "Публикувано (вижда се от участниците)")]
    public bool IsPublished { get; set; }
}
