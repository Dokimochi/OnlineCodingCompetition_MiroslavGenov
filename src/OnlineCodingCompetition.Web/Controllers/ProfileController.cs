namespace OnlineCodingCompetition.Web.Controllers;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OnlineCodingCompetition.Services.Users;
using OnlineCodingCompetition.Web.Infrastructure;
using OnlineCodingCompetition.Web.Models;

[Authorize]
public class ProfileController : AppControllerBase
{
    private readonly IUsersService users;

    public ProfileController(IUsersService users)
    {
        this.users = users;
    }

    public async Task<IActionResult> Edit()
    {
        var profile = await this.users.GetProfileAsync(this.UserId);
        if (profile == null)
        {
            return this.NotFound();
        }

        return this.View(new ProfileFormModel
        {
            FirstName = profile.FirstName,
            LastName = profile.LastName,
            Grade = profile.Grade,
            SchoolId = profile.SchoolId,
            Schools = await this.users.GetSchoolsAsync(),
        });
    }

    [HttpPost]
    public async Task<IActionResult> Edit(ProfileFormModel form)
    {
        if (this.ModelState.IsValid)
        {
            var result = await this.users.UpdateProfileAsync(this.UserId, new ProfileInput
            {
                FirstName = form.FirstName,
                LastName = form.LastName,
                Grade = (byte?)form.Grade,
                SchoolId = form.SchoolId,
            });

            if (result.Succeeded)
            {
                this.Success("Профилът е запазен.");
                return this.RedirectToAction(nameof(this.Edit));
            }

            this.ModelState.AddModelError(string.Empty, result.Error!);
        }

        form.Schools = await this.users.GetSchoolsAsync();
        return this.View(form);
    }
}
