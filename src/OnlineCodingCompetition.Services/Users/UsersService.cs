namespace OnlineCodingCompetition.Services.Users;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using OnlineCodingCompetition.Data;
using OnlineCodingCompetition.Data.Common;
using OnlineCodingCompetition.Data.Entities;
using OnlineCodingCompetition.Services.Common;

public class UsersService : IUsersService
{
    private static readonly string[] Roles = { RoleNames.Administrator, RoleNames.Organizer, RoleNames.Contestant };

    private readonly ApplicationDbContext dbContext;
    private readonly UserManager<ApplicationUser> userManager;

    public UsersService(ApplicationDbContext dbContext, UserManager<ApplicationUser> userManager)
    {
        this.dbContext = dbContext;
        this.userManager = userManager;
    }

    public async Task<IReadOnlyList<UserListItem>> GetAllAsync()
    {
        var now = DateTimeOffset.UtcNow;
        var users = await this.dbContext.Users
            .AsNoTracking()
            .OrderBy(u => u.LastName).ThenBy(u => u.FirstName)
            .Select(u => new
            {
                u.Id,
                u.Email,
                FullName = u.FirstName + " " + u.LastName,
                School = u.School != null ? u.School.Name + ", " + u.School.City : null,
                u.Grade,
                u.LockoutEnd,
                u.CreatedOn,
                Role = this.dbContext.UserRoles
                    .Where(ur => ur.UserId == u.Id)
                    .Join(this.dbContext.Roles, ur => ur.RoleId, r => r.Id, (ur, r) => r.Name)
                    .FirstOrDefault(),
            })
            .ToListAsync();

        return users
            .Select(u => new UserListItem(
                u.Id, u.Email ?? string.Empty, u.FullName, u.School, u.Grade, u.Role ?? "–",
                u.LockoutEnd.HasValue && u.LockoutEnd > now, u.CreatedOn))
            .ToList();
    }

    public async Task<ServiceResult> SetRoleAsync(string userId, string role, string currentUserId)
    {
        if (!Roles.Contains(role))
        {
            return ServiceResult.Invalid("Невалидна роля.");
        }

        if (userId == currentUserId)
        {
            return ServiceResult.Invalid("Не може да промените собствената си роля.");
        }

        var user = await this.userManager.FindByIdAsync(userId);
        if (user == null)
        {
            return ServiceResult.NotFound("Потребителят не е намерен.");
        }

        var current = await this.userManager.GetRolesAsync(user);
        await this.userManager.RemoveFromRolesAsync(user, current);
        var result = await this.userManager.AddToRoleAsync(user, role);

        return result.Succeeded
            ? ServiceResult.Success()
            : ServiceResult.Invalid(string.Join(" ", result.Errors.Select(e => e.Description)));
    }

    public async Task<ServiceResult> SetLockedAsync(string userId, bool locked, string currentUserId)
    {
        if (userId == currentUserId)
        {
            return ServiceResult.Invalid("Не може да блокирате собствения си профил.");
        }

        var user = await this.userManager.FindByIdAsync(userId);
        if (user == null)
        {
            return ServiceResult.NotFound("Потребителят не е намерен.");
        }

        await this.userManager.SetLockoutEnabledAsync(user, true);
        await this.userManager.SetLockoutEndDateAsync(user, locked ? DateTimeOffset.MaxValue : null);
        return ServiceResult.Success();
    }

    public async Task<IReadOnlyList<SchoolOption>> GetSchoolsAsync() =>
        await this.dbContext.Schools
            .AsNoTracking()
            .OrderBy(s => s.City).ThenBy(s => s.Name)
            .Select(s => new SchoolOption(s.Id, s.Name, s.City))
            .ToListAsync();

    public async Task<ProfileInput?> GetProfileAsync(string userId) =>
        await this.dbContext.Users
            .AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new ProfileInput { FirstName = u.FirstName, LastName = u.LastName, Grade = u.Grade, SchoolId = u.SchoolId })
            .FirstOrDefaultAsync();

    public async Task<ServiceResult> UpdateProfileAsync(string userId, ProfileInput input)
    {
        var user = await this.dbContext.Users.FirstOrDefaultAsync(u => u.Id == userId);
        if (user == null)
        {
            return ServiceResult.NotFound("Потребителят не е намерен.");
        }

        if (string.IsNullOrWhiteSpace(input.FirstName) || string.IsNullOrWhiteSpace(input.LastName))
        {
            return ServiceResult.Invalid("Въведете име и фамилия.");
        }

        if (input.Grade is < DataConstants.MinGrade or > DataConstants.MaxGrade)
        {
            return ServiceResult.Invalid("Класът трябва да е от 1 до 12.");
        }

        if (input.SchoolId.HasValue && !await this.dbContext.Schools.AnyAsync(s => s.Id == input.SchoolId))
        {
            return ServiceResult.Invalid("Изберете училище от списъка.");
        }

        user.FirstName = input.FirstName.Trim();
        user.LastName = input.LastName.Trim();
        user.Grade = input.Grade;
        user.SchoolId = input.SchoolId;
        await this.dbContext.SaveChangesAsync();
        return ServiceResult.Success();
    }
}
