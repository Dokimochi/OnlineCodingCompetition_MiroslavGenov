namespace OnlineCodingCompetition.Web.Infrastructure;

using Microsoft.AspNetCore.Identity;

/// <summary>Съобщенията за грешки на ASP.NET Core Identity на български.</summary>
public class BulgarianIdentityErrorDescriber : IdentityErrorDescriber
{
    public override IdentityError DefaultError() => Error(nameof(this.DefaultError), "Възникна грешка.");

    public override IdentityError DuplicateEmail(string email) => Error(nameof(this.DuplicateEmail), $"Имейлът {email} вече е регистриран.");

    public override IdentityError DuplicateUserName(string userName) => Error(nameof(this.DuplicateUserName), $"Потребител {userName} вече съществува.");

    public override IdentityError InvalidEmail(string? email) => Error(nameof(this.InvalidEmail), "Невалиден имейл.");

    public override IdentityError InvalidUserName(string? userName) => Error(nameof(this.InvalidUserName), "Невалидно потребителско име.");

    public override IdentityError PasswordMismatch() => Error(nameof(this.PasswordMismatch), "Грешна парола.");

    public override IdentityError PasswordTooShort(int length) => Error(nameof(this.PasswordTooShort), $"Паролата трябва да е поне {length} символа.");

    public override IdentityError PasswordRequiresDigit() => Error(nameof(this.PasswordRequiresDigit), "Паролата трябва да съдържа цифра.");

    public override IdentityError PasswordRequiresLower() => Error(nameof(this.PasswordRequiresLower), "Паролата трябва да съдържа малка латинска буква.");

    public override IdentityError PasswordRequiresUpper() => Error(nameof(this.PasswordRequiresUpper), "Паролата трябва да съдържа главна латинска буква.");

    public override IdentityError PasswordRequiresNonAlphanumeric() => Error(nameof(this.PasswordRequiresNonAlphanumeric), "Паролата трябва да съдържа символ, който не е буква или цифра.");

    public override IdentityError UserAlreadyInRole(string role) => Error(nameof(this.UserAlreadyInRole), $"Потребителят вече е с роля {role}.");

    private static IdentityError Error(string code, string description) => new() { Code = code, Description = description };
}
