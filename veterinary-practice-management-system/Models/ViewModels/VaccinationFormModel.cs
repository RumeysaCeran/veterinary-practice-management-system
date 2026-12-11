using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace VeterinaryPracticeManagementSystem.Models.ViewModels;

/// <summary>Üyenin aşı kaydı ekleme ve düzenleme formu.</summary>
public class VaccinationFormModel : IValidatableObject
{
    /// <summary>Yeni kayıtta hangi hayvana ekleneceği. Sahipliği serviste denetlenir.</summary>
    public int PetId { get; set; }

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [StringLength(100, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Aşı Adı")]
    public string VaccineName { get; set; } = string.Empty;

    [Required(ErrorMessage = "{0} alanı zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Yapıldığı Tarih")]
    public DateOnly? AdministeredDate { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Sonraki Doz Tarihi")]
    public DateOnly? NextDueDate { get; set; }

    [StringLength(500, ErrorMessage = "{0} en fazla {1} karakter olabilir.")]
    [Display(Name = "Notlar")]
    public string? Notes { get; set; }

    /// <summary>Sayfa başlığında gösterilen hayvan adı. Formdan gelmez.</summary>
    [BindNever]
    public string PetName { get; set; } = string.Empty;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (AdministeredDate > DateOnly.FromDateTime(DateTime.Today))
        {
            yield return new ValidationResult("Aşının yapıldığı tarih bugünden sonra olamaz.", [nameof(AdministeredDate)]);
        }

        if (NextDueDate.HasValue && AdministeredDate.HasValue && NextDueDate <= AdministeredDate)
        {
            yield return new ValidationResult("Sonraki doz tarihi, aşının yapıldığı tarihten sonra olmalıdır.", [nameof(NextDueDate)]);
        }
    }

    public static VaccinationFormModel FromEntity(Vaccination vaccination) => new()
    {
        PetId = vaccination.PetId,
        VaccineName = vaccination.VaccineName,
        AdministeredDate = vaccination.AdministeredDate,
        NextDueDate = vaccination.NextDueDate,
        Notes = vaccination.Notes,
        PetName = vaccination.Pet?.Name ?? string.Empty
    };

    /// <summary>Yalnızca doğrulama başarılıysa çağrılır; zorunlu alanlar bu noktada doludur.</summary>
    public Vaccination ToEntity(int id = 0) => new()
    {
        Id = id,
        PetId = PetId,
        VaccineName = VaccineName,
        AdministeredDate = AdministeredDate!.Value,
        NextDueDate = NextDueDate,
        Notes = Notes
    };
}
