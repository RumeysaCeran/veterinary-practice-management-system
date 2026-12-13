using VeterinaryPracticeManagementSystem.Services;

namespace VeterinaryPracticeManagementSystem.Areas.Admin.Models;

/// <summary>Admin panelinin giriş sayfası.</summary>
public class AdminHomeViewModel
{
    public required AdminDashboardSummary Summary { get; init; }
    public required DateOnly Today { get; init; }
}
