namespace OnlineCodingCompetition.Web.Areas.Identity.Pages.Account;

using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using OnlineCodingCompetition.Data.Common;
using OnlineCodingCompetition.Data.Entities;
using OnlineCodingCompetition.Services.Users;

/// <summary>Регистрация на нов участник: имейл, парола, име, клас и училище.</summary>
[AllowAnonymous]
public class RegisterModel : PageModel
{
    private readonly UserManager<ApplicationUser> userManager;
    private readonly SignInManager<ApplicationUser> signInManager;
    private readonly IUsersService users;

    public RegisterModel(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager, IUsersService users)
    {
        this.userManager = userManager;
        this.signInManager = signInManager;
        this.users = users;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string? ReturnUrl { get; set; }

    public IReadOnlyList<SchoolOption> Schools { get; private set; } = Array.Empty<SchoolOption>();

    public async Task OnGetAsync(string? returnUrl = null)
    {
        this.ReturnUrl = returnUrl;
        this.Schools = await this.users.GetSchoolsAsync();
    }

    public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
    {
        this.ReturnUrl = returnUrl;
        this.Schools = await this.users.GetSchoolsAsync();

        if (this.Input.SchoolId.HasValue && this.Schools.All(s => s.Id != this.Input.SchoolId))
        {
            this.ModelState.AddModelError("Input.SchoolId", "Изберете училище от списъка.");
        }

        if (!this.ModelState.IsValid)
        {
            return this.Page();
        }

        var user = new ApplicationUser
        {
            UserName = this.Input.Email,
            Email = this.Input.Email,
            FirstName = this.Input.FirstName.Trim(),
            LastName = this.Input.LastName.Trim(),
            Grade = (byte?)this.Input.Grade,
            SchoolId = this.Input.SchoolId,
            CreatedOn = DateTime.UtcNow,
        };

        var result = await this.userManager.CreateAsync(user, this.Input.Password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                this.ModelState.AddModelError(string.Empty, error.Description);
            }

            return this.Page();
        }

        await this.userManager.AddToRoleAsync(user, RoleNames.Contestant);
        await this.signInManager.SignInAsync(user, isPersistent: false);
        return this.LocalRedirect(this.Url.IsLocalUrl(returnUrl) ? returnUrl! : "/");
    }

    public class InputModel
    {
        [Required(ErrorMessage = "Въведете имейл.")]
        [EmailAddress(ErrorMessage = "Невалиден имейл.")]
        [Display(Name = "Имейл")]
        public string Email { get; set; } = string.Empty;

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

        [Required(ErrorMessage = "Въведете парола.")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "Паролата трябва да е от {2} до {1} символа.")]
        [DataType(DataType.Password)]
        [Display(Name = "Парола")]
        public string Password { get; set; } = string.Empty;

        [DataType(DataType.Password)]
        [Display(Name = "Повторете паролата")]
        [Compare(nameof(Password), ErrorMessage = "Паролите не съвпадат.")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
