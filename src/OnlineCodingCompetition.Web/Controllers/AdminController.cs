namespace OnlineCodingCompetition.Web.Controllers;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OnlineCodingCompetition.Data.Common;
using OnlineCodingCompetition.Services.Users;
using OnlineCodingCompetition.Web.Infrastructure;

/// <summary>Управление на потребителите (само за администратор).</summary>
[Authorize(Roles = RoleNames.Administrator)]
public class AdminController : AppControllerBase
{
    private readonly IUsersService users;

    public AdminController(IUsersService users)
    {
        this.users = users;
    }

    public async Task<IActionResult> Users() => this.View(await this.users.GetAllAsync());

    [HttpPost]
    public async Task<IActionResult> SetRole(string id, string role)
    {
        var result = await this.users.SetRoleAsync(id, role, this.UserId);
        if (result.Succeeded)
        {
            this.Success("Ролята е сменена.");
        }
        else
        {
            this.Error(result.Error!);
        }

        return this.RedirectToAction(nameof(this.Users));
    }

    [HttpPost]
    public async Task<IActionResult> SetLocked(string id, bool locked)
    {
        var result = await this.users.SetLockedAsync(id, locked, this.UserId);
        if (result.Succeeded)
        {
            this.Success(locked ? "Профилът е блокиран." : "Профилът е отблокиран.");
        }
        else
        {
            this.Error(result.Error!);
        }

        return this.RedirectToAction(nameof(this.Users));
    }
}
