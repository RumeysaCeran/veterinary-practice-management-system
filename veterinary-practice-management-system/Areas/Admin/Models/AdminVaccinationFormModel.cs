using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using VeterinaryPracticeManagementSystem.Models;
using VeterinaryPracticeManagementSystem.Models.ViewModels;

namespace VeterinaryPracticeManagementSystem.Areas.Admin.Models;

/// <summary>Admin aşı formu: üyenin formuna ek olarak aşıyı yapan hekim seçilebilir.</summary>
public class AdminVaccinationFormModel : VaccinationFormModel
{
    [Display(Name = "Aşıyı Yapan Hekim")]
    public int? VeterinarianId { get; set; }

    [BindNever]
    public List<Veterinarian> Veterinarians { get; set; } = [];

    public static AdminVaccinationFormModel FromVaccination(Vaccination vaccination) => new()
    {
        PetId = vaccination.PetId,
        PetName = vaccination.Pet?.Name ?? string.Empty,
        VaccineName = vaccination.VaccineName,
        AdministeredDate = vaccination.AdministeredDate,
        NextDueDate = vaccination.NextDueDate,
        Notes = vaccination.Notes,
        VeterinarianId = vaccination.VeterinarianId
    };

    public Vaccination ToAdminEntity(int id = 0)
    {
        var entity = ToEntity(id);
        entity.VeterinarianId = VeterinarianId;
        return entity;
    }
}
