namespace OnlineCodingCompetition.Web.Areas.Identity.Pages.Account;

using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;
using OnlineCodingCompetition.Data.Entities;
using OnlineCodingCompetition.Data.Seeding;

[AllowAnonymous]
public class LoginModel : PageModel
{
    private readonly SignInManager<ApplicationUser> signInManager;

    public LoginModel(SignInManager<ApplicationUser> signInManager, IOptions<SeedingOptions> seeding)
    {
        this.signInManager = signInManager;
        this.ShowDemoAccounts = seeding.Value.Enabled;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    public string? ReturnUrl { get; set; }

    /// <summary>Показва имейлите на демо акаунтите, когато демо данните са включени.</summary>
    public bool ShowDemoAccounts { get; }

    public async Task OnGetAsync(string? returnUrl = null)
    {
        this.ReturnUrl = returnUrl;
        await this.HttpContext.SignOutAsync(IdentityConstants.ExternalScheme);
    }

    public async Task<IActionResult> OnPostAsync(string? returnUrl = null)
    {
        this.ReturnUrl = returnUrl;
        if (!this.ModelState.IsValid)
        {
            return this.Page();
        }

        var result = await this.signInManager.PasswordSignInAsync(
            this.Input.Email, this.Input.Password, this.Input.RememberMe, lockoutOnFailure: true);

        if (result.Succeeded)
        {
            return this.LocalRedirect(this.Url.IsLocalUrl(returnUrl) ? returnUrl! : "/");
        }

        this.ModelState.AddModelError(string.Empty, result.IsLockedOut
            ? "Профилът е заключен. Опитайте отново по-късно или се обърнете към администратора."
            : "Грешен имейл или парола.");
        return this.Page();
    }

    public class InputModel
    {
        [Required(ErrorMessage = "Въведете имейл.")]
        [EmailAddress(ErrorMessage = "Невалиден имейл.")]
        [Display(Name = "Имейл")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Въведете парола.")]
        [DataType(DataType.Password)]
        [Display(Name = "Парола")]
        public string Password { get; set; } = string.Empty;

        [Display(Name = "Запомни ме")]
        public bool RememberMe { get; set; }
    }
}
