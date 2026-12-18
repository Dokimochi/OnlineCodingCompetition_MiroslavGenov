namespace OnlineCodingCompetition.Web.Models;

using System.ComponentModel.DataAnnotations;
using OnlineCodingCompetition.Data.Common;
using OnlineCodingCompetition.Services.Users;

/// <summary>Формата за профила на потребителя.</summary>
public class ProfileFormModel
{
    [Required(ErrorMessage = "Въведете име.")]
    [StringLength(DataConstants.PersonNameMaxLength, ErrorMessage = "Името е до {1} символа.")]
    [Display(Name = "Име")]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Въведете фамилия.")]
    [StringLength(DataConstants.PersonNameMaxLength, ErrorMessage = "Фамилията е до {1} символа.")]
    [Display(Name = "Фамилия")]
    public string LastName { get; set; } = string.Empty;

    [Range(DataConstants.MinGrade, DataConstants.MaxGrade, ErrorMessage = "Класът е от {1} до {2}.")]
    [Display(Name = "Клас")]
    public int? Grade { get; set; }

    [Display(Name = "Училище")]
    public int? SchoolId { get; set; }

    public IReadOnlyList<SchoolOption> Schools { get; set; } = Array.Empty<SchoolOption>();
}
