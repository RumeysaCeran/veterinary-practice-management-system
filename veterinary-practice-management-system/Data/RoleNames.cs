namespace VeterinaryPracticeManagementSystem.Data;

/// <summary>Sistemdeki ASP.NET Core Identity rol adları.</summary>
public static class RoleNames
{
    public const string Admin = "Admin";
    public const string Veterinarian = "Veteriner";
    public const string Member = "Üye";

    public static readonly string[] All = [Admin, Veterinarian, Member];
}
