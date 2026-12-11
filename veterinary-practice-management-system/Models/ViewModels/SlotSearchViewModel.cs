using VeterinaryPracticeManagementSystem.Services;

namespace VeterinaryPracticeManagementSystem.Models.ViewModels;

/// <summary>"Uygun Saatler" sayfası: arama ölçütleri ve sonuç.</summary>
public class SlotSearchViewModel
{
    public int? ServiceTypeId { get; init; }
    public DateOnly Date { get; init; }
    public DateOnly MinDate { get; init; }
    public DateOnly MaxDate { get; init; }
    public List<ServiceType> Services { get; init; } = [];
    public AvailableSlotsResult? Result { get; init; }
    public string? ErrorMessage { get; init; }
}
