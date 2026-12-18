namespace OnlineCodingCompetition.Services.Users;

public record UserListItem(
    string Id,
    string Email,
    string FullName,
    string? School,
    byte? Grade,
    string Role,
    bool IsLocked,
    DateTime CreatedOn);

public record SchoolOption(int Id, string Name, string City);

/// <summary>Данните от профила, които потребителят може да променя.</summary>
public class ProfileInput
{
    public string FirstName { get; set; } = string.Empty;

    public string LastName { get; set; } = string.Empty;

    public byte? Grade { get; set; }

    public int? SchoolId { get; set; }
}
