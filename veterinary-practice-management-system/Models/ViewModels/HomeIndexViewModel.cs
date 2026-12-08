namespace VeterinaryPracticeManagementSystem.Models.ViewModels;

/// <summary>Ana sayfada gösterilen aktif klinikler ve bugünün tarihi.</summary>
public class HomeIndexViewModel
{
    public IReadOnlyList<Clinic> Clinics { get; init; } = [];
    public DateOnly Today { get; init; }
}
