namespace VeterinaryPracticeManagementSystem.Areas.Admin.Models;

/// <summary>Admin panelinin giriş sayfasındaki kayıt sayıları.</summary>
public class AdminHomeViewModel
{
    public int ClinicCount { get; init; }
    public int VeterinarianCount { get; init; }
    public int ServiceTypeCount { get; init; }
    public int SpecialtyCount { get; init; }
}
